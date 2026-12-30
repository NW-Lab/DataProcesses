#if WINDOWS
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;
#endif

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleOut;

internal interface IBleOutConnection : IAsyncDisposable
{
    ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken);
}

internal static class BleOutConnection
{
    internal static ValueTask<IBleOutConnection> ConnectAsync(BleOutSettings settings, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(settings.DeviceId))
            throw new InvalidOperationException("BleOut requires a selected BLE device id.");
#if WINDOWS
        return ConnectWindowsAsync(settings, cancellationToken);
#else
        throw new PlatformNotSupportedException("BLE GATT output is currently implemented only for Windows builds.");
#endif
    }

#if WINDOWS
    private static async ValueTask<IBleOutConnection> ConnectWindowsAsync(BleOutSettings settings, CancellationToken token)
    {
        var device = await BluetoothLEDevice.FromIdAsync(settings.DeviceId).AsTask(token).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"BLE device '{settings.DeviceId}' was not found or access was denied.");
        GattDeviceService? service = null;
        try
        {
            var services = await device.GetGattServicesForUuidAsync(Guid.Parse(settings.ServiceUuid), BluetoothCacheMode.Uncached)
                .AsTask(token).ConfigureAwait(false);
            if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
                throw new InvalidOperationException($"BLE service '{settings.ServiceUuid}' was not found. Status: {services.Status}.");
            service = services.Services[0];
            var characteristics = await service.GetCharacteristicsForUuidAsync(Guid.Parse(settings.WriteCharacteristicUuid), BluetoothCacheMode.Uncached)
                .AsTask(token).ConfigureAwait(false);
            if (characteristics.Status != GattCommunicationStatus.Success || characteristics.Characteristics.Count == 0)
                throw new InvalidOperationException($"BLE write characteristic '{settings.WriteCharacteristicUuid}' was not found. Status: {characteristics.Status}.");
            var characteristic = characteristics.Characteristics[0];
            var properties = characteristic.CharacteristicProperties;
            var option = (properties & GattCharacteristicProperties.Write) != 0
                ? GattWriteOption.WriteWithResponse
                : (properties & GattCharacteristicProperties.WriteWithoutResponse) != 0
                    ? GattWriteOption.WriteWithoutResponse
                    : throw new InvalidOperationException("The selected BLE characteristic does not support writing.");
            return new WindowsConnection(device, service, characteristic, option);
        }
        catch
        {
            service?.Dispose();
            device.Dispose();
            throw;
        }
    }

    private sealed class WindowsConnection(
        BluetoothLEDevice device, GattDeviceService service, GattCharacteristic characteristic,
        GattWriteOption option) : IBleOutConnection
    {
        public async ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
        {
            using var writer = new DataWriter();
            writer.WriteBytes(bytes.ToArray());
            var result = await characteristic.WriteValueWithResultAsync(writer.DetachBuffer(), option)
                .AsTask(cancellationToken).ConfigureAwait(false);
            if (result.Status != GattCommunicationStatus.Success)
                throw new InvalidOperationException($"BLE characteristic write failed. Status: {result.Status}.");
        }

        public ValueTask DisposeAsync()
        {
            service.Dispose();
            device.Dispose();
            return ValueTask.CompletedTask;
        }
    }
#endif
}

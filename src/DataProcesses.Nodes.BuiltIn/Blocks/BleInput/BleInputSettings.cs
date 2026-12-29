using DataProcesses.Nodes.BuiltIn.Blocks.BleInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputVector;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleInput;

public sealed record BleInputSettings(
    string DeviceId = "",
    string DeviceName = "",
    bool AutoConnect = true,
    string ServiceUuid = BleInputTSSettings.NordicUartServiceUuid,
    string NotifyCharacteristicUuid = BleInputTSSettings.NordicUartTxCharacteristicUuid,
    int ChannelCount = 2,
    int TimeoutMilliseconds = 5000,
    int SampleRateHertz = 1000,
    BleInputFSFormat Format = BleInputFSFormat.Csv,
    BleInputFSNumericType NumericType = BleInputFSNumericType.Float32,
    BleInputFSByteOrder ByteOrder = BleInputFSByteOrder.LittleEndian)
{
    public static BleInputSettings Default { get; } = new();

    public static BleInputSettings FromJson(string settingsJson)
    {
        var timeSeries = BleInputTSSettings.FromJson(settingsJson);
        var fixedRate = BleInputFSSettings.FromJson(settingsJson);

        return new BleInputSettings(
            timeSeries.DeviceId,
            timeSeries.DeviceName,
            timeSeries.AutoConnect,
            timeSeries.ServiceUuid,
            timeSeries.NotifyCharacteristicUuid,
            timeSeries.ChannelCount,
            timeSeries.TimeoutMilliseconds,
            fixedRate.SampleRateHertz,
            fixedRate.Format,
            fixedRate.NumericType,
            fixedRate.ByteOrder);
    }

    public BleInputTSSettings ToTimeSeriesSettings()
    {
        return new BleInputTSSettings(
            DeviceId,
            DeviceName,
            AutoConnect,
            ServiceUuid,
            NotifyCharacteristicUuid,
            ChannelCount,
            TimeoutMilliseconds);
    }

    public BleInputFSSettings ToFixedRateSettings()
    {
        return new BleInputFSSettings(
            DeviceId,
            DeviceName,
            AutoConnect,
            ServiceUuid,
            NotifyCharacteristicUuid,
            ChannelCount,
            TimeoutMilliseconds,
            SampleRateHertz,
            Format,
            NumericType,
            ByteOrder);
    }

    public BleInputVectorSettings ToVectorSettings()
    {
        return new BleInputVectorSettings(
            DeviceId,
            DeviceName,
            AutoConnect,
            ServiceUuid,
            NotifyCharacteristicUuid,
            TimeoutMilliseconds);
    }
}

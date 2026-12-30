using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputTS;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleOut;

public sealed record BleOutSettings(
    string DeviceId = "",
    string DeviceName = "",
    string ServiceUuid = BleInputTSSettings.NordicUartServiceUuid,
    string WriteCharacteristicUuid = BleOutSettings.NordicUartRxCharacteristicUuid,
    string TimeMode = "relative")
{
    public const string NordicUartRxCharacteristicUuid = "6e400002-b5a3-f393-e0a9-e50e24dcca9e";
    public static BleOutSettings Default { get; } = new();

    public static BleOutSettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json)) return Default;
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("BleOut settings must be a JSON object.", nameof(json));
        var result = JsonSerializer.Deserialize<BleOutSettings>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new ArgumentException("BleOut settings cannot be null.", nameof(json));
        result.Validate();
        return result;
    }

    public void Validate()
    {
        if (DeviceId is null || DeviceName is null) throw new ArgumentException("BLE device id and name cannot be null.");
        if (!Guid.TryParse(ServiceUuid, out _)) throw new ArgumentException("ServiceUuid must be a valid UUID.", nameof(ServiceUuid));
        if (!Guid.TryParse(WriteCharacteristicUuid, out _))
            throw new ArgumentException("WriteCharacteristicUuid must be a valid UUID.", nameof(WriteCharacteristicUuid));
        if (TimeMode is not ("relative" or "none"))
            throw new ArgumentException("BleOut timeMode must be 'relative' or 'none'.", nameof(TimeMode));
    }
}

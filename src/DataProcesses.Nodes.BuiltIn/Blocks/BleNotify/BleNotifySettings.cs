using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;

public sealed record BleNotifySettings(BleInputSettings Ble, bool StartOnFlowStart = true)
{
    public static BleNotifySettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var ble = BleInputSettings.FromJson(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new(ble);
        }

        using var document = JsonDocument.Parse(json);
        var start = true;
        if (document.RootElement.TryGetProperty("startOnFlowStart", out var value))
        {
            start = value.ValueKind switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => throw new ArgumentException("startOnFlowStart must be a boolean.", nameof(json)),
            };
        }

        return new(ble, start);
    }
}

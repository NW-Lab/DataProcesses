using System.Text.Json;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;

public static class TestSignalOutputSettings
{
    public static PortDataSchema GetFormat(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return PortDataSchema.TimeSeries1D;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("TestSignal Output settings must be a JSON object.", nameof(json));
        }

        if (!document.RootElement.TryGetProperty("outputFormat", out var value))
        {
            return PortDataSchema.TimeSeries1D;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException("TestSignal Output outputFormat must be a string.", nameof(json));
        }

        return value.GetString() switch
        {
            "TS" => PortDataSchema.TimeSeries1D,
            "FS" => PortDataSchema.FixedRateTimeSeries1D,
            "Vector" => PortDataSchema.NumericVector1D,
            "Image" => PortDataSchema.Image2D,
            _ => throw new ArgumentException("TestSignal Output outputFormat must be TS, FS, Vector or Image.", nameof(json)),
        };
    }
}

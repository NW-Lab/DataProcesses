using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputVector;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public sealed record SerialInputSettings(SerialInputTSSettings Serial, PortDataSchema Format)
{
    public static SerialInputSettings Default { get; } = new(SerialInputTSSettings.Default, PortDataSchema.TimeSeries1D);

    public static SerialInputSettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var serial = SerialInputTSSettings.FromJson(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new(serial, PortDataSchema.TimeSeries1D);
        }

        using var document = JsonDocument.Parse(json);
        var format = PortDataSchema.TimeSeries1D;
        if (document.RootElement.TryGetProperty("outputFormat", out var value))
        {
            format = value.ValueKind == JsonValueKind.String ? value.GetString() switch
            {
                "TS" => PortDataSchema.TimeSeries1D,
                "Vector" => PortDataSchema.NumericVector1D,
                _ => throw new ArgumentException("Serial Input outputFormat must be TS or Vector.", nameof(json)),
            } : throw new ArgumentException("Serial Input outputFormat must be a string.", nameof(json));
        }

        return new(serial, format);
    }

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(Serial);
        Serial.Validate();
        if (Format is not (PortDataSchema.TimeSeries1D or PortDataSchema.NumericVector1D))
        {
            throw new ArgumentOutOfRangeException(nameof(Format));
        }
    }

    public SerialInputVectorSettings ToVectorSettings() => new(Serial.ComPortName, Serial.BaudRate);
}

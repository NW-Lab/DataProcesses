using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;

public enum HeartRateOutputMode
{
    LegacyStream,
    RateStream,
    RateJson,
    Waveform,
}

public sealed record HeartRateTSSettings(HeartRateOutputMode OutputMode = HeartRateOutputMode.LegacyStream)
{
    public static HeartRateTSSettings FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new HeartRateTSSettings();
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Wave2HeartRate settings must be a JSON object.", nameof(json));
        }

        var mode = ParseOutputMode(document.RootElement);
        if (mode == HeartRateOutputMode.Waveform)
        {
            throw new ArgumentException("Wave2HeartRate does not support waveform output.", nameof(json));
        }

        return new HeartRateTSSettings(mode);
    }

    internal static HeartRateOutputMode ParseOutputMode(JsonElement settings)
    {
        if (!settings.TryGetProperty("outputMode", out var value))
        {
            return HeartRateOutputMode.LegacyStream;
        }

        return value.ValueKind == JsonValueKind.String ? value.GetString() switch
        {
            "legacy-stream" => HeartRateOutputMode.LegacyStream,
            "rate-stream" => HeartRateOutputMode.RateStream,
            "rate-json" => HeartRateOutputMode.RateJson,
            "waveform" => HeartRateOutputMode.Waveform,
            _ => throw new ArgumentException("Invalid heart rate outputMode.", nameof(settings)),
        } : throw new ArgumentException("Heart rate outputMode must be a string.", nameof(settings));
    }
}

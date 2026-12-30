using System.Text.Json;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FftTS;

public sealed record FftTSSettings(
    string InputMode = "wave",
    int SampleCount = 256,
    string TimingMode = "strict",
    double ResampleIntervalMilliseconds = 1)
{
    public PortDataSchema InputSchema => InputMode switch
    {
        "wave" => PortDataSchema.TimeSeries1D,
        "vector" => PortDataSchema.NumericVector1D,
        "matrix" => PortDataSchema.NumericMatrix2D,
        "fs" => PortDataSchema.FixedRateTimeSeries1D,
        _ => throw new ArgumentException("FFT inputMode must be wave, fs, vector, or matrix."),
    };

    public static FftTSSettings FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new FftTSSettings();
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("FFT settings must be an object.", nameof(json));
        }

        var settings = new FftTSSettings(
            root.TryGetProperty("inputMode", out var mode) ? mode.GetString() ?? string.Empty : "wave",
            root.TryGetProperty("sampleCount", out var count) ? count.GetInt32() : 256,
            root.TryGetProperty("timingMode", out var timing) ? timing.GetString() ?? string.Empty : "strict",
            root.TryGetProperty("resampleIntervalMilliseconds", out var interval) ? interval.GetDouble() : 1);
        settings.Validate();
        return settings;
    }

    public void Validate()
    {
        _ = InputSchema;
        if (SampleCount is not (256 or 512 or 1024 or 2048))
        {
            throw new ArgumentOutOfRangeException(nameof(SampleCount), "FFT sample count must be 256, 512, 1024, or 2048.");
        }

        if (TimingMode is not ("strict" or "resample"))
        {
            throw new ArgumentException("FFT timingMode must be strict or resample.", nameof(TimingMode));
        }

        if (!double.IsFinite(ResampleIntervalMilliseconds) || ResampleIntervalMilliseconds < 0.000001
            || ResampleIntervalMilliseconds > 86_400_000)
        {
            throw new ArgumentOutOfRangeException(nameof(ResampleIntervalMilliseconds));
        }
    }
}

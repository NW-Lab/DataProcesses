using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;

public sealed record WaveletSettings(
    string InputMode = "wave",
    int SampleCount = 256,
    string TimingMode = "strict",
    double ResampleIntervalMilliseconds = 1,
    int Levels = 1)
{
    internal FftTSSettings WaveSettings => new("wave", SampleCount, TimingMode, ResampleIntervalMilliseconds);
    public PortDataSchema InputSchema => InputMode switch
    {
        "wave" => PortDataSchema.TimeSeries1D,
        "vector" => PortDataSchema.NumericVector1D,
        "matrix" => PortDataSchema.NumericMatrix2D,
        "fs" => PortDataSchema.FixedRateTimeSeries1D,
        _ => throw new ArgumentException("Wavelet inputMode must be wave, fs, vector, or matrix."),
    };

    public static WaveletSettings FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new WaveletSettings();
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Wavelet settings must be an object.", nameof(json));
        }

        var settings = new WaveletSettings(
            root.TryGetProperty("inputMode", out var mode) ? mode.GetString() ?? string.Empty : "wave",
            root.TryGetProperty("sampleCount", out var count) ? count.GetInt32() : 256,
            root.TryGetProperty("timingMode", out var timing) ? timing.GetString() ?? string.Empty : "strict",
            root.TryGetProperty("resampleIntervalMilliseconds", out var interval) ? interval.GetDouble() : 1,
            root.TryGetProperty("levels", out var levels) ? levels.GetInt32() : 1);
        settings.Validate();
        return settings;
    }

    public void Validate()
    {
        _ = InputSchema;
        if (SampleCount is not (256 or 512 or 1024 or 2048))
        {
            throw new ArgumentOutOfRangeException(nameof(SampleCount), "Wavelet sample count must be 256, 512, 1024, or 2048.");
        }

        if (TimingMode is not ("strict" or "resample"))
        {
            throw new ArgumentException("Wavelet timingMode must be strict or resample.", nameof(TimingMode));
        }

        if (!double.IsFinite(ResampleIntervalMilliseconds) || ResampleIntervalMilliseconds < 0.000001
            || ResampleIntervalMilliseconds > 86_400_000)
        {
            throw new ArgumentOutOfRangeException(nameof(ResampleIntervalMilliseconds));
        }

        if (Levels is < 1 or > 11)
        {
            throw new ArgumentOutOfRangeException(nameof(Levels), "Wavelet levels must be between 1 and 11.");
        }

        if (InputMode == "wave" && (1 << Levels) > SampleCount)
        {
            throw new ArgumentException("Wavelet levels exceed the Wave sample count.", nameof(Levels));
        }
    }
}

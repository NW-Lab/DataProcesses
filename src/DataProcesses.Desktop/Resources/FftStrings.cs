using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class FftStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.FftStrings", typeof(FftStrings).Assembly);

    public static string Settings => Get(nameof(Settings));
    public static string InputMode => Get(nameof(InputMode));
    public static string Wave => Get(nameof(Wave));
    public static string Vector => Get(nameof(Vector));
    public static string Matrix => Get(nameof(Matrix));
    public static string FixedRate => Get(nameof(FixedRate));
    public static string SampleCount => Get(nameof(SampleCount));
    public static string Timing => Get(nameof(Timing));
    public static string Strict => Get(nameof(Strict));
    public static string Resample => Get(nameof(Resample));
    public static string Interval => Get(nameof(Interval));
    public static string Mismatch => Get(nameof(Mismatch));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing FFT resource '{key}'.");
}

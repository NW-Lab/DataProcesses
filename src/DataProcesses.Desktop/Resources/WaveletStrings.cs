using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class WaveletStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.WaveletStrings", typeof(WaveletStrings).Assembly);

    public static string Settings => Get(nameof(Settings));
    public static string Levels => Get(nameof(Levels));
    public static string SampleCount => Get(nameof(SampleCount));
    public static string Mismatch => Get(nameof(Mismatch));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Wavelet resource '{key}'.");
}

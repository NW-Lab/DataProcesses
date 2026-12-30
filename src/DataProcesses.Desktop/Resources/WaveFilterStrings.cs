using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class WaveFilterStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.WaveFilterStrings", typeof(WaveFilterStrings).Assembly);

    public static string FilterType => Get(nameof(FilterType));
    public static string Cutoff => Get(nameof(Cutoff));
    public static string LowerCutoff => Get(nameof(LowerCutoff));
    public static string UpperCutoff => Get(nameof(UpperCutoff));
    public static string Center => Get(nameof(Center));
    public static string Bandwidth => Get(nameof(Bandwidth));
    public static string Order => Get(nameof(Order));
    public static string WindowMode => Get(nameof(WindowMode));
    public static string SampleCount => Get(nameof(SampleCount));
    public static string Duration => Get(nameof(Duration));
    public static string FrequencyHelp => Get(nameof(FrequencyHelp));
    public static string AverageHelp => Get(nameof(AverageHelp));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing wave filter resource '{key}'.");
}

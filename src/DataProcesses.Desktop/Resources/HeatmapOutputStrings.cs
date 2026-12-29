using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class HeatmapOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.HeatmapOutputStrings",
        typeof(HeatmapOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string HelpHeading => Get(nameof(HelpHeading));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing HeatmapOutput resource '{key}'.");
}

using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class ChartOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.ChartOutputStrings", typeof(ChartOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string InputSchema => Get(nameof(InputSchema));
    public static string SchemaHint => Get(nameof(SchemaHint));
    public static string TimeSpan => Get(nameof(TimeSpan));
    public static string Series => Get(nameof(Series));
    public static string DashboardSelection => Get(nameof(DashboardSelection));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing ChartOutput resource '{key}'.");
}

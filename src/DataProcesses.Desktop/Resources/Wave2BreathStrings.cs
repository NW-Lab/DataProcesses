using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class Wave2BreathStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.Wave2BreathStrings", typeof(Wave2BreathStrings).Assembly);

    public static string Settings => Get(nameof(Settings));
    public static string OutputMode => Get(nameof(OutputMode));
    public static string RateJson => Get(nameof(RateJson));
    public static string RateStream => Get(nameof(RateStream));
    public static string PortHint => Get(nameof(PortHint));
    public static string DetectionMethod => Get(nameof(DetectionMethod));
    public static string EmitEvents => Get(nameof(EmitEvents));
    public static string InactiveOutput => Get(nameof(InactiveOutput));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Wave2Breath resource '{key}'.");
}

using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class FpsMeasurementStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings", typeof(FpsMeasurementStrings).Assembly);

    public static string Description => Get("FpsMeasurementDescription");
    public static string Input => Get("FpsMeasurementInput");
    public static string Output => Get("FpsMeasurementOutput");
    public static string Help => Get("FpsMeasurementHelp");

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing FpsMeasurement resource '{key}'.");
}

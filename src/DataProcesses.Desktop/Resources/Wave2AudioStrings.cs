using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class Wave2AudioStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings", typeof(Wave2AudioStrings).Assembly);

    public static string Description => Get("Wave2AudioDescription");
    public static string Input => Get("Wave2AudioInput");
    public static string Help => Get("Wave2AudioHelp");
    public static string RecordingFolder => Get("Wave2AudioRecordingFolder");
    public static string FileNamePrefix => Get("Wave2AudioFileNamePrefix");

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Wave2Audio resource '{key}'.");
}

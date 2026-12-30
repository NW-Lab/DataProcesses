using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class SourceNodeStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings", typeof(SourceNodeStrings).Assembly);

    public static string Mic2WaveHelp => Get(nameof(Mic2WaveHelp));
    public static string Mic2WaveSettings => Get(nameof(Mic2WaveSettings));
    public static string MovieFile2ImageHelp => Get(nameof(MovieFile2ImageHelp));
    public static string MovieFile2ImageSettings => Get(nameof(MovieFile2ImageSettings));
    public static string UVCamera2ImageHelp => Get(nameof(UVCamera2ImageHelp));
    public static string UVCamera2ImageSettings => Get(nameof(UVCamera2ImageSettings));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing source node resource '{key}'.");
}

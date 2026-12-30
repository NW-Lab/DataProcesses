using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class Image2FaceCountStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings", typeof(Image2FaceCountStrings).Assembly);

    public static string Description => Get("Image2FaceCountDescription");
    public static string Input => Get("Image2FaceCountInput");
    public static string Output => Get("Image2FaceCountOutput");
    public static string Help => Get("Image2FaceCountHelp");

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Image2FaceCount resource '{key}'.");
}

using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class ImageOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.ImageOutputStrings",
        typeof(ImageOutputStrings).Assembly);

    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing ImageOutput resource '{key}'.");
}

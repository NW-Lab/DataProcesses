using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class ImageOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.ImageOutputStrings",
        typeof(ImageOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string WindowName => Get(nameof(WindowName));
    public static string WindowMode => Get(nameof(WindowMode));
    public static string WindowWidth => Get(nameof(WindowWidth));
    public static string WindowHeight => Get(nameof(WindowHeight));
    public static string AutomaticWindowNameHint => Get(nameof(AutomaticWindowNameHint));
    public static string NormalModeSizeHint => Get(nameof(NormalModeSizeHint));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing ImageOutput resource '{key}'.");
}

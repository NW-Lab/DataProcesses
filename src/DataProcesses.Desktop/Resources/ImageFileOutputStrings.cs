using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class ImageFileOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.ImageFileOutputStrings",
        typeof(ImageFileOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string FilePath => Get(nameof(FilePath));
    public static string FilePathHint => Get(nameof(FilePathHint));
    public static string FilePathPlaceholder => Get(nameof(FilePathPlaceholder));
    public static string WriteMode => Get(nameof(WriteMode));
    public static string SequenceMode => Get(nameof(SequenceMode));
    public static string OverwriteMode => Get(nameof(OverwriteMode));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing ImageFileOutput resource '{key}'.");
}

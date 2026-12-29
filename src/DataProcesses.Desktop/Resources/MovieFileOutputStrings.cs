using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class MovieFileOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.MovieFileOutputStrings",
        typeof(MovieFileOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string FilePath => Get(nameof(FilePath));
    public static string FilePathPlaceholder => Get(nameof(FilePathPlaceholder));
    public static string FramesPerSecond => Get(nameof(FramesPerSecond));
    public static string FourCc => Get(nameof(FourCc));
    public static string StartOnFlowStart => Get(nameof(StartOnFlowStart));
    public static string OverwriteExisting => Get(nameof(OverwriteExisting));
    public static string PayloadHint => Get(nameof(PayloadHint));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing MovieFileOutput resource '{key}'.");
}

using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class TextOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.TextOutputStrings", typeof(TextOutputStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string StartOnFlowStart => Get(nameof(StartOnFlowStart));
    public static string DebugMode => Get(nameof(DebugMode));
    public static string DebugModeHint => Get(nameof(DebugModeHint));
    public static string MaxFrames => Get(nameof(MaxFrames));
    public static string DurationSeconds => Get(nameof(DurationSeconds));
    public static string InputSchema => Get(nameof(InputSchema));
    public static string SchemaHint => Get(nameof(SchemaHint));
    public static string FilePath => Get(nameof(FilePath));
    public static string WriteMode => Get(nameof(WriteMode));
    public static string Append => Get(nameof(Append));
    public static string New => Get(nameof(New));
    public static string PayloadHint => Get(nameof(PayloadHint));
    public static string HelpHeading => Get(nameof(HelpHeading));
    public static string HelpText => Get(nameof(HelpText));
    public static string DroppedFrames => Get(nameof(DroppedFrames));
    public static string TruncatedFrame => Get(nameof(TruncatedFrame));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing TextOutput resource '{key}'.");
}

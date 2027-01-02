using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class CameraInputImageStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.CameraInputImageStrings",
        typeof(CameraInputImageStrings).Assembly);

    public static string SettingsHeading => Get(nameof(SettingsHeading));
    public static string HelpButton => Get(nameof(HelpButton));
    public static string HelpTitle => Get(nameof(HelpTitle));
    public static string HelpSummary => Get(nameof(HelpSummary));
    public static string HelpInputHeading => Get(nameof(HelpInputHeading));
    public static string HelpInputText => Get(nameof(HelpInputText));
    public static string HelpSetCameraNoExample => Get(nameof(HelpSetCameraNoExample));
    public static string HelpStatusHeading => Get(nameof(HelpStatusHeading));
    public static string HelpStatusText => Get(nameof(HelpStatusText));
    public static string HelpImageHeading => Get(nameof(HelpImageHeading));
    public static string HelpImageText => Get(nameof(HelpImageText));
    public static string HelpSettingsHeading => Get(nameof(HelpSettingsHeading));
    public static string HelpSettingsText => Get(nameof(HelpSettingsText));
    public static string HelpOpenCvHeading => Get(nameof(HelpOpenCvHeading));
    public static string HelpOpenCvText => Get(nameof(HelpOpenCvText));
    public static string Close => Get(nameof(Close));
    public static string CaptureMethod => Get(nameof(CaptureMethod));
    public static string OneShotLabel => Get(nameof(OneShotLabel));
    public static string ContinuousLabel => Get(nameof(ContinuousLabel));
    public static string OneShotNote => Get(nameof(OneShotNote));
    public static string CameraNumber => Get(nameof(CameraNumber));
    public static string CameraWidth => Get(nameof(CameraWidth));
    public static string CameraHeight => Get(nameof(CameraHeight));
    public static string FramesPerSecond => Get(nameof(FramesPerSecond));
    public static string AutoGainExposure => Get(nameof(AutoGainExposure));
    public static string AutoWhiteBalance => Get(nameof(AutoWhiteBalance));
    public static string WhiteBalanceTemperature => Get(nameof(WhiteBalanceTemperature));
    public static string DriverNote => Get(nameof(DriverNote));
    public static string BrowseMovie => Get(nameof(BrowseMovie));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing CameraInputImage resource '{key}'.");
}

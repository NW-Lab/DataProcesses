using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class HeartRateStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.HeartRateStrings", typeof(HeartRateStrings).Assembly);

    public static string WaveSettings => Get(nameof(WaveSettings));
    public static string ImageSettings => Get(nameof(ImageSettings));
    public static string OutputMode => Get(nameof(OutputMode));
    public static string RateJson => Get(nameof(RateJson));
    public static string RateStream => Get(nameof(RateStream));
    public static string Waveform => Get(nameof(Waveform));
    public static string Legacy => Get(nameof(Legacy));
    public static string PortHint => Get(nameof(PortHint));
    public static string InactiveOutput => Get(nameof(InactiveOutput));
    public static string WaveHelp => Get(nameof(WaveHelp));
    public static string ImageHelp => Get(nameof(ImageHelp));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing heart rate resource '{key}'.");
}

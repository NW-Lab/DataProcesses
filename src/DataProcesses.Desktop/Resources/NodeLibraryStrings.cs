using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class NodeLibraryStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeLibraryStrings", typeof(NodeLibraryStrings).Assembly);

    public static string Compact => Get(nameof(Compact));
    public static string CompactToolTip => Get(nameof(CompactToolTip));
    public static string CompactAccessibleName => Get(nameof(CompactAccessibleName));
    public static string Communication => Get(nameof(Communication));
    public static string ImageAnalysis => Get(nameof(ImageAnalysis));
    public static string BiologicalAnalysis => Get(nameof(BiologicalAnalysis));
    public static string BasicInput => Get(nameof(BasicInput));
    public static string AudioInput => Get(nameof(AudioInput));
    public static string VisualInput => Get(nameof(VisualInput));
    public static string FileInput => Get(nameof(FileInput));
    public static string DashboardOutput => Get(nameof(DashboardOutput));
    public static string AudioOutput => Get(nameof(AudioOutput));
    public static string FileOutput => Get(nameof(FileOutput));
    public static string OtherOutput => Get(nameof(OtherOutput));
    public static string CsvInSettings => Get(nameof(CsvInSettings));
    public static string CsvOutSettings => Get(nameof(CsvOutSettings));
    public static string AudioOutName => Get(nameof(AudioOutName));
    public static string ImageOutName => Get(nameof(ImageOutName));
    public static string NotImplemented => Get(nameof(NotImplemented));
    public static string NotImplementedLabel => Get(nameof(NotImplementedLabel));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Node Library resource '{key}'.");
}

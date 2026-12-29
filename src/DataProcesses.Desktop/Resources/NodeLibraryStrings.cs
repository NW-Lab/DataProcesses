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

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Node Library resource '{key}'.");
}

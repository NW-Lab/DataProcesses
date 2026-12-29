using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class TestSignalOutputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.TestSignalOutputStrings", typeof(TestSignalOutputStrings).Assembly);

    public static string Settings => Get(nameof(Settings));
    public static string Format => Get(nameof(Format));
    public static string FormatMismatch => Get(nameof(FormatMismatch));
    public static string HelpText => Get(nameof(HelpText));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing TestSignal Output resource '{key}'.");
}

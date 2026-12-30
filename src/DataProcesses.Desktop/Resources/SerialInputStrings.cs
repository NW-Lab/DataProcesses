using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class SerialInputStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.SerialInputStrings", typeof(SerialInputStrings).Assembly);

    public static string Settings => Get(nameof(Settings));
    public static string Format => Get(nameof(Format));
    public static string Port => Get(nameof(Port));
    public static string BaudRate => Get(nameof(BaudRate));
    public static string ChannelCount => Get(nameof(ChannelCount));
    public static string FormatMismatch => Get(nameof(FormatMismatch));
    public static string HelpText => Get(nameof(HelpText));
    public static string OutputSettings => Get(nameof(OutputSettings));
    public static string OutputSchema => Get(nameof(OutputSchema));
    public static string OutputIncludeTime => Get(nameof(OutputIncludeTime));
    public static string OutputHelp => Get(nameof(OutputHelp));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing Serial Input resource '{key}'.");
}

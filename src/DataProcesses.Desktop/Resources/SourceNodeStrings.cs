using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class SourceNodeStrings
{
    private static readonly ResourceManager Manager = new(
        "DataProcesses.Desktop.Resources.NodeHelpStrings", typeof(SourceNodeStrings).Assembly);

    public static string Mic2WaveHelp => Get(nameof(Mic2WaveHelp));
    public static string BleInHelp => Get(nameof(BleInHelp));
    public static string MqttInHelp => Get(nameof(MqttInHelp));
    public static string MqttInSettings => Get(nameof(MqttInSettings));
    public static string MqttOutHelp => Get(nameof(MqttOutHelp));
    public static string MqttOutSettings => Get(nameof(MqttOutSettings));
    public static string MqttBrokerSettings => Get(nameof(MqttBrokerSettings));
    public static string MqttBrokerPort => Get(nameof(MqttBrokerPort));
    public static string MqttBrokerLocalOnly => Get(nameof(MqttBrokerLocalOnly));
    public static string MqttBrokerWarning => Get(nameof(MqttBrokerWarning));
    public static string MqttBrokerHelp => Get(nameof(MqttBrokerHelp));
    public static string Mic2WaveSettings => Get(nameof(Mic2WaveSettings));
    public static string MovieFile2ImageHelp => Get(nameof(MovieFile2ImageHelp));
    public static string MovieFile2ImageSettings => Get(nameof(MovieFile2ImageSettings));
    public static string UVCamera2ImageHelp => Get(nameof(UVCamera2ImageHelp));
    public static string UVCamera2ImageSettings => Get(nameof(UVCamera2ImageSettings));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing source node resource '{key}'.");
}

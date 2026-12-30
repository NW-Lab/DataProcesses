using System.Globalization;
using System.Resources;

namespace DataProcesses.Desktop.Resources;

public static class BleInputFSStrings
{
    private static readonly ResourceManager Manager = new("DataProcesses.Desktop.Resources.BleInputFSStrings", typeof(BleInputFSStrings).Assembly);

    public static string Format => Get(nameof(Format));
    public static string Settings => Get(nameof(Settings));
    public static string NotifySettings => Get(nameof(NotifySettings));
    public static string NotifyAutoStart => Get(nameof(NotifyAutoStart));
    public static string NotifyHelp => Get(nameof(NotifyHelp));
    public static string OutSettings => Get(nameof(OutSettings));
    public static string OutHelp => Get(nameof(OutHelp));
    public static string Device => Get(nameof(Device));
    public static string DeviceId => Get(nameof(DeviceId));
    public static string DeviceName => Get(nameof(DeviceName));
    public static string Scan => Get(nameof(Scan));
    public static string ServiceUuid => Get(nameof(ServiceUuid));
    public static string WriteUuid => Get(nameof(WriteUuid));
    public static string ResetUuids => Get(nameof(ResetUuids));
    public static string SampleRate => Get(nameof(SampleRate));
    public static string NumericType => Get(nameof(NumericType));
    public static string ByteOrder => Get(nameof(ByteOrder));

    private static string Get(string key) => Manager.GetString(key, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Missing BleInputFS resource '{key}'.");
}

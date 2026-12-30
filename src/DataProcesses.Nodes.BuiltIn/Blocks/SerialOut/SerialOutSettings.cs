using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;

public sealed record SerialOutSettings(string ComPortName = "COM3", int BaudRate = 115200, string TimeMode = "relative")
{
    public static SerialOutSettings Default { get; } = new();

    public static SerialOutSettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("SerialOut settings must be a JSON object.", nameof(json));
        }

        var settings = JsonSerializer.Deserialize<SerialOutSettings>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new ArgumentException("SerialOut settings cannot be null.", nameof(json));
        settings.Validate();
        return settings;
    }

    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ComPortName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(BaudRate);
        if (TimeMode is not ("relative" or "none"))
        {
            throw new ArgumentException("SerialOut timeMode must be 'relative' or 'none'.", nameof(TimeMode));
        }
    }
}

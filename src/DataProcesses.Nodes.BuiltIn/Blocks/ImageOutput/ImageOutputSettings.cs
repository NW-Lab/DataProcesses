using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

public enum ImageOutputWindowMode
{
    AutoSize,
    Normal,
}

public sealed record ImageOutputSettings(
    string WindowName = "",
    ImageOutputWindowMode WindowMode = ImageOutputWindowMode.AutoSize,
    int WindowWidth = 640,
    int WindowHeight = 480)
{
    public const int MinimumWindowDimension = 1;
    public const int MaximumWindowDimension = 8_192;

    public static ImageOutputSettings Default { get; } = new();

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(WindowName);

        if (WindowName.Length > 256)
        {
            throw new ArgumentOutOfRangeException(nameof(WindowName), "Window name cannot exceed 256 characters.");
        }

        if (!Enum.IsDefined(WindowMode))
        {
            throw new ArgumentOutOfRangeException(nameof(WindowMode), WindowMode, "Window mode must be AutoSize or Normal.");
        }

        if (WindowWidth < MinimumWindowDimension || WindowWidth > MaximumWindowDimension)
        {
            throw new ArgumentOutOfRangeException(
                nameof(WindowWidth),
                WindowWidth,
                $"Window width must be between {MinimumWindowDimension} and {MaximumWindowDimension}.");
        }

        if (WindowHeight < MinimumWindowDimension || WindowHeight > MaximumWindowDimension)
        {
            throw new ArgumentOutOfRangeException(
                nameof(WindowHeight),
                WindowHeight,
                $"Window height must be between {MinimumWindowDimension} and {MaximumWindowDimension}.");
        }
    }

    public static ImageOutputSettings FromJson(string settingsJson)
    {
        ArgumentNullException.ThrowIfNull(settingsJson);
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return Default;
        }

        try
        {
            using var document = JsonDocument.Parse(settingsJson);
            return Default.ApplyPayload(document.RootElement);
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("Image Output settings JSON is invalid.", nameof(settingsJson), exception);
        }
    }

    public ImageOutputSettings ApplyPayload(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Image Output Payload must be a JSON object.", nameof(payload));
        }

        var settings = this;
        if (payload.TryGetProperty("windowName", out var windowNameElement))
        {
            settings = settings with { WindowName = ReadString(windowNameElement, "windowName").Trim() };
        }

        if (payload.TryGetProperty("windowMode", out var windowModeElement))
        {
            settings = settings with { WindowMode = ReadWindowMode(windowModeElement) };
        }

        if (payload.TryGetProperty("windowWidth", out var windowWidthElement))
        {
            settings = settings with { WindowWidth = ReadInt(windowWidthElement, "windowWidth") };
        }

        if (payload.TryGetProperty("windowHeight", out var windowHeightElement))
        {
            settings = settings with { WindowHeight = ReadInt(windowHeightElement, "windowHeight") };
        }

        settings.Validate();
        return settings;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"Image Output field '{propertyName}' must be a string.", propertyName);
        }

        return element.GetString() ?? string.Empty;
    }

    private static int ReadInt(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out var value))
        {
            throw new ArgumentException($"Image Output field '{propertyName}' must be an integer.", propertyName);
        }

        return value;
    }

    private static ImageOutputWindowMode ReadWindowMode(JsonElement element)
    {
        var text = ReadString(element, "windowMode");
        return Enum.TryParse<ImageOutputWindowMode>(text, ignoreCase: true, out var mode)
            && Enum.IsDefined(mode)
                ? mode
                : throw new ArgumentOutOfRangeException("windowMode", text, "Window mode must be AutoSize or Normal.");
    }
}

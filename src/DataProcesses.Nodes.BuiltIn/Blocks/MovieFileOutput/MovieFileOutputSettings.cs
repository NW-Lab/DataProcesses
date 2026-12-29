using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

public sealed record MovieFileOutputSettings(
    string FilePath = "",
    double FramesPerSecond = 30,
    string FourCc = "MJPG",
    bool StartOnFlowStart = false,
    bool OverwriteExisting = false)
{
    public static MovieFileOutputSettings Default { get; } = new();

    public void Validate(bool requireFilePath = false)
    {
        ArgumentNullException.ThrowIfNull(FilePath);
        ArgumentNullException.ThrowIfNull(FourCc);

        if (!double.IsFinite(FramesPerSecond) || FramesPerSecond <= 0 || FramesPerSecond > 240)
        {
            throw new ArgumentOutOfRangeException(nameof(FramesPerSecond), FramesPerSecond, "Frames per second must be greater than zero and at most 240.");
        }

        if (FourCc.Length != 4 || FourCc.Any(character => character < 0x20 || character > 0x7E))
        {
            throw new ArgumentException("FourCC must contain exactly four printable ASCII characters.", nameof(FourCc));
        }

        if (requireFilePath && string.IsNullOrWhiteSpace(FilePath))
        {
            throw new InvalidOperationException("Movie File Output requires a file path.");
        }

        if (requireFilePath && string.IsNullOrWhiteSpace(Path.GetExtension(FilePath)))
        {
            throw new ArgumentException("Movie File Output path must include a video file extension.", nameof(FilePath));
        }
    }

    public static MovieFileOutputSettings FromJson(string settingsJson)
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
            throw new ArgumentException("Movie File Output settings JSON is invalid.", nameof(settingsJson), exception);
        }
    }

    public MovieFileOutputSettings ApplyPayload(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Movie File Output Payload must be a JSON object.", nameof(payload));
        }

        var settings = this;
        if (payload.TryGetProperty("filePath", out var filePathElement))
        {
            settings = settings with { FilePath = ReadString(filePathElement, "filePath").Trim() };
        }

        if (payload.TryGetProperty("framesPerSecond", out var fpsElement))
        {
            if (fpsElement.ValueKind != JsonValueKind.Number || !fpsElement.TryGetDouble(out var framesPerSecond))
            {
                throw new ArgumentException("Movie File Output field 'framesPerSecond' must be a number.", "framesPerSecond");
            }

            settings = settings with { FramesPerSecond = framesPerSecond };
        }

        if (payload.TryGetProperty("fourCc", out var fourCcElement))
        {
            settings = settings with { FourCc = ReadString(fourCcElement, "fourCc") };
        }

        if (payload.TryGetProperty("startOnFlowStart", out var startOnFlowStartElement))
        {
            settings = settings with { StartOnFlowStart = ReadBoolean(startOnFlowStartElement, "startOnFlowStart") };
        }

        if (payload.TryGetProperty("overwriteExisting", out var overwriteExistingElement))
        {
            settings = settings with { OverwriteExisting = ReadBoolean(overwriteExistingElement, "overwriteExisting") };
        }

        settings.Validate();
        return settings;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"Movie File Output field '{propertyName}' must be a string.", propertyName);
        }

        return element.GetString() ?? string.Empty;
    }

    private static bool ReadBoolean(JsonElement element, string propertyName)
    {
        if (element.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw new ArgumentException($"Movie File Output field '{propertyName}' must be a boolean.", propertyName);
        }

        return element.GetBoolean();
    }
}

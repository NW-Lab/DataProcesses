using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;

public enum ImageFileOutputWriteMode
{
    Sequence,
    Overwrite,
}

public sealed record ImageFileOutputSettings(
    string FilePath = "",
    ImageFileOutputWriteMode WriteMode = ImageFileOutputWriteMode.Sequence)
{
    public static ImageFileOutputSettings Default { get; } = new();

    public void Validate(bool requireFilePath = false)
    {
        ArgumentNullException.ThrowIfNull(FilePath);
        if (requireFilePath && string.IsNullOrWhiteSpace(FilePath))
        {
            throw new InvalidOperationException("Image File Output requires a file path.");
        }

        if (!Enum.IsDefined(WriteMode))
        {
            throw new ArgumentOutOfRangeException(nameof(WriteMode), WriteMode, "Write mode must be Sequence or Overwrite.");
        }

        if (requireFilePath && string.IsNullOrWhiteSpace(Path.GetExtension(FilePath)))
        {
            throw new ArgumentException("Image File Output path must include an image file extension.", nameof(FilePath));
        }
    }

    public static ImageFileOutputSettings FromJson(string settingsJson)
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
            throw new ArgumentException("Image File Output settings JSON is invalid.", nameof(settingsJson), exception);
        }
    }

    public ImageFileOutputSettings ApplyPayload(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Image File Output Payload must be a JSON object.", nameof(payload));
        }

        var settings = this;
        if (payload.TryGetProperty("filePath", out var filePathElement))
        {
            settings = settings with { FilePath = ReadString(filePathElement, "filePath").Trim() };
        }

        if (payload.TryGetProperty("writeMode", out var writeModeElement))
        {
            settings = settings with { WriteMode = ReadWriteMode(writeModeElement) };
        }

        settings.Validate();
        return settings;
    }

    private static string ReadString(JsonElement element, string propertyName)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"Image File Output field '{propertyName}' must be a string.", propertyName);
        }

        return element.GetString() ?? string.Empty;
    }

    private static ImageFileOutputWriteMode ReadWriteMode(JsonElement element)
    {
        var value = ReadString(element, "writeMode");
        if (string.Equals(value, nameof(ImageFileOutputWriteMode.Sequence), StringComparison.OrdinalIgnoreCase))
        {
            return ImageFileOutputWriteMode.Sequence;
        }

        if (string.Equals(value, nameof(ImageFileOutputWriteMode.Overwrite), StringComparison.OrdinalIgnoreCase))
        {
            return ImageFileOutputWriteMode.Overwrite;
        }

        throw new ArgumentOutOfRangeException("writeMode", value, "Write mode must be Sequence or Overwrite.");
    }
}

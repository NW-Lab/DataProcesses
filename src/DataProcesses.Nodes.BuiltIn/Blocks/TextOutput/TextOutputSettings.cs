using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

public sealed record TextOutputSettings(
    bool StartOnFlowStart = true,
    int MaxFrames = 0,
    double DurationSeconds = 0,
    string FilePath = "",
    string WriteMode = "Append")
{
    public static TextOutputSettings Default { get; } = new();

    public static TextOutputSettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }

        using var document = JsonDocument.Parse(json);
        return Default.ApplyPayload(document.RootElement);
    }

    public TextOutputSettings ApplyPayload(JsonElement payload)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("Text Output settings must be a JSON object.", nameof(payload));
        }

        var result = this;
        if (payload.TryGetProperty("startOnFlowStart", out var autoStart))
        {
            if (autoStart.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                throw new ArgumentException("startOnFlowStart must be a boolean.", nameof(payload));
            }

            result = result with { StartOnFlowStart = autoStart.GetBoolean() };
        }

        if (payload.TryGetProperty("maxFrames", out var maxFrames))
        {
            if (maxFrames.ValueKind != JsonValueKind.Number || !maxFrames.TryGetInt32(out var count))
            {
                throw new ArgumentException("maxFrames must be an integer.", nameof(payload));
            }

            result = result with { MaxFrames = count };
        }

        if (payload.TryGetProperty("durationSeconds", out var duration))
        {
            if (duration.ValueKind != JsonValueKind.Number || !duration.TryGetDouble(out var seconds))
            {
                throw new ArgumentException("durationSeconds must be a number.", nameof(payload));
            }

            result = result with { DurationSeconds = seconds };
        }

        if (payload.TryGetProperty("filePath", out var filePath))
        {
            if (filePath.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException("filePath must be a string.", nameof(payload));
            }

            result = result with { FilePath = filePath.GetString() ?? string.Empty };
        }

        if (payload.TryGetProperty("writeMode", out var writeMode))
        {
            if (writeMode.ValueKind != JsonValueKind.String)
            {
                throw new ArgumentException("writeMode must be Append or New.", nameof(payload));
            }

            var value = writeMode.GetString();
            result = result with
            {
                WriteMode = value?.ToUpperInvariant() switch
                {
                    "APPEND" => "Append",
                    "NEW" => "New",
                    _ => throw new ArgumentException("writeMode must be Append or New.", nameof(payload)),
                },
            };
        }

        result.Validate();
        return result;
    }

    public void Validate()
    {
        ArgumentNullException.ThrowIfNull(FilePath);
        if (MaxFrames < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(MaxFrames));
        }

        if (!double.IsFinite(DurationSeconds) || DurationSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DurationSeconds));
        }

        if (WriteMode is not ("Append" or "New"))
        {
            throw new ArgumentException("writeMode must be Append or New.", nameof(WriteMode));
        }
    }
}

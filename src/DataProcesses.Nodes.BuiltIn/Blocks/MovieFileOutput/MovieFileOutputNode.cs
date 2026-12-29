using System.Text.Json;

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

/// <summary>
/// Records incoming images to a video file and releases the writer on stop.
/// </summary>
public sealed class MovieFileOutputNode : INode
{
    private readonly object gate = new();
    private readonly Func<MovieFileOutputSettings, int, int, IMovieFileWriter> writerFactory;
    private MovieFileOutputSettings settings;
    private IMovieFileWriter? writer;
    private int? frameWidth;
    private int? frameHeight;
    private bool isInitialized;
    private bool isRecordingRequested;

    public MovieFileOutputNode(
        MovieFileOutputSettings settings,
        Func<MovieFileOutputSettings, int, int, IMovieFileWriter>? writerFactory = null)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.settings.Validate();
        this.writerFactory = writerFactory ?? OpenCvMovieFileWriter.Create;
    }

    public NodeDefinition Definition => MovieFileOutputBlock.Definition;

    public bool IsRecording
    {
        get
        {
            lock (gate)
            {
                return isRecordingRequested;
            }
        }
    }

    public MovieFileOutputSettings Settings
    {
        get
        {
            lock (gate)
            {
                return settings;
            }
        }
    }

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        isInitialized = true;
        return ValueTask.CompletedTask;
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();

        if (!isInitialized)
        {
            throw new InvalidOperationException("The node must be initialized before it receives packets.");
        }

        if (string.Equals(inputPortId, MovieFileOutputBlock.PayloadInputPortId, StringComparison.Ordinal))
        {
            if (packet is not JsonMessage message)
            {
                throw new ArgumentException("Movie File Output Payload input accepts JSON Message packets only.", nameof(packet));
            }

            HandlePayload(message.Payload);
            return ValueTask.CompletedTask;
        }

        if (!string.Equals(inputPortId, MovieFileOutputBlock.ImageInputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not ImageFrame image)
        {
            throw new ArgumentException("Movie File Output accepts ImageFrame packets only.", nameof(packet));
        }

        if (image.Width <= 0 || image.Height <= 0)
        {
            throw new ArgumentException("Movie File Output requires images with non-zero width and height.", nameof(packet));
        }

        lock (gate)
        {
            if (isRecordingRequested)
            {
                WriteFrame(image);
            }
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!isInitialized)
        {
            throw new InvalidOperationException("The node must be initialized before it starts.");
        }

        lock (gate)
        {
            if (settings.StartOnFlowStart)
            {
                StartRecording();
            }
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        lock (gate)
        {
            StopRecording();
        }

        return ValueTask.CompletedTask;
    }

    private void HandlePayload(JsonElement payload)
    {
        lock (gate)
        {
            var updatedSettings = settings.ApplyPayload(payload);
            string? command = null;
            if (payload.TryGetProperty("command", out var commandElement))
            {
                if (commandElement.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException("Movie File Output field 'command' must be a string.", "command");
                }

                command = commandElement.GetString();
                if (!string.Equals(command, "Start", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(command, "Stop", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("Movie File Output command must be Start or Stop.", "command");
                }
            }

            if (writer is not null && updatedSettings != settings)
            {
                throw new InvalidOperationException("Movie File Output settings cannot change while the writer is open. Stop recording before changing settings.");
            }

            settings = updatedSettings;
            if (command is null)
            {
                return;
            }

            if (string.Equals(command, "Start", StringComparison.OrdinalIgnoreCase))
            {
                StartRecording();
            }
            else if (string.Equals(command, "Stop", StringComparison.OrdinalIgnoreCase))
            {
                StopRecording();
            }
        }
    }

    private void StartRecording()
    {
        if (isRecordingRequested)
        {
            return;
        }

        settings.Validate(requireFilePath: true);
        if (File.Exists(settings.FilePath) && !settings.OverwriteExisting)
        {
            throw new IOException($"Movie File Output will not overwrite existing file '{settings.FilePath}'. Enable overwriteExisting or choose another path.");
        }

        isRecordingRequested = true;
    }

    private void StopRecording()
    {
        var currentWriter = writer;
        writer = null;
        frameWidth = null;
        frameHeight = null;
        isRecordingRequested = false;
        currentWriter?.Dispose();
    }

    private void WriteFrame(ImageFrame image)
    {
        if (writer is null)
        {
            settings.Validate(requireFilePath: true);
            if (File.Exists(settings.FilePath) && !settings.OverwriteExisting)
            {
                throw new IOException($"Movie File Output will not overwrite existing file '{settings.FilePath}'. Enable overwriteExisting or choose another path.");
            }

            var directory = Path.GetDirectoryName(Path.GetFullPath(settings.FilePath));
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            writer = writerFactory(settings, image.Width, image.Height);
            frameWidth = image.Width;
            frameHeight = image.Height;
        }
        else if (frameWidth != image.Width || frameHeight != image.Height)
        {
            throw new InvalidOperationException(
                $"Movie File Output frame size changed from {frameWidth}x{frameHeight} to {image.Width}x{image.Height}. Stop recording and start a new file to change dimensions.");
        }

        writer.Write(image);
    }
}

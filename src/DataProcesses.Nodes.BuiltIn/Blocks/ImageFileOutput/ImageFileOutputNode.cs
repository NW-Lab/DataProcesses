using OpenCvSharp;

using DataProcesses.Nodes.BuiltIn.Imaging;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;

/// <summary>
/// Writes incoming images to files with OpenCV.
/// </summary>
public sealed class ImageFileOutputNode : INode
{
    private readonly object gate = new();
    private readonly Action<string, ImageFrame> writeImage;
    private ImageFileOutputSettings settings;
    private long nextSequenceNumber = 1;
    private bool isInitialized;

    public ImageFileOutputNode(
        ImageFileOutputSettings settings,
        Action<string, ImageFrame>? writeImage = null)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.settings.Validate();
        this.writeImage = writeImage ?? WriteWithOpenCv;
    }

    public NodeDefinition Definition => ImageFileOutputBlock.Definition;

    public string? LastWrittenPath { get; private set; }

    public ImageFileOutputSettings Settings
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

        if (string.Equals(inputPortId, ImageFileOutputBlock.PayloadInputPortId, StringComparison.Ordinal))
        {
            if (packet is not JsonMessage message)
            {
                throw new ArgumentException("Image File Output Payload input accepts JSON Message packets only.", nameof(packet));
            }

            lock (gate)
            {
                settings = settings.ApplyPayload(message.Payload);
            }

            return ValueTask.CompletedTask;
        }

        if (!string.Equals(inputPortId, ImageFileOutputBlock.ImageInputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not ImageFrame image)
        {
            throw new ArgumentException("Image File Output accepts ImageFrame packets only.", nameof(packet));
        }

        if (image.Width <= 0 || image.Height <= 0)
        {
            throw new ArgumentException("Image File Output requires images with non-zero width and height.", nameof(packet));
        }

        lock (gate)
        {
            settings.Validate(requireFilePath: true);
            var outputPath = settings.WriteMode == ImageFileOutputWriteMode.Sequence
                ? GetNextSequencePath(settings.FilePath)
                : settings.FilePath;
            EnsureOutputDirectoryExists(outputPath);
            writeImage(outputPath, image);
            LastWrittenPath = outputPath;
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

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    private string GetNextSequencePath(string basePath)
    {
        var directory = Path.GetDirectoryName(basePath) ?? string.Empty;
        var baseName = Path.GetFileNameWithoutExtension(basePath);
        var extension = Path.GetExtension(basePath);

        while (true)
        {
            var suffix = nextSequenceNumber.ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
            nextSequenceNumber++;
            var fileName = $"{baseName}_{suffix}{extension}";
            var candidate = Path.Combine(directory, fileName);
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }
    }

    private static void EnsureOutputDirectoryExists(string filePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static void WriteWithOpenCv(string filePath, ImageFrame image)
    {
        using var bgr = OpenCvImageFrameConverter.ToBgrMat(image);
        if (!Cv2.ImWrite(filePath, bgr))
        {
            throw new IOException($"OpenCV could not write image file '{filePath}'.");
        }
    }
}

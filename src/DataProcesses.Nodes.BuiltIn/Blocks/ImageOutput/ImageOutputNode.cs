using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

/// <summary>
/// Retains a bounded preview of the latest incoming image for the Dashboard.
/// </summary>
public sealed class ImageOutputNode : INode
{
    public const int MaximumPreviewBytes = 262_144;

    private bool isInitialized;

    public NodeDefinition Definition => ImageOutputBlock.Definition;

    public ImageOutputSnapshot? LatestSnapshot { get; private set; }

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

        if (!string.Equals(inputPortId, ImageOutputBlock.InputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not ImageFrame image)
        {
            throw new ArgumentException("ImageOut accepts ImageFrame packets only.", nameof(packet));
        }

        if (image.Width == 0 || image.Height == 0)
        {
            throw new ArgumentException("ImageOut requires images with non-zero width and height.", nameof(packet));
        }

        LatestSnapshot = new ImageOutputSnapshot(
            image.Name,
            image.Width,
            image.Height,
            image.PixelFormat,
            image.PixelsInterleaved.Length,
            BuildPreview(image.PixelsInterleaved),
            image.SequenceNumber,
            image.Timestamp);

        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    private static ReadOnlyMemory<byte> BuildPreview(ReadOnlyMemory<byte> source)
    {
        if (source.Length <= MaximumPreviewBytes)
        {
            return source;
        }

        return source.Span[..MaximumPreviewBytes].ToArray();
    }
}

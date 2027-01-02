using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;

/// <summary>
/// Measures the arrival rate of image frames and emits it as a one-sample time series.
/// </summary>
public sealed class FpsMeasurementNode : INode
{
    private readonly TimeProvider timeProvider;
    private readonly long windowTicks;
    private readonly Queue<long> arrivals = new();

    private INodeContext? _context;

    public FpsMeasurementNode(TimeProvider? timeProvider = null)
    {
        this.timeProvider = timeProvider ?? TimeProvider.System;
        windowTicks = (long)(FpsMeasurementBlock.MeasurementWindow.TotalSeconds * this.timeProvider.TimestampFrequency);
    }

    public NodeDefinition Definition => FpsMeasurementBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        arrivals.Clear();
        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(inputPortId, FpsMeasurementBlock.InputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not ImageFrame image)
        {
            throw new ArgumentException("FpsMeasurement accepts Image input only.", nameof(packet));
        }

        var context = _context
            ?? throw new InvalidOperationException("The node must be initialized before it receives packets.");

        var now = timeProvider.GetTimestamp();
        arrivals.Enqueue(now);

        // Keep at least two arrivals so frame rates below 1 FPS remain measurable.
        while (arrivals.Count > 2 && now - arrivals.Peek() > windowTicks)
        {
            arrivals.Dequeue();
        }

        if (arrivals.Count < 2)
        {
            return;
        }

        var elapsedTicks = now - arrivals.Peek();
        var fps = elapsedTicks <= 0
            ? 0d
            : (arrivals.Count - 1) * (double)timeProvider.TimestampFrequency / elapsedTicks;

        var outputFrame = new FastStreamFrame(
            ResolveTimestampNanoseconds(image),
            0,
            [FpsMeasurementBlock.OutputChannelName],
            [new[] { fps }.AsMemory()],
            image.SequenceNumber);

        await context.EmitAsync(FpsMeasurementBlock.OutputPortId, outputFrame, cancellationToken);
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        arrivals.Clear();
        return ValueTask.CompletedTask;
    }

    private static long ResolveTimestampNanoseconds(ImageFrame image) =>
        image.Timestamp is { } timestamp
            ? (timestamp - DateTimeOffset.UnixEpoch).Ticks * 100L
            : image.SequenceNumber;
}

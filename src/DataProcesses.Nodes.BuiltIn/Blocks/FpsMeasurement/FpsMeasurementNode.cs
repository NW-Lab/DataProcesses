using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;

/// <summary>
/// Measures the arrival rate of image frames and emits it as a one-sample time series.
/// </summary>
public sealed class FpsMeasurementNode : INode
{
    private readonly TimeProvider timeProvider;
    private readonly long windowTicks;
    private ArrivalHistory history = new();
    private bool usesSession;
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

        // The desktop re-runs the flow for each captured frame; the session keeps the history across those runs.
        usesSession = context is IFlowSessionNodeContext;
        history = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(static () => new ArrivalHistory())
            : new ArrivalHistory();
        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!usesSession)
        {
            history.Clear();
        }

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

        if (history.Record(timeProvider.GetTimestamp(), windowTicks) is not { } measurement)
        {
            return;
        }

        var frequency = (double)timeProvider.TimestampFrequency;
        var fps = measurement.WindowTicks <= 0 ? 0d : measurement.IntervalCount * frequency / measurement.WindowTicks;

        // A time-series frame needs a positive period; use the actual spacing since the previous frame.
        var samplePeriodNanoseconds = Math.Max(1L, (long)(measurement.LastIntervalTicks * 1_000_000_000d / frequency));
        var outputFrame = new FastStreamFrame(
            ResolveTimestampNanoseconds(image),
            samplePeriodNanoseconds,
            [FpsMeasurementBlock.OutputChannelName],
            [new[] { fps }.AsMemory()],
            image.SequenceNumber);

        await context.EmitAsync(FpsMeasurementBlock.OutputPortId, outputFrame, cancellationToken);
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!usesSession)
        {
            history.Clear();
        }

        return ValueTask.CompletedTask;
    }

    private static long ResolveTimestampNanoseconds(ImageFrame image) =>
        image.Timestamp is { } timestamp
            ? (timestamp - DateTimeOffset.UnixEpoch).Ticks * 100L
            : image.SequenceNumber;

    private sealed class ArrivalHistory
    {
        private readonly Queue<long> arrivals = new();
        private long? previous;

        public (int IntervalCount, long WindowTicks, long LastIntervalTicks)? Record(long now, long windowTicks)
        {
            lock (arrivals)
            {
                var lastIntervalTicks = previous is { } last ? now - last : 0L;
                previous = now;
                arrivals.Enqueue(now);

                // Keep at least two arrivals so frame rates below 1 FPS remain measurable.
                while (arrivals.Count > 2 && now - arrivals.Peek() > windowTicks)
                {
                    arrivals.Dequeue();
                }

                if (arrivals.Count < 2)
                {
                    return null;
                }

                return (arrivals.Count - 1, now - arrivals.Peek(), lastIntervalTicks);
            }
        }

        public void Clear()
        {
            lock (arrivals)
            {
                arrivals.Clear();
                previous = null;
            }
        }
    }
}

using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;

public sealed class ChartOutputNode(StreamChartTSSettings settings) : IConnectionAwareNode
{
    private ChartOutputSessionState? state;
    private IInputSchemaAwareNodeContext? schemaContext;

    public NodeDefinition Definition => ChartOutputBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        schemaContext = context as IInputSchemaAwareNodeContext;
        state = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(() => new ChartOutputSessionState())
            : new ChartOutputSessionState();
        return ValueTask.CompletedTask;
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
        OnPacketAsync(inputPortId, packet, string.Empty, string.Empty, null, cancellationToken);

    public ValueTask OnPacketAsync(
        string inputPortId, IDataPacket packet, string sourceNodeId, string sourcePortId,
        string? connectionTag, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        if (!ChartOutputBlock.TryGetInputIndex(inputPortId, out var index))
        {
            throw new ArgumentException($"Unknown chart input '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not FastStreamFrame frame)
        {
            throw new ArgumentException("ChartOutput accepts time-series frames only.", nameof(packet));
        }

        var schema = schemaContext is not null && !string.IsNullOrEmpty(sourceNodeId) && !string.IsNullOrEmpty(sourcePortId)
            ? schemaContext.GetResolvedInputSchema(inputPortId, sourceNodeId, sourcePortId)
            : PortDataSchema.TimeSeries1D;
        (state ?? throw new InvalidOperationException("The node must be initialized before receiving packets."))
            .Append(index, schema, frame, settings);
        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (state is null)
        {
            throw new InvalidOperationException("The node must be initialized before starting.");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }
}

public sealed class ChartOutputSessionState
{
    private readonly object gate = new();
    private readonly StreamChartTSHistory history = new(ChartOutputBlock.MaximumSeries);
    private readonly string?[] names = new string?[ChartOutputBlock.MaximumSeries];
    private readonly int?[] owners = new int?[ChartOutputBlock.MaximumSeries];
    private PortDataSchema? activeSchema;

    public void Append(int inputIndex, PortDataSchema schema, FastStreamFrame frame, StreamChartTSSettings settings)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(settings);
        if (inputIndex is < 1 or > ChartOutputBlock.MaximumSeries)
        {
            throw new ArgumentOutOfRangeException(nameof(inputIndex));
        }

        if (schema is not (PortDataSchema.TimeSeries1D or PortDataSchema.FixedRateTimeSeries1D))
        {
            throw new ArgumentException("ChartOutput requires a TS or FS schema.", nameof(schema));
        }

        if (schema == PortDataSchema.FixedRateTimeSeries1D && (inputIndex != 1 || frame.SampleRateHertz is not > 0))
        {
            throw new ArgumentException("FS frames require input 1 and a positive sample rate.", nameof(frame));
        }

        if (frame.ChannelCount == 0 || frame.SampleCount == 0)
        {
            return;
        }

        if (!frame.HasValidTiming)
        {
            throw new ArgumentException("Chart frames require valid timing.", nameof(frame));
        }

        if (frame.ChannelNames.Count != frame.ChannelCount)
        {
            throw new ArgumentException("Channel names must match the channel count.", nameof(frame));
        }

        var firstChannel = schema == PortDataSchema.TimeSeries1D && frame.ChannelCount > 1
            && string.Equals(frame.ChannelNames[0], "millis", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var channelCount = frame.ChannelCount - firstChannel;
        if (inputIndex + channelCount - 1 > ChartOutputBlock.MaximumSeries)
        {
            throw new ArgumentException("The input exceeds the maximum of 16 chart series.", nameof(frame));
        }

        lock (gate)
        {
            if (activeSchema is not null && activeSchema != schema)
            {
                throw new InvalidOperationException("A chart cannot mix TS and FS inputs.");
            }

            for (var channel = 0; channel < frame.ChannelCount; channel++)
            {
                if (frame.Samples[channel].Length != frame.SampleCount)
                {
                    throw new ArgumentException("All channels must have the same sample count.", nameof(frame));
                }

                foreach (var value in frame.Samples[channel].Span)
                {
                    if (!double.IsFinite(value))
                    {
                        throw new ArgumentException("Chart samples must be finite.", nameof(frame));
                    }
                }

                if (channel < firstChannel)
                {
                    continue;
                }

                var series = inputIndex - 1 + channel - firstChannel;
                if (owners[series] is int owner && owner != inputIndex)
                {
                    throw new InvalidOperationException($"Chart series {series + 1} is already occupied by another input.");
                }
            }

            activeSchema = schema;
            for (var channel = firstChannel; channel < frame.ChannelCount; channel++)
            {
                var series = inputIndex - 1 + channel - firstChannel;
                owners[series] = inputIndex;
                names[series] = frame.ChannelNames[channel];
                history.Append(series + 1, frame.StartTimeUnixNanoseconds, frame.SamplePeriodNanoseconds,
                    frame.Samples[channel].Span, settings, frame.SampleRateHertz);
            }
        }
    }

    public ChartOutputSnapshot Render(StreamChartTSSettings settings, IReadOnlyList<bool> visibleChannels)
    {
        lock (gate)
        {
            return new ChartOutputSnapshot(history.Render(settings, visibleChannels), names.ToArray());
        }

    }

    public IReadOnlyList<string?> GetSeriesNames()
    {
        lock (gate)
        {
            return names.ToArray();
        }
    }
}

public sealed record ChartOutputSnapshot(StreamChartTSImage Image, IReadOnlyList<string?> SeriesNames);

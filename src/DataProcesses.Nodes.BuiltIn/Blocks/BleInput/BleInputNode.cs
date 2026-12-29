using DataProcesses.Nodes.BuiltIn.Blocks.BleInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputVector;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleInput;

public sealed class BleInputNode : INode
{
    private readonly BleInputSettings settings;
    private readonly Func<DateTimeOffset> getTimestamp;
    private readonly Func<CancellationToken, IAsyncEnumerable<ReadOnlyMemory<byte>>> notificationSourceFactory;
    private INode? selectedNode;

    public BleInputNode(
        BleInputSettings settings,
        Func<DateTimeOffset>? getTimestamp = null,
        Func<CancellationToken, IAsyncEnumerable<ReadOnlyMemory<byte>>>? notificationSourceFactory = null)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        getTimestamp ??= static () => DateTimeOffset.UtcNow;
        this.getTimestamp = getTimestamp;
        this.notificationSourceFactory = notificationSourceFactory
            ?? (token => BleInputTSNotificationSource.ReadNotificationsAsync(this.settings.ToTimeSeriesSettings(), token));
    }

    public NodeDefinition Definition => BleInputBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        if (context is not IOutputSchemaAwareNodeContext schemaContext)
        {
            throw new InvalidOperationException("BLE Input requires a context that resolves connected output schemas.");
        }

        var schema = schemaContext.GetResolvedOutputSchema(BleInputBlock.DataPortId);
        selectedNode = schema switch
        {
            PortDataSchema.Unspecified or PortDataSchema.TimeSeries1D => CreateTimeSeriesNode(),
            PortDataSchema.FixedRateTimeSeries1D => CreateFixedRateNode(),
            PortDataSchema.NumericVector1D => CreateVectorNode(),
            _ => throw new InvalidOperationException($"BLE Input does not support output schema '{schema}'."),
        };

        await selectedNode.InitializeAsync(
            new UnifiedOutputContext(context),
            cancellationToken).ConfigureAwait(false);
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("BLE Input does not define input ports.");
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        return GetSelectedNode().StartAsync(cancellationToken);
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        return GetSelectedNode().StopAsync(cancellationToken);
    }

    private INode CreateTimeSeriesNode()
    {
        return new BleInputTSNode(
            settings.ToTimeSeriesSettings(),
            getTimestamp,
            (_, token) => notificationSourceFactory(token));
    }

    private INode CreateFixedRateNode()
    {
        return new BleInputFSNode(
            settings.ToFixedRateSettings(),
            getTimestamp,
            (_, token) => notificationSourceFactory(token));
    }

    private INode CreateVectorNode()
    {
        return new BleInputVectorNode(
            settings.ToVectorSettings(),
            getTimestamp,
            (_, token) => notificationSourceFactory(token));
    }

    private INode GetSelectedNode()
    {
        return selectedNode
            ?? throw new InvalidOperationException("BLE Input must be initialized before it runs.");
    }

    private sealed class UnifiedOutputContext(INodeContext innerContext) : INodeContext
    {
        public string NodeId => innerContext.NodeId;

        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            return innerContext.EmitAsync(BleInputBlock.DataPortId, packet, cancellationToken);
        }
    }
}

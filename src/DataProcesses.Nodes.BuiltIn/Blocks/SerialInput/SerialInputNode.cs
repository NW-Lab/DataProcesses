using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputVector;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public sealed class SerialInputNode : INode
{
    private readonly SerialInputSettings settings;
    private readonly Func<DateTimeOffset>? getTimestamp;
    private readonly Func<CancellationToken, IAsyncEnumerable<string>>? lineSource;
    private INode? node;

    public SerialInputNode(
        SerialInputSettings settings,
        Func<DateTimeOffset>? getTimestamp = null,
        Func<CancellationToken, IAsyncEnumerable<string>>? lineSource = null)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        settings.Validate();
        this.getTimestamp = getTimestamp;
        this.lineSource = lineSource;
    }

    public NodeDefinition Definition => SerialInputBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (context is IOutputSchemaAwareNodeContext schemaContext)
        {
            var schema = schemaContext.GetResolvedOutputSchema(SerialInputBlock.DataPortId);
            if (schema != PortDataSchema.Unspecified && schema != settings.Format)
            {
                throw new InvalidOperationException("Serial Input output format does not match the connected input schema.");
            }
        }

        node = settings.Format == PortDataSchema.TimeSeries1D
            ? new SerialInputTSNode(settings.Serial, getTimestamp,
                lineSource is null ? null : (_, token) => lineSource(token))
            : new SerialInputVectorNode(settings.ToVectorSettings(), getTimestamp,
                lineSource is null ? null : (_, token) => lineSource(token));
        await node.InitializeAsync(new OutputContext(context), cancellationToken).ConfigureAwait(false);
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("Serial Input does not define input ports.");
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        var selected = GetNode();
        // The existing serial adapters use timeout-based synchronous reads.
        return new ValueTask(Task.Run(async () => await selected.StartAsync(cancellationToken).ConfigureAwait(false), cancellationToken));
    }
    public ValueTask StopAsync(CancellationToken cancellationToken) => GetNode().StopAsync(cancellationToken);

    private INode GetNode() => node ?? throw new InvalidOperationException("Serial Input must be initialized before it runs.");

    private sealed class OutputContext(INodeContext context) : INodeContext
    {
        public string NodeId => context.NodeId;
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            context.EmitAsync(SerialInputBlock.DataPortId, packet, cancellationToken);
    }
}

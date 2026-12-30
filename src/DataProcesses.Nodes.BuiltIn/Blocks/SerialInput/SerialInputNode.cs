using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputVector;
using DataProcesses.Nodes.BuiltIn.SerialConnections;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public sealed class SerialInputNode : INode
{
    private readonly SerialInputSettings settings;
    private readonly Func<DateTimeOffset>? getTimestamp;
    private readonly Func<CancellationToken, IAsyncEnumerable<string>>? lineSource;
    private readonly SerialConnectionPool? connectionPool;
    private SerialConnectionPool.Lease? lease;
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

    internal SerialInputNode(SerialInputSettings settings, SerialConnectionPool connectionPool)
        : this(settings)
    {
        this.connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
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
                throw new InvalidOperationException("SerialIn output format does not match the connected input schema.");
            }
        }

        if (connectionPool is not null)
        {
            lease = await connectionPool.AcquireAsync(settings.Serial.ComPortName, settings.Serial.BaudRate, true, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            var source = lease is null ? lineSource : lease.ReadLinesAsync;
            node = settings.Format == PortDataSchema.TimeSeries1D
                ? new SerialInputTSNode(settings.Serial, getTimestamp,
                    source is null ? null : (_, token) => source(token))
                : new SerialInputVectorNode(settings.ToVectorSettings(), getTimestamp,
                    source is null ? null : (_, token) => source(token));
            await node.InitializeAsync(new OutputContext(context), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            if (lease is not null)
            {
                await lease.DisposeAsync().ConfigureAwait(false);
                lease = null;
            }

            throw;
        }
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("SerialIn does not define input ports.");
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        var selected = GetNode();
        lease?.StartReading();
        // The existing serial adapters use timeout-based synchronous reads.
        return new ValueTask(Task.Run(async () => await selected.StartAsync(cancellationToken).ConfigureAwait(false), cancellationToken));
    }
    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        await GetNode().StopAsync(cancellationToken).ConfigureAwait(false);
        if (lease is not null)
        {
            await lease.DisposeAsync().ConfigureAwait(false);
            lease = null;
        }
    }

    private INode GetNode() => node ?? throw new InvalidOperationException("SerialIn must be initialized before it runs.");

    private sealed class OutputContext(INodeContext context) : INodeContext
    {
        public string NodeId => context.NodeId;
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            context.EmitAsync(SerialInputBlock.DataPortId, packet, cancellationToken);
    }
}

using DataProcesses.Nodes.BuiltIn.Blocks.MovingAverage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;

public sealed class WaveMovingAverageNode(MovingAverageSettings settings) : IConnectionAwareNode
{
    private readonly MovingAverageNode implementation = new(settings);
    private IInputSchemaAwareNodeContext? schemaContext;

    public NodeDefinition Definition => WaveMovingAverageBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        schemaContext = context as IInputSchemaAwareNodeContext;
        return implementation.InitializeAsync(context, cancellationToken);
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
        implementation.OnPacketAsync(inputPortId, packet, cancellationToken);

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, string sourceNodeId, string sourcePortId,
        string? connectionTag, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var schemas = schemaContext ?? throw new InvalidOperationException("WaveMovingAverage requires input schema information.");
        var schema = schemas.GetResolvedInputSchema(inputPortId, sourceNodeId, sourcePortId);
        if (schema is not (PortDataSchema.TimeSeries1D or PortDataSchema.FixedRateTimeSeries1D))
        {
            throw new ArgumentException("WaveMovingAverage requires a time-series input schema.", nameof(packet));
        }
        if (schema == PortDataSchema.FixedRateTimeSeries1D && packet is not FastStreamFrame { SampleRateHertz: > 0 })
        {
            throw new ArgumentException("Fixed-rate input requires a positive sample rate.", nameof(packet));
        }

        return OnPacketAsync(inputPortId, packet, cancellationToken);
    }

    public ValueTask StartAsync(CancellationToken cancellationToken) => implementation.StartAsync(cancellationToken);
    public ValueTask StopAsync(CancellationToken cancellationToken) => implementation.StopAsync(cancellationToken);
}

using DataProcesses.Nodes.BuiltIn.Blocks.FilterFS;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;

public sealed class WaveFrequencyFilterNode(FilterFSSettings settings) : IConnectionAwareNode
{
    private readonly FilterTSNode implementation = new(settings.ToFilterTSSettings());
    private IInputSchemaAwareNodeContext? schemaContext;

    public NodeDefinition Definition => WaveFrequencyFilterBlock.Definition;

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
        var schemas = schemaContext ?? throw new InvalidOperationException("WaveFrequencyFilter requires input schema information.");
        var schema = schemas.GetResolvedInputSchema(inputPortId, sourceNodeId, sourcePortId);
        if (schema is not (PortDataSchema.TimeSeries1D or PortDataSchema.FixedRateTimeSeries1D))
        {
            throw new ArgumentException("WaveFrequencyFilter requires a time-series input schema.", nameof(packet));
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

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests;

internal sealed class RecordingNodeContext : IOutputSchemaAwareNodeContext
{
    private readonly List<EmittedPacket> _emittedPackets = [];

    public string NodeId { get; init; } = "test-node";

    public PortDataSchema ResolvedOutputSchema { get; init; } = PortDataSchema.TimeSeries1D;

    public IReadOnlyList<EmittedPacket> EmittedPackets => _emittedPackets;

    public PortDataSchema GetResolvedOutputSchema(string outputPortId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPortId);
        return ResolvedOutputSchema;
    }

    public ValueTask EmitAsync(
        string outputPortId,
        IDataPacket packet,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        _emittedPackets.Add(new EmittedPacket(outputPortId, packet));
        return ValueTask.CompletedTask;
    }
}

internal sealed record EmittedPacket(string OutputPortId, IDataPacket Packet);

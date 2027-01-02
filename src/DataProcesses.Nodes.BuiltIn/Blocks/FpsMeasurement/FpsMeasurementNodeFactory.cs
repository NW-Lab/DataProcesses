using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;

/// <summary>
/// Creates independent runtime instances of the FpsMeasurement Block.
/// </summary>
public sealed class FpsMeasurementNodeFactory : INodeFactory
{
    private readonly TimeProvider timeProvider;

    public FpsMeasurementNodeFactory(TimeProvider? timeProvider = null)
    {
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public NodeDefinition Definition => FpsMeasurementBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new FpsMeasurementNode(timeProvider);
    }
}

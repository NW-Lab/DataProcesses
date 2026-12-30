using DataProcesses.Nodes.BuiltIn.Blocks.MovingAverage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;

public sealed class WaveMovingAverageNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => WaveMovingAverageBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new WaveMovingAverageNode(MovingAverageSettings.FromJson(settingsJson));
    }
}

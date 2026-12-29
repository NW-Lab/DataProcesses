using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartVector;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;

public sealed class HeatmapOutputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => HeatmapOutputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new HeatmapOutputNode(StreamChartVectorSettings.Default);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        ArgumentNullException.ThrowIfNull(settingsJson);
        return new HeatmapOutputNode(StreamChartVectorSettings.FromJson(settingsJson));
    }
}

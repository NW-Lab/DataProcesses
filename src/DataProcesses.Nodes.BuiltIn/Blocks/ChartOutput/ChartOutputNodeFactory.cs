using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;

public sealed class ChartOutputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => ChartOutputBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new ChartOutputNode(StreamChartTSSettings.FromJson(settingsJson));
    }
}

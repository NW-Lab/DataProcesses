using DataProcesses.Nodes.BuiltIn.Blocks.FilterFS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;

public sealed class WaveFrequencyFilterNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => WaveFrequencyFilterBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new WaveFrequencyFilterNode(FilterFSSettings.FromJson(settingsJson));
    }
}

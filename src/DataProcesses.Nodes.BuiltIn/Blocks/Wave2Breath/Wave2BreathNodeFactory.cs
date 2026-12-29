using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;

/// <summary>
/// Creates independent runtime instances of the Wave2Breath Block.
/// </summary>
public sealed class Wave2BreathNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => Wave2BreathBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new Wave2BreathNode(Wave2BreathSettings.Default);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new Wave2BreathNode(Wave2BreathSettings.FromJson(settingsJson));
    }
}
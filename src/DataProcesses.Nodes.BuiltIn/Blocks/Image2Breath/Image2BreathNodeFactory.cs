using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;

/// <summary>
/// Creates independent runtime instances of the Image2Breath Block.
/// </summary>
public sealed class Image2BreathNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => Image2BreathBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new Image2BreathNode(Image2BreathSettings.Default);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new Image2BreathNode(Image2BreathSettings.FromJson(settingsJson));
    }
}
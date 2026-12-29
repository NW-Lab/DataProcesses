using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

public sealed class TextOutputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => TextOutputBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new TextOutputNode(TextOutputSettings.FromJson(settingsJson));
    }
}

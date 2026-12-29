using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;

public sealed class TextFileOutputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => TextFileOutputBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new TextFileOutputNode(TextOutputSettings.FromJson(settingsJson));
    }
}

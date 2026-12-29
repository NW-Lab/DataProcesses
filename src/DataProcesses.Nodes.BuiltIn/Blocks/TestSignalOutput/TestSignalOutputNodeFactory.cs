using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;

public sealed class TestSignalOutputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => TestSignalOutputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new TestSignalOutputNode("{}");
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new TestSignalOutputNode(settingsJson);
    }
}

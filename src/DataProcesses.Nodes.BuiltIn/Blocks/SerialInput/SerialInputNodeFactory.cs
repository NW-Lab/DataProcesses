using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public sealed class SerialInputNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => SerialInputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new SerialInputNode(SerialInputSettings.Default);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new SerialInputNode(SerialInputSettings.FromJson(settingsJson));
    }
}

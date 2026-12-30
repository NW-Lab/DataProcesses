using DataProcesses.Plugin.Abstractions;
using DataProcesses.Nodes.BuiltIn.SerialConnections;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public sealed class SerialInputNodeFactory : IConfiguredNodeFactory
{
    private readonly SerialConnectionPool connections;

    public SerialInputNodeFactory() : this(new SerialConnectionPool()) { }

    internal SerialInputNodeFactory(SerialConnectionPool connections) => this.connections = connections;

    public NodeDefinition Definition => SerialInputBlock.Definition;

    public INode CreateNode(string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new SerialInputNode(SerialInputSettings.Default, connections);
    }

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new SerialInputNode(SerialInputSettings.FromJson(settingsJson), connections);
    }
}

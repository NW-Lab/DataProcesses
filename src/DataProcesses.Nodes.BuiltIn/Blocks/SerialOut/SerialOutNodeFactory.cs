using DataProcesses.Nodes.BuiltIn.SerialConnections;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;

public sealed class SerialOutNodeFactory : IConfiguredNodeFactory
{
    private readonly SerialConnectionPool connections;

    public SerialOutNodeFactory() : this(new SerialConnectionPool()) { }

    internal SerialOutNodeFactory(SerialConnectionPool connections) => this.connections = connections;

    public NodeDefinition Definition => SerialOutBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new SerialOutNode(SerialOutSettings.FromJson(settingsJson), connections);
    }
}

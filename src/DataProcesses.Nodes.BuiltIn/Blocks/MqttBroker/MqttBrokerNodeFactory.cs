using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;

public sealed class MqttBrokerNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => MqttBrokerBlock.Definition;
    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new MqttBrokerNode(MqttBrokerSettings.FromJson(settingsJson));
    }
}

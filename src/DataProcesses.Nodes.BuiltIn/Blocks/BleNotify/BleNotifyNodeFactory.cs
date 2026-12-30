using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;

public sealed class BleNotifyNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => BleNotifyBlock.Definition;
    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new BleNotifyNode(BleNotifySettings.FromJson(settingsJson));
    }
}

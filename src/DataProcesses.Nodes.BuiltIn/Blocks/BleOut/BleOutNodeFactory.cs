using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleOut;

public sealed class BleOutNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => BleOutBlock.Definition;
    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");
    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new BleOutNode(BleOutSettings.FromJson(settingsJson));
    }
}

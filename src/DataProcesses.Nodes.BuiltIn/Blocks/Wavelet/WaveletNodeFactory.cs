using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;

public sealed class WaveletNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => WaveletBlock.Definition;
    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new WaveletNode(WaveletSettings.FromJson(settingsJson));
    }
}

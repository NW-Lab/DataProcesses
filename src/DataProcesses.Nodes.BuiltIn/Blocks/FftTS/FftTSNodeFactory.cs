using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FftTS;

/// <summary>
/// Creates independent runtime instances of the FFT Block.
/// </summary>
public sealed class FftTSNodeFactory : IConfiguredNodeFactory
{
    public NodeDefinition Definition => FftTSBlock.Definition;

    public INode CreateNode(string nodeId) => CreateNode(nodeId, "{}");

    public INode CreateNode(string nodeId, string settingsJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        return new FftTSNode(FftTSSettings.FromJson(settingsJson));
    }
}
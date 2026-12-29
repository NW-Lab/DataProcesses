using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;

public sealed class TextFileOutputNode : IConnectionAwareNode
{
    private readonly TextOutputProcessor processor;

    public TextFileOutputNode(TextOutputSettings settings)
    {
        processor = new TextOutputProcessor(settings, writeFile: true);
    }

    public NodeDefinition Definition => TextFileOutputBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken) =>
        processor.InitializeAsync(context, cancellationToken);

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
        processor.OnPacketAsync(inputPortId, packet, cancellationToken);

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, string sourceNodeId, string sourcePortId,
        string? connectionTag, CancellationToken cancellationToken) =>
        processor.OnPacketAsync(inputPortId, packet, sourceNodeId, sourcePortId, cancellationToken);

    public ValueTask StartAsync(CancellationToken cancellationToken) => processor.StartAsync(cancellationToken);

    public ValueTask StopAsync(CancellationToken cancellationToken) => processor.StopAsync(cancellationToken);
}

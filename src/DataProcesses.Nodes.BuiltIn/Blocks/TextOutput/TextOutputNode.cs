using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

public sealed class TextOutputNode : IConnectionAwareNode
{
    private readonly TextOutputProcessor processor;

    public TextOutputNode(TextOutputSettings settings)
    {
        processor = new TextOutputProcessor(settings, writeFile: false);
    }

    public NodeDefinition Definition => TextOutputBlock.Definition;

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

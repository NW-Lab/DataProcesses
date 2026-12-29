using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartVector;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;

public sealed class HeatmapOutputNode : INode
{
    private readonly StreamChartVectorNode renderer;
    private INodeContext? context;

    public HeatmapOutputNode(StreamChartVectorSettings settings)
    {
        renderer = new StreamChartVectorNode(settings);
    }

    public NodeDefinition Definition => HeatmapOutputBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        await renderer.InitializeAsync(context, cancellationToken).ConfigureAwait(false);
        this.context = context;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        var initializedContext = context ?? throw new InvalidOperationException("The node must be initialized before it receives packets.");
        await renderer.OnPacketAsync(inputPortId, packet, cancellationToken).ConfigureAwait(false);
        var vector = (NumericVectorFrame)packet;
        var image = renderer.Render();
        await initializedContext.EmitAsync(
            HeatmapOutputBlock.ImageOutputPortId,
            new ImageFrame(vector.Name, image.Width, image.Height, ImagePixelFormat.Rgb24,
                image.PixelsRgb24, vector.SequenceNumber, vector.Timestamp),
            cancellationToken).ConfigureAwait(false);
    }

    public ValueTask StartAsync(CancellationToken cancellationToken) => renderer.StartAsync(cancellationToken);

    public ValueTask StopAsync(CancellationToken cancellationToken) => renderer.StopAsync(cancellationToken);
}

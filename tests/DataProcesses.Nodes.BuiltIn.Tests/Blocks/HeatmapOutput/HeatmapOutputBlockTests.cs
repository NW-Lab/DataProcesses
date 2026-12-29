using System.Diagnostics;

using DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartVector;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.HeatmapOutput;

public sealed class HeatmapOutputBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_PreservesVectorInputAndAddsImageOutput()
    {
        Assert.Equal(StreamChartVectorBlock.TypeId, HeatmapOutputBlock.TypeId);
        var input = Assert.Single(HeatmapOutputBlock.Definition.Ports, p => p.Id == HeatmapOutputBlock.InputPortId);
        var output = Assert.Single(HeatmapOutputBlock.Definition.Ports, p => p.Id == HeatmapOutputBlock.ImageOutputPortId);
        Assert.Equal(PortDataSchema.NumericVector1D, input.DataSchema);
        Assert.Equal(PortDirection.Output, output.Direction);
        Assert.Equal(PortDataSchema.Image2D, output.DataSchema);
    }

    [Fact]
    public async Task OnPacket_EmitsRenderedImageWithInputMetadata()
    {
        var context = new RecordingNodeContext();
        var node = new HeatmapOutputNode(StreamChartVectorSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        var timestamp = DateTimeOffset.UnixEpoch;
        var input = new NumericVectorFrame("vector", new double[] { 0, 0.5, 1 }, 7, timestamp);

        await node.OnPacketAsync(HeatmapOutputBlock.InputPortId, input, CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(HeatmapOutputBlock.ImageOutputPortId, emitted.OutputPortId);
        var image = Assert.IsType<ImageFrame>(emitted.Packet);
        Assert.Equal(640, image.Width);
        Assert.Equal(3, image.Height);
        Assert.Equal(ImagePixelFormat.Rgb24, image.PixelFormat);
        Assert.Equal(7, image.SequenceNumber);
        Assert.Equal(timestamp, image.Timestamp);
        Assert.Equal(640 * 3 * 3, image.PixelsInterleaved.Length);
    }

    [Fact]
    public async Task OnPacket_RejectsWrongPacketWithoutEmittingImage()
    {
        var context = new RecordingNodeContext();
        var node = new HeatmapOutputNode(StreamChartVectorSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        var message = new JsonMessage("test", System.Text.Json.JsonSerializer.SerializeToElement(new { }), DateTimeOffset.UnixEpoch);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(HeatmapOutputBlock.InputPortId, message, CancellationToken.None));

        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task OnPacket_MeasuresFullSizeRendering()
    {
        var context = new CountingContext();
        var node = new HeatmapOutputNode(StreamChartVectorSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        var vector = new NumericVectorFrame("synthetic", new double[512], 1);
        await node.OnPacketAsync(HeatmapOutputBlock.InputPortId, vector, CancellationToken.None);

        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var stopwatch = Stopwatch.StartNew();
        const int frames = 10;
        for (var index = 0; index < frames; index++)
        {
            await node.OnPacketAsync(HeatmapOutputBlock.InputPortId, vector, CancellationToken.None);
        }

        stopwatch.Stop();
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
        output.WriteLine($"10 640x512 heatmaps: {stopwatch.Elapsed.TotalMilliseconds:F2} ms, {allocated} process-wide allocated bytes.");
        Assert.Equal(frames + 1, context.Count);
    }

    private sealed class CountingContext : INodeContext
    {
        public string NodeId => "heatmap";

        public int Count { get; private set; }

        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Count++;
            return ValueTask.CompletedTask;
        }
    }
}

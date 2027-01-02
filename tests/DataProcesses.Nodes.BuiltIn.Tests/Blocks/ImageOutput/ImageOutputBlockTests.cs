using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.ImageOutput;

public sealed class ImageOutputBlockTests
{
    [Fact]
    public void Definition_DeclaresOnlyTheRequiredImageInput()
    {
        var imagePort = Assert.Single(ImageOutputBlock.Definition.Ports);

        Assert.Equal(ImageOutputBlock.InputPortId, imagePort.Id);
        Assert.Equal("ImageOut", ImageOutputBlock.Definition.DisplayName);
        Assert.Equal("ImageOut", ImageOutputBlock.Definition.Title);
        Assert.Equal(NodeType.Output, ImageOutputBlock.Definition.NodeType);
        Assert.Equal(PortDirection.Input, imagePort.Direction);
        Assert.Equal(PortDataKind.FastStream, imagePort.DataKind);
        Assert.Equal(PortDataSchema.Image2D, imagePort.DataSchema);
        Assert.True(imagePort.IsRequired);
        Assert.DoesNotContain("window", ImageOutputBlock.Definition.Subtitle, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OnPacketAsync_CapturesLatestSnapshot()
    {
        var node = new ImageOutputNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var pixels = new byte[]
        {
            255, 0, 0,
            0, 255, 0,
            0, 0, 255,
            255, 255, 255,
        };
        var image = new ImageFrame(
            name: "camera",
            width: 2,
            height: 2,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: pixels.AsMemory(),
            sequenceNumber: 9,
            timestamp: DateTimeOffset.UnixEpoch);

        await node.OnPacketAsync(ImageOutputBlock.InputPortId, image, CancellationToken.None);

        var snapshot = Assert.IsType<ImageOutputSnapshot>(node.LatestSnapshot);
        Assert.Equal("camera", snapshot.Name);
        Assert.Equal(2, snapshot.Width);
        Assert.Equal(2, snapshot.Height);
        Assert.Equal(ImagePixelFormat.Rgb24, snapshot.PixelFormat);
        Assert.Equal(12, snapshot.SourceByteLength);
        Assert.Equal(9, snapshot.SequenceNumber);
        Assert.True(snapshot.PreviewPixels.Equals(pixels.AsMemory()));
    }

    [Fact]
    public async Task OnPacketAsync_TruncatesPreviewWhenImageExceedsMaximum()
    {
        var node = new ImageOutputNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var pixels = new byte[ImageOutputNode.MaximumPreviewBytes + 32];
        var image = new ImageFrame(
            name: "camera-large",
            width: pixels.Length,
            height: 1,
            pixelFormat: ImagePixelFormat.Gray8,
            pixelsInterleaved: pixels.AsMemory(),
            sequenceNumber: 10);

        await node.OnPacketAsync(ImageOutputBlock.InputPortId, image, CancellationToken.None);

        var snapshot = Assert.IsType<ImageOutputSnapshot>(node.LatestSnapshot);
        Assert.Equal(ImageOutputNode.MaximumPreviewBytes, snapshot.PreviewPixels.Length);
    }

    [Fact]
    public async Task OnPacketAsync_RejectsTheRemovedPayloadPort()
    {
        var node = new ImageOutputNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(ImageOutputBlock.LegacyPayloadInputPortId, CreateGrayImage(), CancellationToken.None));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonImagePackets()
    {
        var node = new ImageOutputNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var vector = new NumericVectorFrame("fft", new double[] { 1, 2, 3 }.AsMemory(), 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(ImageOutputBlock.InputPortId, vector, CancellationToken.None));
    }

    [Fact]
    public async Task OnPacketAsync_HonorsCancellation()
    {
        var node = new ImageOutputNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(ImageOutputBlock.InputPortId, CreateGrayImage(), new CancellationToken(canceled: true)));
    }

    private static ImageFrame CreateGrayImage()
    {
        return new ImageFrame("test", 2, 2, ImagePixelFormat.Gray8, new byte[] { 0, 64, 128, 255 }, 1);
    }
}

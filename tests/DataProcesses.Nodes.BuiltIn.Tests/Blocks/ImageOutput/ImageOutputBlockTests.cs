using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.ImageOutput;

public sealed class ImageOutputBlockTests
{
    [Fact]
    public void Definition_DeclaresRequiredImageAndOptionalPayloadInputs()
    {
        var imagePort = Assert.Single(
            ImageOutputBlock.Definition.Ports,
            static port => port.Id == ImageOutputBlock.InputPortId);
        var payloadPort = Assert.Single(
            ImageOutputBlock.Definition.Ports,
            static port => port.Id == ImageOutputBlock.PayloadInputPortId);

        Assert.Equal("ImageDisplay", ImageOutputBlock.Definition.DisplayName);
        Assert.Equal("ImageDisplay", ImageOutputBlock.Definition.Title);
        Assert.Equal(NodeType.Output, ImageOutputBlock.Definition.NodeType);
        Assert.Equal(PortDataKind.FastStream, imagePort.DataKind);
        Assert.Equal(PortDataSchema.Image2D, imagePort.DataSchema);
        Assert.True(imagePort.IsRequired);
        Assert.Equal(PortDataKind.JsonMessage, payloadPort.DataKind);
        Assert.Equal(PortDataSchema.JsonEnvelope, payloadPort.DataSchema);
        Assert.False(payloadPort.IsRequired);
    }

    [Fact]
    public async Task OnPacketAsync_DisplaysImageAndCapturesLatestSnapshot()
    {
        var displayCalls = new List<(string WindowName, ImageFrame Image, ImageOutputSettings Settings, bool ConfigureWindow)>();
        var node = new ImageOutputNode(
            "image-node",
            ImageOutputSettings.Default,
            (windowName, image, settings, configureWindow) =>
                displayCalls.Add((windowName, image, settings, configureWindow)),
            _ => { });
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
        Assert.Equal(12, snapshot.PreviewPixels.Length);
        Assert.True(snapshot.PreviewPixels.Equals(pixels.AsMemory()));
        var displayCall = Assert.Single(displayCalls);
        Assert.Equal("ImageDisplay (image-node)", displayCall.WindowName);
        Assert.Same(image, displayCall.Image);
        Assert.True(displayCall.ConfigureWindow);
    }

    [Fact]
    public async Task OnPacketAsync_TruncatesPreviewWhenImageExceedsMaximum()
    {
        var node = CreateNode();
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
    public async Task OnPacketAsync_PayloadChangesWindowSettingsForSubsequentImages()
    {
        var displayCalls = new List<(string WindowName, ImageOutputSettings Settings, bool ConfigureWindow)>();
        var closedWindows = new List<string>();
        var node = new ImageOutputNode(
            "image-payload",
            ImageOutputSettings.Default,
            (windowName, _, settings, configureWindow) =>
                displayCalls.Add((windowName, settings, configureWindow)),
            closedWindows.Add);
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var image = CreateGrayImage();

        await node.OnPacketAsync(ImageOutputBlock.InputPortId, image, CancellationToken.None);
        await node.OnPacketAsync(
            ImageOutputBlock.PayloadInputPortId,
            CreateMessage("{\"windowName\":\"Measurement\",\"windowMode\":\"Normal\",\"windowWidth\":1280,\"windowHeight\":720}"),
            CancellationToken.None);
        await node.OnPacketAsync(ImageOutputBlock.InputPortId, image, CancellationToken.None);

        Assert.Equal("ImageDisplay (image-payload)", displayCalls[0].WindowName);
        Assert.True(displayCalls[0].ConfigureWindow);
        Assert.Equal("Measurement", displayCalls[1].WindowName);
        Assert.True(displayCalls[1].ConfigureWindow);
        Assert.Equal(ImageOutputWindowMode.Normal, displayCalls[1].Settings.WindowMode);
        Assert.Equal(1280, displayCalls[1].Settings.WindowWidth);
        Assert.Equal(720, displayCalls[1].Settings.WindowHeight);
        Assert.Equal("ImageDisplay (image-payload)", Assert.Single(closedWindows));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsInvalidPayloadSettings()
    {
        var node = CreateNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            await node.OnPacketAsync(
                ImageOutputBlock.PayloadInputPortId,
                CreateMessage("{\"windowWidth\":0}"),
                CancellationToken.None));
    }

    [Fact]
    public void Factory_CreatesConfiguredNodeFromSavedSettings()
    {
        var factory = new ImageOutputNodeFactory((_, _, _, _) => { }, _ => { });

        var node = Assert.IsType<ImageOutputNode>(
            factory.CreateNode("image-configured", "{\"windowMode\":\"Normal\",\"windowWidth\":1280}"));

        Assert.Equal(ImageOutputWindowMode.Normal, node.Settings.WindowMode);
        Assert.Equal(1280, node.Settings.WindowWidth);
        Assert.Equal(480, node.Settings.WindowHeight);
    }

    [Fact]
    public async Task StopAsync_ClosesTheOpenWindow()
    {
        var closedWindows = new List<string>();
        var node = new ImageOutputNode(
            "image-stop",
            ImageOutputSettings.Default,
            (_, _, _, _) => { },
            closedWindows.Add);
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        await node.OnPacketAsync(ImageOutputBlock.InputPortId, CreateGrayImage(), CancellationToken.None);

        await node.StopAsync(CancellationToken.None);

        Assert.Equal("ImageDisplay (image-stop)", Assert.Single(closedWindows));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonImagePackets()
    {
        var node = CreateNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var vector = new NumericVectorFrame("fft", new double[] { 1, 2, 3 }.AsMemory(), 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(ImageOutputBlock.InputPortId, vector, CancellationToken.None));
    }

    private static ImageOutputNode CreateNode()
    {
        return new ImageOutputNode("image-test", ImageOutputSettings.Default, (_, _, _, _) => { }, _ => { });
    }

    private static ImageFrame CreateGrayImage()
    {
        return new ImageFrame("test", 2, 2, ImagePixelFormat.Gray8, new byte[] { 0, 64, 128, 255 }, 1);
    }

    private static JsonMessage CreateMessage(string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        return new JsonMessage("image-output/config", document.RootElement.Clone(), DateTimeOffset.UnixEpoch);
    }
}



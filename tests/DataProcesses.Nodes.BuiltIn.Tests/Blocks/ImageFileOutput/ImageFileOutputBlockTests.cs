using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.ImageFileOutput;

public sealed class ImageFileOutputBlockTests
{
    [Fact]
    public void Definition_DeclaresImageAndOptionalPayloadInputs()
    {
        var imagePort = Assert.Single(
            ImageFileOutputBlock.Definition.Ports,
            static port => port.Id == ImageFileOutputBlock.ImageInputPortId);
        var payloadPort = Assert.Single(
            ImageFileOutputBlock.Definition.Ports,
            static port => port.Id == ImageFileOutputBlock.PayloadInputPortId);

        Assert.Equal(NodeType.Output, ImageFileOutputBlock.Definition.NodeType);
        Assert.Equal(PortDataKind.FastStream, imagePort.DataKind);
        Assert.Equal(PortDataSchema.Image2D, imagePort.DataSchema);
        Assert.True(imagePort.IsRequired);
        Assert.Equal(PortDataKind.JsonMessage, payloadPort.DataKind);
        Assert.Equal(PortDataSchema.JsonEnvelope, payloadPort.DataSchema);
        Assert.False(payloadPort.IsRequired);
        Assert.False(string.IsNullOrWhiteSpace(ImageFileOutputBlock.Definition.Description));
        Assert.All(ImageFileOutputBlock.Definition.Ports, static port =>
            Assert.False(string.IsNullOrWhiteSpace(port.Description)));
    }

    [Fact]
    public async Task OnPacketAsync_SequenceModeSkipsExistingNamesAndPayloadCanSelectOverwrite()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var filePath = Path.Combine(directory, "measurement.png");
            File.WriteAllBytes(Path.Combine(directory, "measurement_000001.png"), [0]);
            var writtenPaths = new List<string>();
            var node = new ImageFileOutputNode(
                new ImageFileOutputSettings(filePath),
                (outputPath, _) => writtenPaths.Add(outputPath));
            await InitializeAsync(node);
            var image = CreateImage();

            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, image, CancellationToken.None);
            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, image, CancellationToken.None);
            await node.OnPacketAsync(
                ImageFileOutputBlock.PayloadInputPortId,
                CreateMessage($"{{\"filePath\":\"{EscapeJson(filePath)}\",\"writeMode\":\"Overwrite\"}}"),
                CancellationToken.None);
            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, image, CancellationToken.None);

            Assert.Equal(
                [
                    Path.Combine(directory, "measurement_000002.png"),
                    Path.Combine(directory, "measurement_000003.png"),
                    filePath,
                ],
                writtenPaths);
            Assert.Equal(filePath, node.LastWrittenPath);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OnPacketAsync_WritesPngWithOpenCv()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var filePath = Path.Combine(directory, "captured.png");
            var node = new ImageFileOutputNode(new ImageFileOutputSettings(filePath, ImageFileOutputWriteMode.Overwrite));
            await InitializeAsync(node);

            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, CreateImage(), CancellationToken.None);

            var png = await File.ReadAllBytesAsync(filePath);
            Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, png[..8]);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OnPacketAsync_RejectsMissingPathAndUnexpectedPacketTypes()
    {
        var node = new ImageFileOutputNode(ImageFileOutputSettings.Default, (_, _) => { });
        await InitializeAsync(node);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, CreateImage(), CancellationToken.None));

        var message = CreateMessage("{}");
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(ImageFileOutputBlock.ImageInputPortId, message, CancellationToken.None));
    }

    [Fact]
    public void Settings_ValidatesImageExtensionAndPayloadMode()
    {
        Assert.Throws<ArgumentException>(() =>
            new ImageFileOutputSettings("capture").Validate(requireFilePath: true));

        var settings = ImageFileOutputSettings.Default.ApplyPayload(ParseJson("{\"writeMode\":\"overwrite\"}"));

        Assert.Equal(ImageFileOutputWriteMode.Overwrite, settings.WriteMode);
    }

    [Fact]
    public void Factory_CreatesNodeWithPersistedSettings()
    {
        var factory = new ImageFileOutputNodeFactory((_, _) => { });

        var node = Assert.IsType<ImageFileOutputNode>(
            factory.CreateNode("image-output", "{\"filePath\":\"capture.jpg\",\"writeMode\":\"Overwrite\"}"));

        Assert.Equal("capture.jpg", node.Settings.FilePath);
        Assert.Equal(ImageFileOutputWriteMode.Overwrite, node.Settings.WriteMode);
    }

    private static async Task InitializeAsync(ImageFileOutputNode node)
    {
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
    }

    private static ImageFrame CreateImage()
    {
        return new ImageFrame("synthetic", 2, 2, ImagePixelFormat.Rgb24, new byte[]
        {
            255, 0, 0, 0, 255, 0,
            0, 0, 255, 255, 255, 255,
        }, 1);
    }

    private static JsonMessage CreateMessage(string payloadJson)
    {
        return new JsonMessage("image-file-output/config", ParseJson(payloadJson), DateTimeOffset.UnixEpoch);
    }

    private static JsonElement ParseJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static string EscapeJson(string value)
    {
        return JsonSerializer.Serialize(value)[1..^1];
    }

    private static string CreateTemporaryDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"DataProcesses-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        return directory;
    }
}

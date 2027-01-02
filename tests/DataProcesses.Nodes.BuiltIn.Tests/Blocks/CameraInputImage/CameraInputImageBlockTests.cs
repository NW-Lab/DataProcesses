using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.CameraInputImage;

public sealed class CameraInputImageBlockTests
{
    [Fact]
    public void Definition_DeclaresOptionalJsonControlAndStatusPortsAlongsideImage()
    {
        Assert.Equal("CameraIn", CameraInputImageBlock.Definition.DisplayName);
        Assert.Equal("CameraIn", CameraInputImageBlock.Definition.Title);
        Assert.Collection(
            CameraInputImageBlock.Definition.Ports,
            control =>
            {
                Assert.Equal(CameraInputImageBlock.TriggerInputPortId, control.Id);
                Assert.Equal(PortDirection.Input, control.Direction);
                Assert.Equal(PortDataKind.JsonMessage, control.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, control.DataSchema);
                Assert.False(control.IsRequired);
                Assert.Contains("getCameraInfo", control.Description);
                Assert.Contains("Trigger=true", control.Description);
            },
            status =>
            {
                Assert.Equal(CameraInputImageBlock.StatusOutputPortId, status.Id);
                Assert.Equal(PortDirection.Output, status.Direction);
                Assert.Equal(PortDataKind.JsonMessage, status.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, status.DataSchema);
            },
            image =>
            {
                Assert.Equal(CameraInputImageBlock.ImageOutputPortId, image.Id);
                Assert.Equal(PortDirection.Output, image.Direction);
                Assert.Equal(PortDataKind.FastStream, image.DataKind);
                Assert.Equal(PortDataSchema.Image2D, image.DataSchema);
            });
    }

    [Fact]
    public void FromJson_NullStringFields_UseDefaults()
    {
        var settings = CameraInputImageSettings.FromJson("""{"mode":null,"moviePath":null}""");

        Assert.Equal(CameraInputImageBlock.CameraMode, settings.Mode);
        Assert.Equal(string.Empty, settings.MoviePath);
    }

    [Fact]
    public async Task OnPacketAsync_TrueTrigger_EmitsCapturedRgbImage()
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-trigger");
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"Trigger\":true}"),
            CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        var frame = Assert.IsType<ImageFrame>(emitted.Packet);
        Assert.Equal(CameraInputImageBlock.ImageOutputPortId, emitted.OutputPortId);
        Assert.Equal(ImagePixelFormat.Rgb24, frame.PixelFormat);
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, frame.PixelsInterleaved.ToArray());
        Assert.Equal(DateTimeOffset.UnixEpoch, frame.Timestamp);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"Trigger\":false}")]
    [InlineData("{\"trigger\":true}")]
    public async Task OnPacketAsync_NonMatchingTrigger_DoesNotCapture(string payloadJson)
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-non-trigger");
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage(payloadJson),
            CancellationToken.None);

        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task OnPacketAsync_GetCameraInfo_EmitsStatusWithCorrelationId()
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-info");
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"command\":\"getCameraInfo\"}", "camera-info-1"),
            CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(CameraInputImageBlock.StatusOutputPortId, emitted.OutputPortId);
        var status = Assert.IsType<JsonMessage>(emitted.Packet);
        Assert.Equal("dataprocesses.input.camera-image.status", status.Topic);
        Assert.Equal("camera-info-1", status.CorrelationId);
        Assert.Equal("Camera", status.Payload.GetProperty("isMode").GetString());
        Assert.False(status.Payload.GetProperty("isPlay").GetBoolean());
        Assert.Equal(0, status.Payload.GetProperty("cameraNo").GetInt32());
        Assert.Equal("On", status.Payload.GetProperty("autoGain").GetString());
        Assert.Equal("On", status.Payload.GetProperty("WB").GetString());
        Assert.Equal(4500, status.Payload.GetProperty("whiteBalanceTemperature").GetDouble());
    }

    [Fact]
    public async Task OnPacketAsync_SetCameraNoAndCapture_UsesRuntimeControls()
    {
        var capturedDeviceIndex = -1;
        var capturedAutoGain = true;
        var capturedWhiteBalance = true;
        var capturedWhiteBalanceTemperature = 0.0;
        var context = new RecordingNodeContext();
        var node = new CameraInputImageNode(
            "camera-set-device",
            CameraInputImageSettings.Default,
            (deviceIndex, width, height, _, autoGain, isWhiteBalanceAuto, whiteBalanceTemperature, _) =>
            {
                capturedDeviceIndex = deviceIndex;
                capturedAutoGain = autoGain;
                capturedWhiteBalance = isWhiteBalanceAuto;
                capturedWhiteBalanceTemperature = whiteBalanceTemperature;
                return CreateImage(width, height);
            },
            () => DateTimeOffset.UnixEpoch);
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"command\":\"setCameraNo\",\"cameraNo\":3,\"autoGain\":\"Off\",\"WB\":\"Off\",\"whiteBalanceTemperature\":5200}"),
            CancellationToken.None);
        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"Trigger\":true}"),
            CancellationToken.None);

        Assert.Equal(3, capturedDeviceIndex);
        Assert.False(capturedAutoGain);
        Assert.False(capturedWhiteBalance);
        Assert.Equal(5200, capturedWhiteBalanceTemperature);
        var statusPacket = context.EmittedPackets[0];
        Assert.Equal(CameraInputImageBlock.StatusOutputPortId, statusPacket.OutputPortId);
        var status = Assert.IsType<JsonMessage>(statusPacket.Packet);
        Assert.Equal(3, status.Payload.GetProperty("cameraNo").GetInt32());
        Assert.Equal("Off", status.Payload.GetProperty("autoGain").GetString());
        Assert.Equal("Off", status.Payload.GetProperty("WB").GetString());
        Assert.Equal(5200, status.Payload.GetProperty("whiteBalanceTemperature").GetDouble());
        Assert.Equal(CameraInputImageBlock.ImageOutputPortId, context.EmittedPackets[1].OutputPortId);
    }

    [Fact]
    public async Task StartAsync_MovieModePlay_EmitsMovieFramesAndStopPauses()
    {
        var requestedFrameIndexes = new List<long>();
        var context = new RecordingNodeContext();
        var node = new CameraInputImageNode(
            "camera-movie-mode",
            CameraInputImageSettings.Default with
            {
                MoviePath = "synthetic.mp4",
                MovieOutputWidth = 2,
                MovieOutputHeight = 1,
                FramesPerSecond = 60,
            },
            getTimestamp: () => DateTimeOffset.UnixEpoch,
            readMovieFrame: (_, frameIndex, width, height, _) =>
            {
                requestedFrameIndexes.Add(frameIndex);
                return CreateImage(width, height, sequenceNumber: frameIndex);
            });
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"mode\":\"Movie\",\"play\":\"Play\"}"),
            CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"play\":\"Stop\"}"),
            CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        Assert.Equal(new long[] { 0 }, requestedFrameIndexes);
        Assert.Equal(2, context.EmittedPackets.Count(packet => packet.OutputPortId == CameraInputImageBlock.StatusOutputPortId));
        var statusPackets = context.EmittedPackets
            .Where(packet => packet.OutputPortId == CameraInputImageBlock.StatusOutputPortId)
            .Select(packet => Assert.IsType<JsonMessage>(packet.Packet))
            .ToArray();
        Assert.Equal(CameraInputImageBlock.MovieMode, statusPackets[0].Payload.GetProperty("isMode").GetString());
        Assert.True(statusPackets[0].Payload.GetProperty("isPlay").GetBoolean());
        Assert.False(statusPackets[1].Payload.GetProperty("isPlay").GetBoolean());
        var image = Assert.IsType<ImageFrame>(
            Assert.Single(context.EmittedPackets, packet => packet.OutputPortId == CameraInputImageBlock.ImageOutputPortId).Packet);
        Assert.Equal(0, image.SequenceNumber);
        Assert.Equal(2, image.Width);
        Assert.Equal(1, image.Height);
    }

    [Fact]
    public async Task StartAsync_ManualTriggerNonce_EmitsImageOnce()
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-manual", manualTriggerNonce: 1);
        await node.InitializeAsync(context, CancellationToken.None);

        await node.StartAsync(CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        Assert.Single(context.EmittedPackets);
    }

    [Fact]
    public async Task StartAsync_ExplicitStoppedStateOverridesLegacyContinuousCapture()
    {
        var context = new RecordingNodeContext();
        var node = new CameraInputImageNode(
            "camera-explicit-stop",
            CameraInputImageSettings.FromJson("{\"continuousCapture\":true,\"isPlay\":false}"),
            (_, _, _, _, _, _, _, _) => throw new InvalidOperationException("Capture should remain stopped."));
        await node.InitializeAsync(context, CancellationToken.None);

        await node.StartAsync(CancellationToken.None);

        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task OnPacketAsync_PassesRequestedCameraResolutionToCapture()
    {
        var capturedFps = 0.0;
        var context = new RecordingNodeContext();
        var node = new CameraInputImageNode(
            "camera-4k",
            CameraInputImageSettings.Default with
            {
                RequestedWidth = 3840,
                RequestedHeight = 2160,
                FramesPerSecond = 24,
            },
            (_, width, height, framesPerSecond, _, _, _, _) =>
            {
                capturedFps = framesPerSecond;
                return CreateImage(width, height);
            });
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"Trigger\":true}"),
            CancellationToken.None);

        var frame = Assert.IsType<ImageFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(3840, frame.Width);
        Assert.Equal(2160, frame.Height);
        Assert.Equal(24, capturedFps);
    }

    [Fact]
    public void Settings_RejectNegativeDeviceIndex()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CameraInputImageSettings.FromJson("{\"deviceIndex\":-1}"));
    }

    [Fact]
    public void Settings_RejectUnknownMode()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CameraInputImageSettings.FromJson("{\"mode\":\"UV\"}"));
    }

    [Fact]
    public void Settings_ReadsNewOptionsAndMigratesContinuousCaptureToPlay()
    {
        var settings = CameraInputImageSettings.FromJson(
            "{\"continuousCapture\":true,\"fps\":24,\"isWhiteBalanceAuto\":false,\"whiteBalanceTemperature\":5200,\"mode\":\"Movie\",\"moviePath\":\"synthetic.mp4\",\"movieWidth\":1280,\"movieHeight\":720,\"autoGain\":false}");

        Assert.True(settings.ContinuousCapture);
        Assert.True(settings.IsPlay);
        Assert.Equal(24, settings.FramesPerSecond);
        Assert.False(settings.IsWhiteBalanceAuto);
        Assert.Equal(5200, settings.WhiteBalanceTemperature);
        Assert.Equal(CameraInputImageBlock.MovieMode, settings.Mode);
        Assert.Equal("synthetic.mp4", settings.MoviePath);
        Assert.Equal(1280, settings.MovieOutputWidth);
        Assert.Equal(720, settings.MovieOutputHeight);
        Assert.False(settings.IsAutoGain);
    }

    [Fact]
    public void Settings_ExplicitStoppedStateOverridesLegacyContinuousCapture()
    {
        var settings = CameraInputImageSettings.FromJson("{\"continuousCapture\":true,\"isPlay\":false}");

        Assert.True(settings.ContinuousCapture);
        Assert.False(settings.IsPlay);
    }

    [Fact]
    public async Task OnPacketAsync_InvalidSetCameraNo_DoesNotPartiallyApplyModeChange()
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-invalid-command");
        await node.InitializeAsync(context, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(
                CameraInputImageBlock.TriggerInputPortId,
                CreateMessage("{\"mode\":\"Movie\",\"command\":\"setCameraNo\"}"),
                CancellationToken.None));

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"command\":\"getCameraInfo\"}"),
            CancellationToken.None);

        var status = Assert.IsType<JsonMessage>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(CameraInputImageBlock.CameraMode, status.Payload.GetProperty("isMode").GetString());
    }

    [Fact]
    public async Task OnPacketAsync_OutOfRangeWhiteBalanceTemperature_IsRejectedAtomically()
    {
        var context = new RecordingNodeContext();
        var node = CreateNode("camera-invalid-white-balance");
        await node.InitializeAsync(context, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            await node.OnPacketAsync(
                CameraInputImageBlock.TriggerInputPortId,
                CreateMessage("{\"mode\":\"Movie\",\"whiteBalanceTemperature\":11000}"),
                CancellationToken.None));

        await node.OnPacketAsync(
            CameraInputImageBlock.TriggerInputPortId,
            CreateMessage("{\"command\":\"getCameraInfo\"}"),
            CancellationToken.None);

        var status = Assert.IsType<JsonMessage>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(CameraInputImageBlock.CameraMode, status.Payload.GetProperty("isMode").GetString());
        Assert.Equal(4500, status.Payload.GetProperty("whiteBalanceTemperature").GetDouble());
    }

    private static CameraInputImageNode CreateNode(string nodeId, long manualTriggerNonce = 0)
    {
        return new CameraInputImageNode(
            nodeId,
            CameraInputImageSettings.Default with { ManualTriggerNonce = manualTriggerNonce },
            (_, _, _, _, _, _, _, _) => new ImageFrame(
                "test",
                2,
                1,
                ImagePixelFormat.Rgb24,
                new byte[] { 1, 2, 3, 4, 5, 6 },
                0),
            () => DateTimeOffset.UnixEpoch);
    }

    private static ImageFrame CreateImage(int width, int height, long sequenceNumber = 0)
    {
        return new ImageFrame("test", width, height, ImagePixelFormat.Rgb24, new byte[width * height * 3], sequenceNumber);
    }

    private static JsonMessage CreateMessage(string payloadJson, string? correlationId = null)
    {
        using var document = JsonDocument.Parse(payloadJson);
        return new JsonMessage("test", document.RootElement.Clone(), DateTimeOffset.UnixEpoch, correlationId);
    }
}

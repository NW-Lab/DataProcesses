using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.MovieFileOutput;

public sealed class MovieFileOutputBlockTests
{
    [Fact]
    public void Definition_DeclaresImageAndOptionalPayloadInputs()
    {
        var imagePort = Assert.Single(
            MovieFileOutputBlock.Definition.Ports,
            static port => port.Id == MovieFileOutputBlock.ImageInputPortId);
        var payloadPort = Assert.Single(
            MovieFileOutputBlock.Definition.Ports,
            static port => port.Id == MovieFileOutputBlock.PayloadInputPortId);

        Assert.Equal(NodeType.Output, MovieFileOutputBlock.Definition.NodeType);
        Assert.Equal(PortDataKind.FastStream, imagePort.DataKind);
        Assert.Equal(PortDataSchema.Image2D, imagePort.DataSchema);
        Assert.True(imagePort.IsRequired);
        Assert.Equal(PortDataKind.JsonMessage, payloadPort.DataKind);
        Assert.Equal(PortDataSchema.JsonEnvelope, payloadPort.DataSchema);
        Assert.False(payloadPort.IsRequired);
        Assert.False(string.IsNullOrWhiteSpace(MovieFileOutputBlock.Definition.Description));
        Assert.All(MovieFileOutputBlock.Definition.Ports, static port =>
            Assert.False(string.IsNullOrWhiteSpace(port.Description)));
    }

    [Fact]
    public async Task PayloadStartStop_OpensOnFirstImageAndDisposesWriter()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var filePath = Path.Combine(directory, "recording.avi");
            RecordingMovieFileWriter? writer = null;
            MovieFileOutputSettings? createdWithSettings = null;
            var createdSize = (Width: 0, Height: 0);
            var node = new MovieFileOutputNode(
                MovieFileOutputSettings.Default,
                (settings, width, height) =>
                {
                    createdWithSettings = settings;
                    createdSize = (width, height);
                    writer = new RecordingMovieFileWriter();
                    return writer;
                });
            await InitializeAsync(node);

            Assert.False(node.IsRecording);
            await node.OnPacketAsync(
                MovieFileOutputBlock.PayloadInputPortId,
                CreateMessage($"{{\"filePath\":\"{EscapeJson(filePath)}\",\"framesPerSecond\":24,\"fourCc\":\"XVID\",\"command\":\"Start\"}}"),
                CancellationToken.None);
            await node.OnPacketAsync(MovieFileOutputBlock.ImageInputPortId, CreateImage(), CancellationToken.None);

            Assert.True(node.IsRecording);
            Assert.Equal(new MovieFileOutputSettings(filePath, 24, "XVID"), createdWithSettings);
            Assert.Equal((2, 2), createdSize);
            Assert.Single(Assert.IsType<RecordingMovieFileWriter>(writer).Frames);

            await node.OnPacketAsync(
                MovieFileOutputBlock.PayloadInputPortId,
                CreateMessage("{\"command\":\"Stop\"}"),
                CancellationToken.None);

            Assert.False(node.IsRecording);
            Assert.True(Assert.IsType<RecordingMovieFileWriter>(writer).IsDisposed);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task StartOnFlowStart_RequiresPathAndFlowStopDisposesWriter()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var filePath = Path.Combine(directory, "automatic.avi");
            RecordingMovieFileWriter? writer = null;
            var node = new MovieFileOutputNode(
                new MovieFileOutputSettings(filePath, StartOnFlowStart: true),
                (_, _, _) =>
                {
                    writer = new RecordingMovieFileWriter();
                    return writer;
                });
            await InitializeAsync(node);

            Assert.True(node.IsRecording);
            await node.OnPacketAsync(MovieFileOutputBlock.ImageInputPortId, CreateImage(), CancellationToken.None);

            await node.StopAsync(new CancellationToken(canceled: true));

            Assert.False(node.IsRecording);
            Assert.True(Assert.IsType<RecordingMovieFileWriter>(writer).IsDisposed);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OnPacketAsync_RejectsChangingDimensionsDuringRecording()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var node = new MovieFileOutputNode(
                new MovieFileOutputSettings(Path.Combine(directory, "recording.avi")),
                (_, _, _) => new RecordingMovieFileWriter());
            await InitializeAsync(node);
            await node.OnPacketAsync(
                MovieFileOutputBlock.PayloadInputPortId,
                CreateMessage("{\"command\":\"Start\"}"),
                CancellationToken.None);
            await node.OnPacketAsync(MovieFileOutputBlock.ImageInputPortId, CreateImage(), CancellationToken.None);

            var differentSize = new ImageFrame("synthetic", 1, 2, ImagePixelFormat.Gray8, new byte[] { 1, 2 }, 2);
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await node.OnPacketAsync(MovieFileOutputBlock.ImageInputPortId, differentSize, CancellationToken.None));

            await node.StopAsync(CancellationToken.None);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task StartAsync_DoesNotStartByDefaultAndProtectsExistingFiles()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var filePath = Path.Combine(directory, "exists.avi");
            await File.WriteAllBytesAsync(filePath, [1]);
            var node = new MovieFileOutputNode(
                new MovieFileOutputSettings(filePath),
                (_, _, _) => new RecordingMovieFileWriter());
            await InitializeAsync(node);
            Assert.False(node.IsRecording);

            await Assert.ThrowsAsync<IOException>(async () =>
                await node.OnPacketAsync(
                    MovieFileOutputBlock.PayloadInputPortId,
                    CreateMessage("{\"command\":\"Start\"}"),
                    CancellationToken.None));
            Assert.False(node.IsRecording);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task Payload_RejectsUnknownCommandWithoutApplyingOtherSettings()
    {
        var node = new MovieFileOutputNode(
            MovieFileOutputSettings.Default,
            (_, _, _) => new RecordingMovieFileWriter());
        await InitializeAsync(node);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(
                MovieFileOutputBlock.PayloadInputPortId,
                CreateMessage("{\"filePath\":\"capture.avi\",\"command\":\"Pause\"}"),
                CancellationToken.None));

        Assert.Equal(string.Empty, node.Settings.FilePath);
    }

    [Fact]
    public void Settings_RejectInvalidFrameRateAndFourCc()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MovieFileOutputSettings(FramesPerSecond: double.NaN).Validate());
        Assert.Throws<ArgumentException>(() =>
            new MovieFileOutputSettings(FourCc: "BAD").Validate());
    }

    [Fact]
    public void Factory_CreatesNodeWithPersistedSettings()
    {
        var factory = new MovieFileOutputNodeFactory((_, _, _) => new RecordingMovieFileWriter());

        var node = Assert.IsType<MovieFileOutputNode>(
            factory.CreateNode(
                "movie-output",
                "{\"filePath\":\"capture.avi\",\"framesPerSecond\":25,\"fourCc\":\"MJPG\",\"startOnFlowStart\":true,\"overwriteExisting\":true}"));

        Assert.Equal("capture.avi", node.Settings.FilePath);
        Assert.Equal(25, node.Settings.FramesPerSecond);
        Assert.Equal("MJPG", node.Settings.FourCc);
        Assert.True(node.Settings.StartOnFlowStart);
        Assert.True(node.Settings.OverwriteExisting);
    }

    private static async Task InitializeAsync(MovieFileOutputNode node)
    {
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
    }

    private static ImageFrame CreateImage()
    {
        return new ImageFrame("synthetic", 2, 2, ImagePixelFormat.Rgb24, new byte[12], 1);
    }

    private static JsonMessage CreateMessage(string payloadJson)
    {
        using var document = JsonDocument.Parse(payloadJson);
        return new JsonMessage("movie-file-output/control", document.RootElement.Clone(), DateTimeOffset.UnixEpoch);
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

    private sealed class RecordingMovieFileWriter : IMovieFileWriter
    {
        public List<ImageFrame> Frames { get; } = [];

        public bool IsDisposed { get; private set; }

        public void Write(ImageFrame image)
        {
            Frames.Add(image);
        }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }
}

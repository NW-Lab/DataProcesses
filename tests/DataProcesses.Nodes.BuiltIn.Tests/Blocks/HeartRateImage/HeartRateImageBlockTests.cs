using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.HeartRateImage;

public sealed class HeartRateImageBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_UsesImageInputAndHeartRateStreamOutput()
    {
        var ports = HeartRateImageBlock.Definition.Ports;

        Assert.Collection(
            ports,
            input =>
            {
                Assert.Equal(HeartRateImageBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.Image2D, input.DataSchema);
            },
            output =>
            {
                Assert.Equal(HeartRateImageBlock.OutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.FastStream, output.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, output.DataSchema);
            },
            json =>
            {
                Assert.Equal(HeartRateImageBlock.JsonOutputPortId, json.Id);
                Assert.Equal(PortDataKind.JsonMessage, json.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, json.DataSchema);
            });
    }

    [Theory]
    [InlineData(HeartRateOutputMode.RateStream)]
    [InlineData(HeartRateOutputMode.RateJson)]
    public async Task PeriodicMode_EmitsOneFiveSecondHeartRate(HeartRateOutputMode mode)
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new HeartRateImageNode(new HeartRateImageSettings(RegionScale: 1, MinimumSampleCount: 16,
            WindowSeconds: 4, MinimumHeartRateBpm: 50, MaximumHeartRateBpm: 120, OutputMode: mode));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index <= 50; index++)
        {
            var green = (byte)Math.Round(100 + (20 * Math.Sin(2 * Math.PI * 1.25 * index / 10)));
            await node.OnPacketAsync(HeartRateImageBlock.InputPortId, CreateRgbImage(green, index, 10), CancellationToken.None);
        }

        var packet = Assert.Single(context.EmittedPackets).Packet;
        if (mode == HeartRateOutputMode.RateJson)
        {
            var message = Assert.IsType<JsonMessage>(packet);
            Assert.InRange(message.Payload.GetProperty("heartRateBpm").GetDouble(), 65, 85);
            Assert.Equal(DateTimeOffset.UnixEpoch.AddSeconds(5), message.Timestamp);
        }
        else
        {
            var frame = Assert.IsType<FastStreamFrame>(packet);
            Assert.InRange(frame.Samples[0].Span[0], 65, 85);
            Assert.Equal(5_000_000_000, frame.SamplePeriodNanoseconds);
        }
    }

    [Fact]
    public async Task WaveformMode_EmitsPosSignalPerImage()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateImageNode(new HeartRateImageSettings(MinimumSampleCount: 8, OutputMode: HeartRateOutputMode.Waveform));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index < 12; index++)
        {
            await node.OnPacketAsync(HeartRateImageBlock.InputPortId,
                CreateRgbImage((byte)(90 + index * 2), index, 10), CancellationToken.None);
        }

        Assert.Equal(12, context.EmittedPackets.Count);
        Assert.True(double.IsNaN(Assert.IsType<FastStreamFrame>(context.EmittedPackets[0].Packet).Samples[0].Span[0]));
        var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal("heart-waveform-pos", Assert.Single(last.ChannelNames));
        Assert.True(double.IsFinite(last.Samples[0].Span[0]));
        Assert.NotEqual(0, last.Samples[0].Span[0]);
    }

    [Theory]
    [InlineData(HeartRateOutputMode.RateJson, PortDataSchema.TimeSeries1D)]
    [InlineData(HeartRateOutputMode.Waveform, PortDataSchema.JsonEnvelope)]
    public async Task Initialize_RejectsInactiveConnection(HeartRateOutputMode mode, PortDataSchema schema)
    {
        var node = new HeartRateImageNode(new HeartRateImageSettings(OutputMode: mode));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = schema }, CancellationToken.None));
    }

    [Fact]
    public async Task PeriodicJson_ReportsUnavailableAndResetsOnGap()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new HeartRateImageNode(new HeartRateImageSettings(OutputMode: HeartRateOutputMode.RateJson));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index <= 5; index++)
        {
            await node.OnPacketAsync(HeartRateImageBlock.InputPortId, CreateRgbImage(100, index, 1), CancellationToken.None);
        }

        var message = Assert.IsType<JsonMessage>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, message.Payload.GetProperty("heartRateBpm").ValueKind);
        await node.OnPacketAsync(HeartRateImageBlock.InputPortId, CreateRgbImage(100, 30, 1), CancellationToken.None);
        Assert.Single(context.EmittedPackets);
        Assert.Throws<ArgumentException>(() => HeartRateImageSettings.FromJson("{\"outputMode\":\"unknown\"}"));
    }

    [Fact]
    public async Task WaveformMode_MeasuresSyntheticImages()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new HeartRateImageNode(new HeartRateImageSettings(MinimumSampleCount: 16,
            WindowSeconds: 4, OutputMode: HeartRateOutputMode.Waveform));
        await node.InitializeAsync(context, CancellationToken.None);
        var frames = Enumerable.Range(0, 120).Select(index =>
            CreateRgbImage((byte)(100 + (int)(20 * Math.Sin(2 * Math.PI * index / 24))), index, 30)).ToArray();
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        foreach (var frame in frames)
        {
            await node.OnPacketAsync(HeartRateImageBlock.InputPortId, frame, CancellationToken.None);
        }

        watch.Stop();
        output.WriteLine($"120 synthetic 4x4 images: {watch.Elapsed.TotalMilliseconds:F2} ms, {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated.");
        Assert.Equal(120, context.EmittedPackets.Count);
    }

    [Fact]
    public void Settings_FromJson_ReadsAnalysisWindow()
    {
        var settings = HeartRateImageSettings.FromJson("{\"regionScale\":1.0,\"minimumSampleCount\":32,\"windowSeconds\":4.0}");

        Assert.Equal(1.0, settings.RegionScale);
        Assert.Equal(32, settings.MinimumSampleCount);
        Assert.Equal(4.0, settings.WindowSeconds);
    }

    [Fact]
    public async Task OnPacketAsync_EstimatesHeartRateFromGreenRoiVariation()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateImageNode(new HeartRateImageSettings(
            RegionScale: 1.0,
            MinimumSampleCount: 32,
            WindowSeconds: 4.0,
            MinimumHeartRateBpm: 50.0,
            MaximumHeartRateBpm: 120.0,
            DefaultFrameRateHertz: 30.0));
        await node.InitializeAsync(context, CancellationToken.None);

        const int frameRate = 30;
        const int frameCount = 120;
        const double targetHeartRateBpm = 75.0;
        var frequencyHertz = targetHeartRateBpm / 60.0;

        for (var frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            var seconds = frameIndex / (double)frameRate;
            var green = (byte)Math.Round(100.0 + (20.0 * Math.Sin(2.0 * Math.PI * frequencyHertz * seconds)));
            var image = CreateRgbImage(green, frameIndex, frameRate);

            await node.OnPacketAsync(HeartRateImageBlock.InputPortId, image, CancellationToken.None);
        }

        Assert.Equal(frameCount, context.EmittedPackets.Count);
        var output = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal(HeartRateImageBlock.OutputPortId, context.EmittedPackets[^1].OutputPortId);
        Assert.Equal(new[] { "heart-rate-bpm" }, output.ChannelNames);
        Assert.Equal(frameCount - 1, output.SequenceNumber);
        Assert.InRange(output.Samples[0].Span[0], 74.0, 76.0);
    }

    [Fact]
    public async Task OnPacketAsync_EmitsNaNUntilEnoughImageSamplesExist()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateImageNode(new HeartRateImageSettings(MinimumSampleCount: 16));
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(HeartRateImageBlock.InputPortId, CreateRgbImage(green: 100, sequenceNumber: 0, frameRate: 30), CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.True(double.IsNaN(output.Samples[0].Span[0]));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonImagePackets()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateImageNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var vector = new NumericVectorFrame(
            Name: "values",
            Values: new double[] { 1.0 }.AsMemory(),
            SequenceNumber: 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(HeartRateImageBlock.InputPortId, vector, CancellationToken.None));
    }

    private static ImageFrame CreateRgbImage(byte green, long sequenceNumber, int frameRate)
    {
        var pixels = new byte[4 * 4 * 3];
        for (var offset = 0; offset < pixels.Length; offset += 3)
        {
            pixels[offset] = 80;
            pixels[offset + 1] = green;
            pixels[offset + 2] = 60;
        }

        return new ImageFrame(
            name: "camera",
            width: 4,
            height: 4,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: pixels.AsMemory(),
            sequenceNumber: sequenceNumber,
            timestamp: DateTimeOffset.UnixEpoch.AddTicks(sequenceNumber * TimeSpan.TicksPerSecond / frameRate));
    }
}
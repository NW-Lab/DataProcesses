using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.Image2Breath;

public sealed class Image2BreathBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_UsesImageInputAndBreathRateStreamOutput()
    {
        var ports = Image2BreathBlock.Definition.Ports;

        Assert.Collection(
            ports,
            input =>
            {
                Assert.Equal(Image2BreathBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.Image2D, input.DataSchema);
            },
            output =>
            {
                Assert.Equal(Image2BreathBlock.OutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.FastStream, output.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, output.DataSchema);
            },
            output =>
            {
                Assert.Equal(Image2BreathBlock.JsonOutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.JsonMessage, output.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, output.DataSchema);
            });
    }

    [Fact]
    public void Settings_FromJson_ReadsRespirationBand()
    {
        var settings = Image2BreathSettings.FromJson(
            "{\"regionScale\":1.0,\"minimumSampleCount\":32,\"windowSeconds\":8.0,\"minimumBreathRateBpm\":8.0,\"maximumBreathRateBpm\":24.0}");

        Assert.Equal(1.0, settings.RegionScale);
        Assert.Equal(32, settings.MinimumSampleCount);
        Assert.Equal(8.0, settings.WindowSeconds);
        Assert.Equal(8.0, settings.MinimumBreathRateBpm);
        Assert.Equal(24.0, settings.MaximumBreathRateBpm);
    }

    [Fact]
    public async Task OnPacketAsync_EstimatesBreathRateFromCgRoiVariation()
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode(new Image2BreathSettings(
            RegionScale: 1.0,
            MinimumSampleCount: 90,
            WindowSeconds: 10.0,
            MinimumBreathRateBpm: 6.0,
            MaximumBreathRateBpm: 30.0,
            DefaultFrameRateHertz: 30.0));
        await node.InitializeAsync(context, CancellationToken.None);

        const int frameRate = 30;
        const int frameCount = 301;
        const double targetBreathRateBpm = 12.0;
        var frequencyHertz = targetBreathRateBpm / 60.0;

        for (var frameIndex = 0; frameIndex < frameCount; frameIndex++)
        {
            var seconds = frameIndex / (double)frameRate;
            var green = (byte)Math.Round(100.0 + (20.0 * Math.Sin(2.0 * Math.PI * frequencyHertz * seconds)));
            var image = CreateRgbImage(green, frameIndex, frameRate);

            await node.OnPacketAsync(Image2BreathBlock.InputPortId, image, CancellationToken.None);
        }

        Assert.Equal(2, context.EmittedPackets.Count);
        var output = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal(Image2BreathBlock.OutputPortId, context.EmittedPackets[^1].OutputPortId);
        Assert.Equal(new[] { "breath-rate-brpm" }, output.ChannelNames);
        Assert.Equal(frameCount - 1, output.SequenceNumber);
        Assert.InRange(output.Samples[0].Span[0], 11.0, 13.0);
    }

    [Fact]
    public async Task OnPacketAsync_EmitsNaNUntilEnoughImageSamplesExist()
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode(new Image2BreathSettings(MinimumSampleCount: 1_000));
        await node.InitializeAsync(context, CancellationToken.None);

        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(green: 100, sequenceNumber: 0, frameRate: 30), CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(green: 100, sequenceNumber: 150, frameRate: 30), CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.True(double.IsNaN(output.Samples[0].Span[0]));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonImagePackets()
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var vector = new NumericVectorFrame(
            Name: "values",
            Values: new double[] { 1.0 }.AsMemory(),
            SequenceNumber: 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, vector, CancellationToken.None));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsEmptyImageAndHonorsCancellation()
    {
        var node = new Image2BreathNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var empty = new ImageFrame("empty", 0, 0, ImagePixelFormat.Rgb24, ReadOnlyMemory<byte>.Empty, 0);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, empty, CancellationToken.None));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, 0, 30), cancellation.Token));
    }

    [Theory]
    [InlineData(Image2BreathOutputMode.RateJson, PortDataSchema.TimeSeries1D)]
    [InlineData(Image2BreathOutputMode.RateStream, PortDataSchema.JsonEnvelope)]
    [InlineData(Image2BreathOutputMode.Waveform, PortDataSchema.JsonEnvelope)]
    public async Task InitializeAsync_RejectsConnectionToInactiveOutput(Image2BreathOutputMode mode, PortDataSchema schema)
    {
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: mode));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = schema }, CancellationToken.None));
    }

    [Fact]
    public async Task JsonRate_ReportsNullAfterFiveSecondsAndUsesOnlyJsonPort()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: Image2BreathOutputMode.RateJson));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, 0, 30), CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, 149, 30), CancellationToken.None);
        Assert.Empty(context.EmittedPackets);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, 150, 30), CancellationToken.None);
        var output = Assert.Single(context.EmittedPackets);
        Assert.Equal(Image2BreathBlock.JsonOutputPortId, output.OutputPortId);
        var json = Assert.IsType<JsonMessage>(output.Packet);
        Assert.Equal("dataprocesses.image2breath.rate", json.Topic);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, json.Payload.GetProperty("breathRateBpm").ValueKind);
        Assert.Equal(DateTimeOffset.UnixEpoch.AddSeconds(5), json.Timestamp);
    }

    [Fact]
    public async Task JsonRate_ReportsEstimatedRateForSyntheticSignal()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: Image2BreathOutputMode.RateJson));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index <= 150; index++)
        {
            var green = (byte)Math.Round(100 + (20 * Math.Sin(2 * Math.PI * 0.2 * index / 30)));
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(green, index, 30), CancellationToken.None);
        }

        var message = Assert.IsType<JsonMessage>(Assert.Single(context.EmittedPackets).Packet);
        Assert.InRange(message.Payload.GetProperty("breathRateBpm").GetDouble(), 11, 13);
    }

    [Fact]
    public async Task Waveform_AttenuatesOutOfBandVariation()
    {
        var inBand = await WaveformPowerAsync(0.2);
        var outOfBand = await WaveformPowerAsync(5.0);
        Assert.True(inBand > outOfBand * 5, $"In-band power {inBand} should exceed out-of-band power {outOfBand}.");
    }

    [Fact]
    public async Task SessionState_PreservesHistoryAcrossNodeInstances()
    {
        var context = new SessionContext();
        for (var index = 0; index <= 150; index++)
        {
            var node = new Image2BreathNode();
            await node.InitializeAsync(context, CancellationToken.None);
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, index, 30), CancellationToken.None);
            await node.StopAsync(CancellationToken.None);
        }

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.Packets));
        Assert.Equal(5_000_000_000, output.StartTimeUnixNanoseconds);
        Assert.True(double.IsNaN(output.Samples[0].Span[0]));
    }

    [Fact]
    public async Task Waveform_MeasuresSyntheticImageProcessing()
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: Image2BreathOutputMode.Waveform));
        await node.InitializeAsync(context, CancellationToken.None);
        var images = Enumerable.Range(0, 601).Select(index => CreateRgbImage(100, index, 30)).ToArray();
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, images[0], CancellationToken.None);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (var index = 1; index < images.Length; index++)
        {
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, images[index], CancellationToken.None);
        }

        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"600 synthetic 4x4 RGB frames: {watch.Elapsed.TotalMilliseconds:F2} ms, {allocated} bytes allocated.");
        Assert.Equal(601, context.EmittedPackets.Count);
    }

    [Fact]
    public async Task Waveform_EmitsFilteredCgForEachImageAndResetsOnTimestampReversal()
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: Image2BreathOutputMode.Waveform));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(100, 0, 30), CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(120, 1, 30), CancellationToken.None);
        await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(110, 0, 30), CancellationToken.None);
        Assert.Equal(3, context.EmittedPackets.Count);
        var first = Assert.IsType<FastStreamFrame>(context.EmittedPackets[0].Packet);
        var second = Assert.IsType<FastStreamFrame>(context.EmittedPackets[1].Packet);
        var reset = Assert.IsType<FastStreamFrame>(context.EmittedPackets[2].Packet);
        Assert.Equal("breath-waveform-cg", Assert.Single(first.ChannelNames));
        Assert.Equal(0, first.Samples[0].Span[0]);
        Assert.InRange(second.Samples[0].Span[0], 0.01, 19.99);
        Assert.Equal(0, reset.Samples[0].Span[0]);
    }

    [Theory]
    [InlineData("rate-json", Image2BreathOutputMode.RateJson)]
    [InlineData("rate-stream", Image2BreathOutputMode.RateStream)]
    [InlineData("waveform", Image2BreathOutputMode.Waveform)]
    public void Settings_ReadsOutputMode(string text, Image2BreathOutputMode expected)
    {
        Assert.Equal(expected, Image2BreathSettings.FromJson($"{{\"outputMode\":\"{text}\"}}").OutputMode);
        Assert.Throws<ArgumentException>(() => Image2BreathSettings.FromJson("{\"outputMode\":\"invalid\"}"));
    }

    private static async Task<double> WaveformPowerAsync(double frequency)
    {
        var context = new RecordingNodeContext();
        var node = new Image2BreathNode(new Image2BreathSettings(OutputMode: Image2BreathOutputMode.Waveform));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index < 900; index++)
        {
            var green = (byte)Math.Round(100 + (20 * Math.Sin(2 * Math.PI * frequency * index / 30)));
            await node.OnPacketAsync(Image2BreathBlock.InputPortId, CreateRgbImage(green, index, 30), CancellationToken.None);
        }

        return context.EmittedPackets.Skip(450)
            .Select(item => Assert.IsType<FastStreamFrame>(item.Packet).Samples[0].Span[0])
            .Select(value => value * value).Average();
    }

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];
        public string NodeId => "breath";
        public List<IDataPacket> Packets { get; } = [];

        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class
        {
            if (!states.TryGetValue(typeof(T), out var value))
            {
                value = createState();
                states.Add(typeof(T), value);
            }

            return (T)value;
        }

        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Packets.Add(packet);
            return ValueTask.CompletedTask;
        }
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
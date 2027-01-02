using DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.FpsMeasurement;

public sealed class FpsMeasurementBlockTests
{
    [Fact]
    public void Definition_UsesImageInputAndFpsStreamOutput()
    {
        var definition = FpsMeasurementBlock.Definition;
        Assert.Equal("dataprocesses.analysis.fps-measurement", definition.TypeId);
        Assert.Equal("FpsMeasurement", definition.Title);
        Assert.Equal(NodeType.BasicProcess, definition.NodeType);
        Assert.Equal("Image Analysis", definition.Category);

        Assert.Collection(
            definition.Ports,
            input =>
            {
                Assert.Equal(FpsMeasurementBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.Image2D, input.DataSchema);
                Assert.False(string.IsNullOrWhiteSpace(input.Description));
            },
            output =>
            {
                Assert.Equal(FpsMeasurementBlock.OutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.FastStream, output.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, output.DataSchema);
                Assert.False(string.IsNullOrWhiteSpace(output.Description));
            });
    }

    [Fact]
    public async Task OnPacketAsync_EmitsAverageRateOverLastSecondAfterFirstFrame()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);

        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(0), CancellationToken.None);
        Assert.Empty(context.EmittedPackets);

        for (var sequence = 1; sequence <= 40; sequence++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(40));
            await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(sequence), CancellationToken.None);
        }

        Assert.Equal(40, context.EmittedPackets.Count);
        var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal(FpsMeasurementBlock.OutputPortId, context.EmittedPackets[^1].OutputPortId);
        Assert.Equal(["fps"], last.ChannelNames);
        Assert.Equal(40, last.SequenceNumber);
        Assert.Equal(25.0, last.Samples[0].Span[0], 6);
    }

    [Fact]
    public async Task OnPacketAsync_UsesPreviousIntervalWhenNoImageArrivedWithinLastSecond()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);

        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(0), CancellationToken.None);
        clock.Advance(TimeSpan.FromSeconds(4));
        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(1), CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(0.25, output.Samples[0].Span[0], 6);
        Assert.Equal(4_000_000_000L, output.SamplePeriodNanoseconds);
    }

    [Fact]
    public async Task OnPacketAsync_IgnoresOlderFastFramesAfterALongGap()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);

        for (var sequence = 0; sequence < 10; sequence++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(100));
            await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(sequence), CancellationToken.None);
        }

        clock.Advance(TimeSpan.FromSeconds(3));
        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(10), CancellationToken.None);

        var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal(1.0 / 3.0, last.Samples[0].Span[0], 6);
    }

    [Fact]
    public async Task OnPacketAsync_FollowsRateChangesWithinOneSecond()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);

        for (var sequence = 0; sequence < 30; sequence++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(20));
            await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(sequence), CancellationToken.None);
        }

        for (var sequence = 30; sequence < 40; sequence++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(200));
            await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(sequence), CancellationToken.None);
        }

        var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[^1].Packet);
        Assert.Equal(5.0, last.Samples[0].Span[0], 6);
    }

    [Fact]
    public async Task StartAsync_RestartsMeasurement()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);
        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(0), CancellationToken.None);
        await node.StopAsync(CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        clock.Advance(TimeSpan.FromMilliseconds(10));
        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(1), CancellationToken.None);

        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task OnPacketAsync_KeepsMeasuringAcrossRunsOfOneFlowSession()
    {
        var clock = new ManualTimeProvider();
        var context = new SessionContext();
        var factory = new FpsMeasurementNodeFactory(clock);

        // Continuous capture re-runs the flow, so every frame reaches a new node instance.
        for (var sequence = 0; sequence < 3; sequence++)
        {
            var node = factory.CreateNode("fps");
            await node.InitializeAsync(context, CancellationToken.None);
            await node.StartAsync(CancellationToken.None);
            await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(sequence), CancellationToken.None);
            await node.StopAsync(CancellationToken.None);
            clock.Advance(TimeSpan.FromMilliseconds(100));
        }

        Assert.Equal(2, context.Packets.Count);
        var last = Assert.IsType<FastStreamFrame>(context.Packets[^1]);
        Assert.Equal(10.0, last.Samples[0].Span[0], 6);
        Assert.Equal(100_000_000L, last.SamplePeriodNanoseconds);
        Assert.Equal(10.0, last.GetSampleRateHertz(), 6);
        Assert.Equal(last.StartTimeUnixNanoseconds, last.GetSampleTimestampUnixNanoseconds(0));
    }

    [Fact]
    public async Task OnPacketAsync_UsesImageTimestampForOutput()
    {
        var clock = new ManualTimeProvider();
        var (node, context) = await CreateStartedNodeAsync(clock);
        var timestamp = DateTimeOffset.UnixEpoch.AddSeconds(2);

        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(0), CancellationToken.None);
        clock.Advance(TimeSpan.FromMilliseconds(100));
        await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(1, timestamp), CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(2_000_000_000L, output.StartTimeUnixNanoseconds);
    }

    [Fact]
    public async Task OnPacketAsync_RejectsUnknownPortNonImagePacketAndCancellation()
    {
        var (node, _) = await CreateStartedNodeAsync(new ManualTimeProvider());
        var stream = new FastStreamFrame(0, 0, ["x"], [new[] { 1d }.AsMemory()], 0);

        await Assert.ThrowsAsync<ArgumentException>(
            async () => await node.OnPacketAsync("other", CreateImage(0), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(
            async () => await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, stream, CancellationToken.None));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await node.OnPacketAsync(FpsMeasurementBlock.InputPortId, CreateImage(0), new CancellationToken(true)));
    }

    private static async Task<(FpsMeasurementNode Node, RecordingNodeContext Context)> CreateStartedNodeAsync(TimeProvider clock)
    {
        var context = new RecordingNodeContext();
        var node = Assert.IsType<FpsMeasurementNode>(new FpsMeasurementNodeFactory(clock).CreateNode("fps"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
        return (node, context);
    }

    private static ImageFrame CreateImage(long sequenceNumber, DateTimeOffset? timestamp = null) =>
        new("camera", 2, 1, ImagePixelFormat.Gray8, new byte[2], sequenceNumber, timestamp);

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];

        public string NodeId => "fps";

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

    private sealed class ManualTimeProvider : TimeProvider
    {
        private long timestamp = 1_000;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => timestamp;

        public void Advance(TimeSpan elapsed) => timestamp += elapsed.Ticks;
    }
}

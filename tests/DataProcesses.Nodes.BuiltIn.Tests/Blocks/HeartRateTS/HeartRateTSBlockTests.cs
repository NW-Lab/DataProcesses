using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.HeartRateTS;

public sealed class HeartRateTSBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_UsesFastStreamInputAndOutput()
    {
        var ports = HeartRateTSBlock.Definition.Ports;

        Assert.Collection(
            ports,
            input =>
            {
                Assert.Equal(HeartRateTSBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, input.DataSchema);
            },
            output =>
            {
                Assert.Equal(HeartRateTSBlock.OutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.FastStream, output.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, output.DataSchema);
            },
            json =>
            {
                Assert.Equal(HeartRateTSBlock.JsonOutputPortId, json.Id);
                Assert.Equal(PortDataKind.JsonMessage, json.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, json.DataSchema);
            });
    }

    [Theory]
    [InlineData(HeartRateOutputMode.RateStream)]
    [InlineData(HeartRateOutputMode.RateJson)]
    public async Task PeriodicMode_RetainsStateAcrossSingleSampleFrames(HeartRateOutputMode mode)
    {
        var context = new SessionContext();
        for (var index = 0; index <= 50; index++)
        {
            var node = new HeartRateTSNode(new HeartRateTSSettings(mode));
            await node.InitializeAsync(context, CancellationToken.None);
            var frame = new FastStreamFrame(index * 100_000_000L, 100_000_000, ["signal"],
                [new double[] { index % 10 == 1 ? 1 : 0 }], index);
            await node.OnPacketAsync(HeartRateTSBlock.InputPortId, frame, CancellationToken.None);
            await node.StopAsync(CancellationToken.None);
        }

        var packet = Assert.Single(context.Packets);
        if (mode == HeartRateOutputMode.RateJson)
        {
            var message = Assert.IsType<JsonMessage>(packet);
            Assert.Equal(60, message.Payload.GetProperty("heartRateBpm").GetDouble(), 8);
            Assert.Equal(DateTimeOffset.UnixEpoch.AddSeconds(5), message.Timestamp);
        }
        else
        {
            var frame = Assert.IsType<FastStreamFrame>(packet);
            Assert.Equal(60, frame.Samples[0].Span[0], 8);
            Assert.Equal(5_000_000_000, frame.StartTimeUnixNanoseconds);
            Assert.Equal(5_000_000_000, frame.SamplePeriodNanoseconds);
        }
    }

    [Fact]
    public async Task PeriodicMode_ReportsUnavailableAndResetsAfterTimeGap()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new HeartRateTSNode(new HeartRateTSSettings(HeartRateOutputMode.RateJson));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index <= 5; index++)
        {
            await node.OnPacketAsync(HeartRateTSBlock.InputPortId,
                new FastStreamFrame(index * 1_000_000_000L, 1_000_000_000, ["x"], [new double[] { 0 }], index), CancellationToken.None);
        }

        Assert.Equal(System.Text.Json.JsonValueKind.Null,
            Assert.IsType<JsonMessage>(Assert.Single(context.EmittedPackets).Packet).Payload.GetProperty("heartRateBpm").ValueKind);
        await node.OnPacketAsync(HeartRateTSBlock.InputPortId,
            new FastStreamFrame(10_000_000_000, 1_000_000_000, ["x"], [new double[] { 0 }], 10), CancellationToken.None);
        Assert.Single(context.EmittedPackets);
    }

    [Theory]
    [InlineData(HeartRateOutputMode.RateJson, PortDataSchema.TimeSeries1D)]
    [InlineData(HeartRateOutputMode.RateStream, PortDataSchema.JsonEnvelope)]
    public async Task Initialize_RejectsInactiveConnection(HeartRateOutputMode mode, PortDataSchema schema)
    {
        var node = new HeartRateTSNode(new HeartRateTSSettings(mode));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = schema }, CancellationToken.None));
    }

    [Fact]
    public async Task SettingsAndCancellation_RejectInvalidInputs()
    {
        Assert.Throws<ArgumentException>(() => HeartRateTSSettings.FromJson("{\"outputMode\":\"waveform\"}"));
        Assert.Throws<ArgumentException>(() => HeartRateTSSettings.FromJson("{\"outputMode\":\"unknown\"}"));
        var node = new HeartRateTSNode(new HeartRateTSSettings(HeartRateOutputMode.RateStream));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(HeartRateTSBlock.InputPortId,
                new FastStreamFrame(0, 1, ["x"], [new double[] { 1 }], 0), cts.Token));
        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task PeriodicMode_MeasuresSyntheticWaveform()
    {
        var node = new HeartRateTSNode(new HeartRateTSSettings(HeartRateOutputMode.RateStream));
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 30_000).Select(i => Math.Sin(2 * Math.PI * i / 1000)).ToArray();
        var frame = new FastStreamFrame(0, 1_000_000, ["signal"], [values.AsMemory()], 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        await node.OnPacketAsync(HeartRateTSBlock.InputPortId, frame, CancellationToken.None);
        watch.Stop();
        output.WriteLine($"30000 synthetic samples: {watch.Elapsed.TotalMilliseconds:F2} ms, {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated.");
        Assert.Equal(5, context.EmittedPackets.Count);
    }

    [Fact]
    public async Task OnPacketAsync_EmitsBpmAfterTwoDetectedPeaks()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateTSNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 100_000_000,
            ChannelNames: ["ecg"],
            Samples: [new double[] { 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0 }.AsMemory()],
            SequenceNumber: 3);

        await node.OnPacketAsync(HeartRateTSBlock.InputPortId, input, CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(HeartRateTSBlock.OutputPortId, emitted.OutputPortId);
        var output = Assert.IsType<FastStreamFrame>(emitted.Packet);
        Assert.Equal(0, output.StartTimeUnixNanoseconds);
        Assert.Equal(100_000_000, output.SamplePeriodNanoseconds);
        Assert.Equal(3, output.SequenceNumber);
        Assert.Equal(new[] { "heart-rate-bpm" }, output.ChannelNames);

        var heartRates = output.Samples[0].ToArray();
        Assert.All(heartRates[..12], AssertIsNaN);
        Assert.Equal(new[] { 60.0, 60.0 }, heartRates[12..], new DoubleComparer(6));
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonPositiveSamplePeriod()
    {
        var context = new RecordingNodeContext();
        var node = new HeartRateTSNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 0,
            ChannelNames: ["ecg"],
            Samples: [new double[] { 0.0, 1.0, 0.0 }.AsMemory()],
            SequenceNumber: 0);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await node.OnPacketAsync(HeartRateTSBlock.InputPortId, input, CancellationToken.None));

        Assert.Contains("positive sample period", exception.Message, StringComparison.Ordinal);
    }

    private static void AssertIsNaN(double value)
    {
        Assert.True(double.IsNaN(value));
    }

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];
        public string NodeId => "heart";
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

    private sealed class DoubleComparer(int precision) : IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Round(x, precision) == Math.Round(y, precision);

        public int GetHashCode(double value) => Math.Round(value, precision).GetHashCode();
    }
}
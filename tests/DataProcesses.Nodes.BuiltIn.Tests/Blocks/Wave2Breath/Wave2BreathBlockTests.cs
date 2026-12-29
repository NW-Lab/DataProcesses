using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.Wave2Breath;

public sealed class Wave2BreathBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_UsesFastStreamInputAndRateOutputWithJsonEvents()
    {
        var ports = Wave2BreathBlock.Definition.Ports;

        Assert.Collection(
            ports,
            input =>
            {
                Assert.Equal(Wave2BreathBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, input.DataSchema);
            },
            rateOutput =>
            {
                Assert.Equal(Wave2BreathBlock.RateOutputPortId, rateOutput.Id);
                Assert.Equal(PortDirection.Output, rateOutput.Direction);
                Assert.Equal(PortDataKind.FastStream, rateOutput.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, rateOutput.DataSchema);
            },
            jsonRateOutput =>
            {
                Assert.Equal(Wave2BreathBlock.JsonRateOutputPortId, jsonRateOutput.Id);
                Assert.Equal(PortDirection.Output, jsonRateOutput.Direction);
                Assert.Equal(PortDataKind.JsonMessage, jsonRateOutput.DataKind);
                Assert.Equal(PortDataSchema.JsonEnvelope, jsonRateOutput.DataSchema);
            },
            eventOutput =>
            {
                Assert.Equal(Wave2BreathBlock.EventOutputPortId, eventOutput.Id);
                Assert.Equal(PortDirection.Output, eventOutput.Direction);
                Assert.Equal(PortDataKind.JsonMessage, eventOutput.DataKind);
                Assert.False(eventOutput.IsRequired);
                Assert.Equal(PortDataSchema.JsonEnvelope, eventOutput.DataSchema);
            });
    }

    [Fact]
    public void Settings_FromJson_SelectsLedOxygenMethod()
    {
        var settings = Wave2BreathSettings.FromJson("{\"method\":\"ledOxygen\",\"emitAnomalyEvents\":false}");

        Assert.Equal(Wave2BreathDetectionMethod.LedOxygen, settings.Method);
        Assert.False(settings.EmitAnomalyEvents);
    }

    [Fact]
    public void Settings_RejectInvalidIntervals()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Wave2BreathSettings.FromJson("{\"minimumBreathIntervalMilliseconds\":4000,\"maximumBreathIntervalMilliseconds\":3000}"));
    }

    [Fact]
    public async Task OnPacketAsync_EmitsBreathsPerMinuteAfterTwoBeltPeaks()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(Wave2BreathSettings.Default with { EmitAnomalyEvents = false });
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 500_000_000,
            ChannelNames: ["belt"],
            Samples: [new double[] { 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0 }.AsMemory()],
            SequenceNumber: 7);

        await node.OnPacketAsync(Wave2BreathBlock.InputPortId, input, CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(Wave2BreathBlock.RateOutputPortId, emitted.OutputPortId);
        var output = Assert.IsType<FastStreamFrame>(emitted.Packet);
        Assert.Equal(new[] { "breath-rate-brpm" }, output.ChannelNames);

        Assert.Equal(5_000_000_000, output.StartTimeUnixNanoseconds);
        Assert.Equal(5_000_000_000, output.SamplePeriodNanoseconds);
        Assert.Equal(24.0, Assert.Single(output.Samples[0].ToArray()), 6);
    }

    [Fact]
    public async Task OnPacketAsync_LedOxygenMethodDetectsTroughs()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(Wave2BreathSettings.Default with
        {
            Method = Wave2BreathDetectionMethod.LedOxygen,
            EmitAnomalyEvents = false,
        });
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 500_000_000,
            ChannelNames: ["spo2"],
            Samples: [new double[] { 1.0, 0.0, 1.0, 1.0, 1.0, 1.0, 0.0, 1.0, 1.0, 1.0, 1.0 }.AsMemory()],
            SequenceNumber: 8);

        await node.OnPacketAsync(Wave2BreathBlock.InputPortId, input, CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        var output = Assert.IsType<FastStreamFrame>(emitted.Packet);
        Assert.Equal(24.0, Assert.Single(output.Samples[0].ToArray()), 6);
    }

    [Fact]
    public async Task OnPacketAsync_EmitsJsonEventForCoughLikeSpike()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(Wave2BreathSettings.Default with
        {
            CoughSpikeThresholdFraction = 0.6,
            MinimumBreathIntervalMilliseconds = 500.0,
        });
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 1_000_000_000,
            SamplePeriodNanoseconds: 100_000_000,
            ChannelNames: ["belt"],
            Samples: [new double[] { 0.0, 0.1, 0.2, 4.0, 0.2, 0.1 }.AsMemory()],
            SequenceNumber: 9);

        await node.OnPacketAsync(Wave2BreathBlock.InputPortId, input, CancellationToken.None);

        var eventPacket = Assert.Single(context.EmittedPackets);
        Assert.Equal(Wave2BreathBlock.EventOutputPortId, eventPacket.OutputPortId);
        var message = Assert.IsType<JsonMessage>(eventPacket.Packet);
        Assert.Equal("dataprocesses.breath-st.anomaly", message.Topic);
        Assert.Equal("cough-like-spike", message.Payload.GetProperty("eventType").GetString());
        Assert.Equal("breathBelt", message.Payload.GetProperty("method").GetString());
        Assert.Equal(3, message.Payload.GetProperty("sampleIndex").GetInt32());
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonPositiveSamplePeriod()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var input = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 0,
            ChannelNames: ["belt"],
            Samples: [new double[] { 0.0, 1.0, 0.0 }.AsMemory()],
            SequenceNumber: 0);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            async () => await node.OnPacketAsync(Wave2BreathBlock.InputPortId, input, CancellationToken.None));

        Assert.Contains("positive sample period", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Wave2BreathOutputMode.RateStream)]
    [InlineData(Wave2BreathOutputMode.RateJson)]
    public async Task Output_ReportsEveryFiveSecondsAndMarksUnavailable(Wave2BreathOutputMode mode)
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false, OutputMode: mode));
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 31)
            .Select(index => index is 1 or 6 ? 1.0 : 0.0).ToArray();
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(0, 500_000_000, ["signal"], [values.AsMemory()], 3), CancellationToken.None);
        Assert.Equal(3, context.EmittedPackets.Count);
        if (mode == Wave2BreathOutputMode.RateJson)
        {
            var first = Assert.IsType<JsonMessage>(context.EmittedPackets[0].Packet);
            var last = Assert.IsType<JsonMessage>(context.EmittedPackets[2].Packet);
            Assert.Equal("dataprocesses.wave2breath.rate", first.Topic);
            Assert.Equal(24, first.Payload.GetProperty("breathRateBpm").GetDouble(), 6);
            Assert.Equal(System.Text.Json.JsonValueKind.Null, last.Payload.GetProperty("breathRateBpm").ValueKind);
            Assert.Equal(DateTimeOffset.UnixEpoch.AddSeconds(15), last.Timestamp);
        }
        else
        {
            var first = Assert.IsType<FastStreamFrame>(context.EmittedPackets[0].Packet);
            var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[2].Packet);
            Assert.Equal(24, first.Samples[0].Span[0], 6);
            Assert.True(double.IsNaN(last.Samples[0].Span[0]));
            Assert.Equal(15_000_000_000, last.StartTimeUnixNanoseconds);
        }
    }

    [Fact]
    public async Task SingleSampleFrames_PreserveDetectionAcrossSessionSteps()
    {
        var context = new SessionContext();
        for (var index = 0; index <= 10; index++)
        {
            var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
            await node.InitializeAsync(context, CancellationToken.None);
            var value = index is 1 or 6 ? 1.0 : 0.0;
            await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
                new FastStreamFrame(index * 500_000_000L, 500_000_000, ["signal"], [new[] { value }.AsMemory()], index),
                CancellationToken.None);
            await node.StopAsync(CancellationToken.None);
        }

        var result = Assert.IsType<FastStreamFrame>(Assert.Single(context.Packets));
        Assert.Equal(24, result.Samples[0].Span[0], 6);
    }

    [Fact]
    public async Task NonFiniteSamples_ResetRateBeforeNextReport()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
        await node.InitializeAsync(context, CancellationToken.None);
        var values = new double[] { 0, 1, 0, 0, 0, 0, 1, 0, double.NaN, 0, 0 };
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(0, 500_000_000, ["signal"], [values.AsMemory()], 0), CancellationToken.None);
        var frame = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.True(double.IsNaN(frame.Samples[0].Span[0]));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(16_000_000_000L)]
    public async Task TimestampDiscontinuity_ResetsHistoryAndReportingClock(long nextTimestamp)
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
        await node.InitializeAsync(context, CancellationToken.None);
        var values = new double[] { 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0 };
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(0, 500_000_000, ["signal"], [values.AsMemory()], 0), CancellationToken.None);
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(nextTimestamp, 500_000_000, ["signal"], [new double[11].AsMemory()], 1), CancellationToken.None);
        Assert.Equal(2, context.EmittedPackets.Count);
        var last = Assert.IsType<FastStreamFrame>(context.EmittedPackets[1].Packet);
        Assert.Equal(nextTimestamp + 5_000_000_000, last.StartTimeUnixNanoseconds);
        Assert.True(double.IsNaN(last.Samples[0].Span[0]));
    }

    [Fact]
    public async Task EmptyFrameAndCancellation_DoNotEmit()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 500_000_000, ["signal"], [Array.Empty<double>().AsMemory()], 0);
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId, frame, CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(Wave2BreathBlock.InputPortId, frame, cancellation.Token));
        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task ReportTiming_RemainsExactAtLargeUnixNanosecondValues()
    {
        var context = new RecordingNodeContext();
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
        await node.InitializeAsync(context, CancellationToken.None);
        const long start = 1_700_000_000_000_000_001;
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(start, 4_999_999_999, ["signal"], [new double[2].AsMemory()], 0), CancellationToken.None);
        Assert.Empty(context.EmittedPackets);
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId,
            new FastStreamFrame(start + 5_000_000_000, 1, ["signal"], [new double[1].AsMemory()], 1), CancellationToken.None);
        Assert.Equal(start + 5_000_000_000,
            Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet).StartTimeUnixNanoseconds);
    }

    [Fact]
    public void Settings_ValidatesOutputMode()
    {
        Assert.Equal(Wave2BreathOutputMode.RateStream, Wave2BreathSettings.FromJson("{}").OutputMode);
        Assert.Equal(Wave2BreathOutputMode.RateJson, Wave2BreathSettings.FromJson("{\"outputMode\":\"rate-json\"}").OutputMode);
        Assert.Throws<ArgumentException>(() => Wave2BreathSettings.FromJson("{\"outputMode\":\"waveform\"}"));
    }

    [Theory]
    [InlineData(Wave2BreathOutputMode.RateJson, PortDataSchema.TimeSeries1D)]
    [InlineData(Wave2BreathOutputMode.RateStream, PortDataSchema.JsonEnvelope)]
    public async Task InitializeAsync_RejectsInactiveRateConnection(Wave2BreathOutputMode mode, PortDataSchema schema)
    {
        var node = new Wave2BreathNode(new Wave2BreathSettings(OutputMode: mode));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = schema }, CancellationToken.None));
    }

    [Fact]
    public async Task Processing_MeasuresSyntheticWaveform()
    {
        var node = new Wave2BreathNode(new Wave2BreathSettings(EmitAnomalyEvents: false));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 30_000).Select(index => Math.Sin(2 * Math.PI * index / 150)).ToArray();
        var frame = new FastStreamFrame(0, 33_333_333, ["signal"], [values.AsMemory()], 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var stopwatch = Stopwatch.StartNew();
        await node.OnPacketAsync(Wave2BreathBlock.InputPortId, frame, CancellationToken.None);
        stopwatch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"30,000 synthetic samples: {stopwatch.Elapsed.TotalMilliseconds:F2} ms, {allocated} bytes allocated.");
        Assert.NotEmpty(context.EmittedPackets);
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

}
using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.FftTS;

public sealed class FftTSBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_ExposesSelectedInputAndTypedOutputs()
    {
        var ports = FftTSBlock.Definition.Ports;
        Assert.Equal("FFT", FftTSBlock.Definition.DisplayName);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D, PortDataSchema.FixedRateTimeSeries1D],
            ports[0].SupportedDataSchemas);
        Assert.Equal(PortDataSchema.NumericVector1D, ports[1].DataSchema);
        Assert.Equal(PortDataSchema.Spectrum1D, ports[2].DataSchema);
        Assert.Equal(PortDataSchema.NumericMatrix2D, ports[3].DataSchema);
    }

    [Fact]
    public async Task FixedRate_TransformsEachFrameAndPreservesExactMultichannelMetadata()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(InputMode: "fs"));
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(123_000_000, 22_675, ["sine", "constant"],
            [new double[] { 0, 1, 0, -1 }, new double[] { 2, 2, 2, 2 }], 42, 44_100);
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { SequenceNumber = 43 }, CancellationToken.None);

        Assert.Equal(4, context.EmittedPackets.Count);
        var vector = Assert.IsType<NumericVectorFrame>(context.EmittedPackets[0].Packet);
        var spectrum = Assert.IsType<SpectrumFrame>(context.EmittedPackets[1].Packet);
        Assert.Equal(1, vector.Values.Span[1], 10);
        Assert.Equal(2, spectrum.Magnitudes[1].Span[0], 10);
        Assert.Equal(44_100.0 / 4, spectrum.FrequencyResolutionHertz);
        Assert.Equal(44_100, spectrum.SourceSampleRateHertz);
        Assert.Equal(frame.StartTimeUnixNanoseconds, spectrum.SourceStartTimeUnixNanoseconds);
        Assert.Equal(frame.SamplePeriodNanoseconds, spectrum.SourceSamplePeriodNanoseconds);
        Assert.Equal(frame.ChannelNames, spectrum.ChannelNames);
        Assert.Equal(42, spectrum.SequenceNumber);
        Assert.Equal(DateTimeOffset.UnixEpoch.AddMilliseconds(123), vector.Timestamp);
        Assert.Equal(43, Assert.IsType<SpectrumFrame>(context.EmittedPackets[3].Packet).SequenceNumber);
    }

    [Fact]
    public async Task FixedRate_ValidatesRateAndChannelShapeAndAcceptsEmptySamples()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(InputMode: "fs"));
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 1, ["a", "b"], [new double[] { 1 }, new double[] { 1 }], 0, 44_100);
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { SampleRateHertz = null }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { Samples = [new double[] { 1 }, Array.Empty<double>()] }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { ChannelNames = [], Samples = [] }, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { Samples = [new double[] { double.NaN }, new double[] { 1 }] }, CancellationToken.None));
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame with { ChannelNames = ["a"], Samples = [Array.Empty<double>()] }, CancellationToken.None);
        Assert.Empty(Assert.IsType<NumericVectorFrame>(context.EmittedPackets[0].Packet).Values.ToArray());
        Assert.Equal(0, Assert.IsType<SpectrumFrame>(context.EmittedPackets[1].Packet).FrequencyResolutionHertz);
    }

    [Fact]
    public async Task FixedRate_TransformsOddFrameLengthAndHonorsCancellation()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(InputMode: "fs"));
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 0, ["a"], [new double[] { 1, 0, 0 }], 0, 44_100);
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        var spectrum = Assert.IsType<SpectrumFrame>(context.EmittedPackets[1].Packet);
        Assert.Equal(1.0 / 3, spectrum.Magnitudes[0].Span[0], 10);
        Assert.Equal(2.0 / 3, spectrum.Magnitudes[0].Span[1], 10);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(FftTSBlock.InputPortId, frame, cts.Token));
        Assert.Equal(2, context.EmittedPackets.Count);
    }

    [Fact]
    public async Task FixedRate_ReportsSyntheticProcessingCost()
    {
        var node = new FftTSNode(new FftTSSettings(InputMode: "fs"));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 2048).Select(i => Math.Sin(2 * Math.PI * i / 128)).ToArray();
        var frame = new FastStreamFrame(0, 22_675, ["signal"], [values.AsMemory()], 0, 44_100);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        watch.Stop();
        output.WriteLine($"2048 synthetic FS samples: {watch.Elapsed.TotalMilliseconds:F2} ms, {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated.");
        Assert.Equal(2, context.EmittedPackets.Count);
    }

    [Theory]
    [InlineData(256)]
    [InlineData(512)]
    [InlineData(1024)]
    [InlineData(2048)]
    public async Task Wave_EmitsExpectedSpectrumAtSelectedSize(int count)
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(SampleCount: count));
        await node.InitializeAsync(context, CancellationToken.None);
        var signal = Enumerable.Range(0, count).Select(i => Math.Sin(2 * Math.PI * 4 * i / count)).ToArray();
        var frame = new FastStreamFrame(0, 1_000_000, ["signal"], [signal.AsMemory()], 3);
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        var vector = Assert.IsType<NumericVectorFrame>(context.EmittedPackets[0].Packet);
        var spectrum = Assert.IsType<SpectrumFrame>(context.EmittedPackets[1].Packet);
        Assert.Equal(1, vector.Values.Span[4], 10);
        Assert.Equal(1000.0 / count, spectrum.FrequencyResolutionHertz, 10);
        Assert.Equal(0, spectrum.SourceStartTimeUnixNanoseconds);
        Assert.Equal(count / 2 + 1, vector.Length);
    }

    [Fact]
    public async Task Wave_InterpolatesIrregularTimestamps()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(TimingMode: "resample"));
        await node.InitializeAsync(context, CancellationToken.None);
        for (var index = 0; index <= 128; index++)
        {
            var value = (double)(index * 2);
            var frame = new FastStreamFrame(index * 2_000_000L, 2_000_000, ["signal"], [new[] { value }.AsMemory()], index);
            await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        }

        var vector = Assert.IsType<NumericVectorFrame>(context.EmittedPackets[0].Packet);
        Assert.Equal(127.5, vector.Values.Span[0], 8);
        Assert.Equal(2, context.EmittedPackets.Count);
    }

    [Fact]
    public async Task Wave_StrictModeRejectsIrregularTime()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode();
        await node.InitializeAsync(context, CancellationToken.None);
        foreach (var time in new long[] { 0, 1_000_000 })
        {
            await node.OnPacketAsync(FftTSBlock.InputPortId,
                new FastStreamFrame(time, 1_000_000, ["signal"], [new double[] { 0 }.AsMemory()], 0), CancellationToken.None);
        }

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(FftTSBlock.InputPortId,
                new FastStreamFrame(2_100_000, 1_000_000, ["signal"], [new double[] { 0 }.AsMemory()], 0), CancellationToken.None));
    }

    [Fact]
    public async Task Wave_RejectsExcessiveInterpolationGap()
    {
        var node = new FftTSNode(new FftTSSettings(TimingMode: "resample"));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        await node.OnPacketAsync(FftTSBlock.InputPortId,
            new FastStreamFrame(0, 1_000_000, ["signal"], [new double[] { 1 }.AsMemory()], 0), CancellationToken.None);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(FftTSBlock.InputPortId,
                new FastStreamFrame(65_537_000_000, 1_000_000, ["signal"], [new double[] { 2 }.AsMemory()], 1), CancellationToken.None));
    }

    [Fact]
    public async Task Wave_UsesSignalNotMillisAndRetainsSessionState()
    {
        var context = new SessionContext();
        for (var index = 0; index < 256; index++)
        {
            var node = new FftTSNode();
            await node.InitializeAsync(context, CancellationToken.None);
            var value = Math.Cos(2 * Math.PI * 3 * index / 256);
            var frame = new FastStreamFrame(index * 1_000_000L, 1_000_000, ["millis", "value"],
                [new double[] { index }.AsMemory(), new[] { value }.AsMemory()], index);
            await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
            await node.StopAsync(CancellationToken.None);
        }

        var vector = Assert.IsType<NumericVectorFrame>(context.Packets[0]);
        Assert.Equal(1, vector.Values.Span[3], 10);
        Assert.Equal(2, context.Packets.Count);
    }

    [Fact]
    public async Task Vector_TransformsNonPowerOfTwo()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(InputMode: "vector"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(FftTSBlock.InputPortId, new NumericVectorFrame("x", new double[] { 1, 0, 0 }.AsMemory(), 7), CancellationToken.None);
        var vector = Assert.IsType<NumericVectorFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(1.0 / 3, vector.Values.Span[0], 10);
        Assert.Equal(2.0 / 3, vector.Values.Span[1], 10);
        Assert.Equal(7, vector.SequenceNumber);
    }

    [Fact]
    public async Task Matrix_TransformsBothAxesAndPreservesShape()
    {
        var context = new RecordingNodeContext();
        var node = new FftTSNode(new FftTSSettings(InputMode: "matrix"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(FftTSBlock.InputPortId,
            new NumericMatrixFrame("x", 2, 3, new double[] { 1, 0, 0, 0, 0, 0 }.AsMemory(), 9), CancellationToken.None);
        var matrix = Assert.IsType<NumericMatrixFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(2, matrix.RowCount);
        Assert.Equal(3, matrix.ColumnCount);
        Assert.All(matrix.ValuesRowMajor.ToArray(), value => Assert.Equal(1.0 / 6, value, 10));
        Assert.Equal(9, matrix.SequenceNumber);
    }

    [Fact]
    public async Task InvalidModePacketAndCancellationAreRejected()
    {
        var node = new FftTSNode();
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(FftTSBlock.InputPortId, new NumericVectorFrame("x", new double[] { 1 }.AsMemory(), 0), CancellationToken.None));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await node.OnPacketAsync(FftTSBlock.InputPortId, new NumericVectorFrame("x", new double[] { 1 }.AsMemory(), 0), cts.Token));
        Assert.Empty(context.EmittedPackets);
        Assert.Throws<ArgumentOutOfRangeException>(() => FftTSSettings.FromJson("{\"sampleCount\":300}"));
    }

    [Theory]
    [InlineData("matrix", PortDataSchema.NumericVector1D)]
    [InlineData("vector", PortDataSchema.Spectrum1D)]
    [InlineData("wave", PortDataSchema.NumericMatrix2D)]
    public async Task Initialize_RejectsInactiveOutputConnection(string mode, PortDataSchema connectedSchema)
    {
        var node = new FftTSNode(new FftTSSettings(InputMode: mode));
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = connectedSchema }, CancellationToken.None));
    }

    [Fact]
    public async Task Wave_ReportsSyntheticProcessingCost()
    {
        var node = new FftTSNode(new FftTSSettings(SampleCount: 2048));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 2048).Select(i => Math.Sin(2 * Math.PI * i / 128)).ToArray();
        var frame = new FastStreamFrame(0, 1_000_000, ["signal"], [values.AsMemory()], 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        await node.OnPacketAsync(FftTSBlock.InputPortId, frame, CancellationToken.None);
        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"2048 synthetic Wave samples: {watch.Elapsed.TotalMilliseconds:F2} ms, {allocated} bytes allocated.");
        Assert.Equal(2, context.EmittedPackets.Count);
    }

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];
        public string NodeId => "fft";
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

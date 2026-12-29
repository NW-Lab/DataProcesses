using System.Diagnostics;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.Wavelet;

public sealed class WaveletBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_DeclaresAllModesAndDescribedPorts()
    {
        Assert.Equal(WaveletBlock.IconPath, WaveletBlock.Definition.IconPath);
        Assert.NotEqual(FftTSBlock.IconPath, WaveletBlock.Definition.IconPath);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D],
            WaveletBlock.Definition.Ports[0].SupportedDataSchemas);
        Assert.All(WaveletBlock.Definition.Ports, port => Assert.False(string.IsNullOrWhiteSpace(port.Description)));
        Assert.Throws<ArgumentOutOfRangeException>(() => WaveletSettings.FromJson("{\"levels\":12}"));
        Assert.Throws<ArgumentException>(() => WaveletSettings.FromJson("{\"levels\":9,\"sampleCount\":256}"));
    }

    [Fact]
    public async Task Vector_TwoLevelsProducePackedSignedCoefficients()
    {
        var context = new RecordingNodeContext();
        var node = new WaveletNode(new WaveletSettings(InputMode: "vector", Levels: 2));
        await node.InitializeAsync(context, CancellationToken.None);
        var timestamp = DateTimeOffset.UnixEpoch;
        await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericVectorFrame("input", new double[] { 1, 2, 3, 4 }, 5, timestamp), CancellationToken.None);
        var result = Assert.IsType<NumericVectorFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(5, result.Values.Span[0], 10);
        Assert.Equal(-2, result.Values.Span[1], 10);
        Assert.Equal(-1 / Math.Sqrt(2), result.Values.Span[2], 10);
        Assert.Equal(-1 / Math.Sqrt(2), result.Values.Span[3], 10);
        Assert.Equal(timestamp, result.Timestamp);
        Assert.Equal(5, result.SequenceNumber);
    }

    [Fact]
    public async Task Vector_OddLengthRepeatsLastValue()
    {
        var context = new RecordingNodeContext();
        var node = new WaveletNode(new WaveletSettings(InputMode: "vector"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericVectorFrame("input", new double[] { 1, 2, 3 }, 0), CancellationToken.None);
        var result = Assert.IsType<NumericVectorFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(4, result.Length);
        Assert.Equal(3 / Math.Sqrt(2), result.Values.Span[0], 10);
        Assert.Equal(6 / Math.Sqrt(2), result.Values.Span[1], 10);
        Assert.Equal(-1 / Math.Sqrt(2), result.Values.Span[2], 10);
        Assert.Equal(0, result.Values.Span[3], 10);
    }

    [Fact]
    public async Task Matrix_TransformsBothAxes()
    {
        var context = new RecordingNodeContext();
        var node = new WaveletNode(new WaveletSettings(InputMode: "matrix"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericMatrixFrame("input", 2, 2, new double[] { 1, 2, 3, 4 }, 4), CancellationToken.None);
        var result = Assert.IsType<NumericMatrixFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(2, result.RowCount);
        Assert.Equal(2, result.ColumnCount);
        Assert.Equal(5, result.ValuesRowMajor.Span[0], 10);
        Assert.Equal(-1, result.ValuesRowMajor.Span[1], 10);
        Assert.Equal(-2, result.ValuesRowMajor.Span[2], 10);
        Assert.Equal(0, result.ValuesRowMajor.Span[3], 10);
    }

    [Fact]
    public async Task Matrix_PadsBothAxesAndPreservesMetadata()
    {
        var context = new RecordingNodeContext();
        var node = new WaveletNode(new WaveletSettings(InputMode: "matrix"));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericMatrixFrame("input", 1, 3, new double[] { 1, 2, 3 }, 8, DateTimeOffset.UnixEpoch), CancellationToken.None);
        var result = Assert.IsType<NumericMatrixFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(2, result.RowCount);
        Assert.Equal(4, result.ColumnCount);
        Assert.Equal(3, result.ValuesRowMajor.Span[0], 10);
        Assert.Equal(6, result.ValuesRowMajor.Span[1], 10);
        Assert.Equal(-1, result.ValuesRowMajor.Span[2], 10);
        Assert.Equal(0, result.ValuesRowMajor.Span[3], 10);
        Assert.Equal(DateTimeOffset.UnixEpoch, result.Timestamp);
        Assert.Equal(8, result.SequenceNumber);
    }

    [Fact]
    public async Task Wave_StrictTimingRejectsIrregularSamples()
    {
        var node = new WaveletNode();
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        foreach (var time in new long[] { 0, 1_000_000 })
        {
            await node.OnPacketAsync(WaveletBlock.InputPortId,
                new FastStreamFrame(time, 1_000_000, ["signal"], [new double[] { 0 }], 0), CancellationToken.None);
        }

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(WaveletBlock.InputPortId,
                new FastStreamFrame(2_100_000, 1_000_000, ["signal"], [new double[] { 0 }], 0), CancellationToken.None));
    }

    [Fact]
    public async Task Wave_RetainsWindowAcrossNodeInstancesAndIgnoresMillis()
    {
        var context = new SessionContext();
        for (var index = 0; index < 256; index++)
        {
            var node = new WaveletNode();
            await node.InitializeAsync(context, CancellationToken.None);
            await node.OnPacketAsync(WaveletBlock.InputPortId,
                new FastStreamFrame(index * 1_000_000L, 1_000_000, ["millis", "signal"],
                    [new double[] { index }, new double[] { 2 }], index), CancellationToken.None);
        }

        var result = Assert.IsType<NumericVectorFrame>(Assert.Single(context.Packets));
        Assert.Equal(2 * Math.Sqrt(2), result.Values.Span[0], 10);
        Assert.Equal(0, result.Values.Span[128], 10);
        Assert.Equal(DateTimeOffset.UnixEpoch, result.Timestamp);
    }

    [Fact]
    public async Task InvalidInputAndCancellationAreRejected()
    {
        var node = new WaveletNode(new WaveletSettings(InputMode: "vector", Levels: 3));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericVectorFrame("short", new double[] { 1, 2 }, 0), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericVectorFrame("nan", new double[] { 1, 2, 3, double.NaN }, 0), CancellationToken.None));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await node.OnPacketAsync(WaveletBlock.InputPortId,
            new NumericVectorFrame("cancel", new double[] { 1 }, 0), cts.Token));
        Assert.Empty(context.EmittedPackets);
    }

    [Fact]
    public async Task Wave_ReportsSyntheticProcessingCost()
    {
        var node = new WaveletNode(new WaveletSettings(SampleCount: 2048));
        var context = new RecordingNodeContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var values = Enumerable.Range(0, 2048).Select(i => Math.Sin(2 * Math.PI * i / 128)).ToArray();
        var frame = new FastStreamFrame(0, 1_000_000, ["signal"], [values.AsMemory()], 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        await node.OnPacketAsync(WaveletBlock.InputPortId, frame, CancellationToken.None);
        watch.Stop();
        output.WriteLine($"2048 synthetic Wave samples: {watch.Elapsed.TotalMilliseconds:F2} ms, {GC.GetAllocatedBytesForCurrentThread() - before} bytes allocated.");
        Assert.Single(context.EmittedPackets);
    }

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];
        public string NodeId => "wavelet";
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

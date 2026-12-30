using DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.WaveMovingAverage;

public sealed class WaveMovingAverageTests
{
    [Fact]
    public async Task DurationWindow_UsesExactFixedRateInsteadOfRoundedPeriod()
    {
        var node = new WaveMovingAverageNodeFactory().CreateNode("average",
            """{"windowMode":"duration","windowDurationMilliseconds":0.045351}""");
        var context = new SchemaContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 22_676, ["a"], [new double[] { 1, 2, 3 }.AsMemory()], 0, 44_100);
        await ((IConnectionAwareNode)node).OnPacketAsync("input", frame, "source", "out", null, CancellationToken.None);
        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.Packets));
        Assert.Equal(2, output.Samples[0].Span[2]);
    }

    [Fact]
    public async Task FixedRate_AveragesChannelsAcrossFramesAndRejectsMissingRate()
    {
        var node = new WaveMovingAverageNodeFactory().CreateNode("average", """{"windowSize":2}""");
        var context = new SchemaContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 22_676, ["a", "b"],
            [new double[] { 2, 4 }.AsMemory(), new double[] { 10, 20 }.AsMemory()], 0, 44_100);
        var aware = (IConnectionAwareNode)node;
        await aware.OnPacketAsync("input", frame, "source", "out", null, CancellationToken.None);
        await aware.OnPacketAsync("input", frame with
        {
            StartTimeUnixNanoseconds = 2 * 1_000_000_000L / 44_100,
            Samples = [new double[] { 6 }.AsMemory(), new double[] { 30 }.AsMemory()],
            SequenceNumber = 1,
        }, "source", "out", null, CancellationToken.None);
        var output = Assert.IsType<FastStreamFrame>(context.Packets[1]);
        Assert.Equal(44_100, output.SampleRateHertz);
        Assert.Equal(5, output.Samples[0].Span[0]);
        Assert.Equal(25, output.Samples[1].Span[0]);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await aware.OnPacketAsync("input", frame with { SampleRateHertz = null }, "source", "out", null, CancellationToken.None));
    }

    private sealed class SchemaContext : IInputSchemaAwareNodeContext
    {
        public string NodeId => "average";
        public List<IDataPacket> Packets { get; } = [];
        public PortDataSchema GetResolvedInputSchema(string inputPortId, string sourceNodeId, string sourcePortId) =>
            PortDataSchema.FixedRateTimeSeries1D;
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            Packets.Add(packet);
            return ValueTask.CompletedTask;
        }
    }
}

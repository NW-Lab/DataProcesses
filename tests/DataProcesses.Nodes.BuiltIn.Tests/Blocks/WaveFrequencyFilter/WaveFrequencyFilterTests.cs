using DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.WaveFrequencyFilter;

public sealed class WaveFrequencyFilterTests
{
    [Fact]
    public async Task Notch_UsesFixedRateAndPreservesMetadataAcrossFrames()
    {
        var node = new WaveFrequencyFilterNodeFactory().CreateNode("filter",
            """{"filterType":"notch","cutoffFrequencyHertz":50,"notchBandwidthHertz":4}""");
        var context = new SchemaContext();
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(123, 22_676, ["a", "b"],
            [new double[] { 1, 0 }.AsMemory(), new double[] { 0, 1 }.AsMemory()], 3, 44_100);
        await ((IConnectionAwareNode)node).OnPacketAsync("input", frame, "source", "out", null, CancellationToken.None);
        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.Packets));
        Assert.Equal(frame.SampleRateHertz, output.SampleRateHertz);
        Assert.Equal(frame.StartTimeUnixNanoseconds, output.StartTimeUnixNanoseconds);
        Assert.Equal(frame.SequenceNumber, output.SequenceNumber);
        Assert.Equal(2, output.ChannelCount);

        var invalid = frame with { SampleRateHertz = null };
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await ((IConnectionAwareNode)node).OnPacketAsync("input", invalid, "source", "out", null, CancellationToken.None));
    }

    private sealed class SchemaContext : IInputSchemaAwareNodeContext
    {
        public string NodeId => "filter";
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

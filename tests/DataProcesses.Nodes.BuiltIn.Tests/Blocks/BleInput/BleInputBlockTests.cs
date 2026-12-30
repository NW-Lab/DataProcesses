using System.Text;

using DataProcesses.Nodes.BuiltIn;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.BleInput;

public sealed class BleInputBlockTests
{
    [Fact]
    public void Definition_DeclaresOneFlexibleFastStreamOutput()
    {
        var factory = new BleInputNodeFactory();
        var port = Assert.Single(factory.Definition.Ports);

        Assert.Equal(BleInputBlock.TypeId, factory.Definition.TypeId);
        Assert.Equal("BleIn", factory.Definition.DisplayName);
        Assert.Equal("BleIn", factory.Definition.Title);
        Assert.Equal(BleInputBlock.DataPortId, port.Id);
        Assert.Equal(PortDirection.Output, port.Direction);
        Assert.Equal(PortDataKind.FastStream, port.DataKind);
        Assert.Equal(
            [
                PortDataSchema.TimeSeries1D,
                PortDataSchema.FixedRateTimeSeries1D,
                PortDataSchema.NumericVector1D,
            ],
            port.SupportedDataSchemas);
        Assert.DoesNotContain(new BuiltInNodePlugin().NodeFactories,
            candidate => BleInputBlock.LegacyTypeSchemas.ContainsKey(candidate.Definition.TypeId));
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, "0,1.5,2.5\n", typeof(FastStreamFrame))]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, "0,1.5,2.5\n", typeof(FastStreamFrame))]
    [InlineData(PortDataSchema.NumericVector1D, "0,0.1,0.2,9.8\n", typeof(NumericVectorFrame))]
    public async Task StartAsync_UsesConnectedSchemaToSelectTypedOutput(
        PortDataSchema schema,
        string notification,
        Type expectedPacketType)
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = schema };
        var node = new BleInputNode(
            new BleInputSettings(ChannelCount: 2),
            getTimestamp: static () => DateTimeOffset.UnixEpoch,
            notificationSourceFactory: _ => NotificationSource(notification));

        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(BleInputBlock.DataPortId, emitted.OutputPortId);
        Assert.Equal(expectedPacketType, emitted.Packet.GetType());
        if (schema == PortDataSchema.FixedRateTimeSeries1D)
        {
            Assert.Equal(1000, Assert.IsType<FastStreamFrame>(emitted.Packet).SampleRateHertz);
        }

        if (schema == PortDataSchema.NumericVector1D)
        {
            Assert.Equal(
                new double[] { 0.1, 0.2, 9.8 },
                Assert.IsType<NumericVectorFrame>(emitted.Packet).Values.ToArray());
        }
    }

    [Fact]
    public async Task InitializeAsync_UsesTimeSeriesWhenOutputIsUnconnected()
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Unspecified };
        var node = new BleInputNode(
            BleInputSettings.Default,
            getTimestamp: static () => DateTimeOffset.UnixEpoch,
            notificationSourceFactory: _ => NotificationSource("0,1,2\n"));

        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
    }

    [Fact]
    public async Task InitializeAsync_RejectsUnsupportedSchema()
    {
        var node = new BleInputNode(BleInputSettings.Default);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(
                new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.Image2D },
                CancellationToken.None));
    }

    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> NotificationSource(string notification)
    {
        yield return Encoding.UTF8.GetBytes(notification).AsMemory();
        await Task.Yield();
    }
}

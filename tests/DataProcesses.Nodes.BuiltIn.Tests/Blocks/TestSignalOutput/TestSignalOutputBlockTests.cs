using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.TestSignalOutput;

public sealed class TestSignalOutputBlockTests
{
    [Theory]
    [InlineData("TS", PortDataSchema.TimeSeries1D, typeof(FastStreamFrame))]
    [InlineData("FS", PortDataSchema.FixedRateTimeSeries1D, typeof(FastStreamFrame))]
    [InlineData("Vector", PortDataSchema.NumericVector1D, typeof(NumericVectorFrame))]
    [InlineData("Image", PortDataSchema.Image2D, typeof(ImageFrame))]
    public async Task StartAsync_EmitsSelectedType(string format, PortDataSchema schema, Type packetType)
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = schema };
        var node = new TestSignalOutputNode($"{{\"outputFormat\":\"{format}\"}}", () => DateTimeOffset.UnixEpoch);
        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);

        var output = Assert.Single(context.EmittedPackets, item => item.OutputPortId == TestSignalOutputBlock.StreamPortId);
        Assert.Equal(packetType, output.Packet.GetType());
        if (format == "FS")
        {
            Assert.Equal(44_100, Assert.IsType<FastStreamFrame>(output.Packet).SampleRateHertz);
        }
    }

    [Fact]
    public async Task InitializeAsync_RejectsConflictingConnection()
    {
        var node = new TestSignalOutputNode("{\"outputFormat\":\"Vector\"}");
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.TimeSeries1D }, CancellationToken.None));
    }

    [Fact]
    public void Definition_ExposesAllFormatsAndPayloadPorts()
    {
        Assert.Equal("TestSignal", TestSignalOutputBlock.Definition.DisplayName);
        Assert.Equal("TestSignal", TestSignalOutputBlock.Definition.Title);
        var ports = TestSignalOutputBlock.Definition.Ports;
        var stream = Assert.Single(ports, port => port.Id == TestSignalOutputBlock.StreamPortId);
        Assert.Equal(4, stream.SupportedDataSchemas!.Count);
        Assert.Contains(PortDataSchema.Image2D, stream.SupportedDataSchemas);
        Assert.Contains(ports, port => port.Id == TestSignalOutputBlock.PayloadInputPortId && port.Direction == PortDirection.Input);
        Assert.Contains(ports, port => port.Id == TestSignalOutputBlock.PayloadOutputPortId && port.Direction == PortDirection.Output);
    }

    [Fact]
    public async Task FixedRate_RejectsPayload()
    {
        var node = new TestSignalOutputNode("{\"outputFormat\":\"FS\"}");
        await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.FixedRateTimeSeries1D }, CancellationToken.None);
        var message = new JsonMessage("control", JsonSerializer.SerializeToElement(new { isEnabled = false }), DateTimeOffset.UnixEpoch);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(TestSignalOutputBlock.PayloadInputPortId, message, CancellationToken.None));
    }

    [Fact]
    public async Task TimeSeriesPayload_PassesThroughAndUpdatesEnabledState()
    {
        var context = new RecordingNodeContext();
        var node = new TestSignalOutputNode("{}");
        await node.InitializeAsync(context, CancellationToken.None);
        var message = new JsonMessage("control", JsonSerializer.SerializeToElement(new { isEnabled = false }), DateTimeOffset.UnixEpoch);
        await node.OnPacketAsync(TestSignalOutputBlock.PayloadInputPortId, message, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
        Assert.Contains(context.EmittedPackets, item => ReferenceEquals(item.Packet, message));
        Assert.DoesNotContain(context.EmittedPackets, item => item.OutputPortId == TestSignalOutputBlock.StreamPortId);
    }

    [Fact]
    public void Settings_RejectInvalidOutputFormat()
    {
        Assert.Throws<ArgumentException>(() => new TestSignalOutputNode("{\"outputFormat\":\"Unknown\"}"));
    }

    [Fact]
    public async Task StartAsync_HonorsCancellation()
    {
        var node = new TestSignalOutputNode("{\"outputFormat\":\"FS\"}");
        await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.FixedRateTimeSeries1D }, CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await node.StartAsync(cancellation.Token));
    }
}

using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.BleNotify;

public sealed class BleNotifyBlockTests
{
    [Fact]
    public void Definition_DeclaresControlAndFlexibleOutput()
    {
        var control = BleNotifyBlock.Definition.Ports.Single(port => port.Id == BleNotifyBlock.ControlPortId);
        var data = BleNotifyBlock.Definition.Ports.Single(port => port.Id == BleNotifyBlock.DataPortId);
        Assert.Equal(PortDirection.Input, control.Direction);
        Assert.Equal(PortDataSchema.JsonEnvelope, control.DataSchema);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D,
            PortDataSchema.NumericVector1D], data.SupportedDataSchemas);
        Assert.All(BleNotifyBlock.Definition.Ports, port => Assert.False(string.IsNullOrWhiteSpace(port.Description)));
    }

    [Fact]
    public async Task Commands_StartStopAndRestartReception()
    {
        var starts = Channel.CreateUnbounded<Channel<byte[]>>();
        var stopped = Channel.CreateUnbounded<bool>();
        var output = Channel.CreateUnbounded<IDataPacket>();
        var settings = new BleNotifySettings(BleInputSettings.Default, StartOnFlowStart: false);
        var node = new BleNotifyNode(settings, () => new BleInputNode(settings.Ble,
            () => DateTimeOffset.UnixEpoch, token => Notifications(starts.Writer, stopped.Writer, token)));
        await node.InitializeAsync(new OutputContext(output.Writer), CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        var running = node.StartAsync(cancellation.Token).AsTask();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            Assert.False(starts.Reader.TryRead(out _));
            await SendCommandAsync(node, "Start", timeout.Token);
            var first = await starts.Reader.ReadAsync(timeout.Token);
            await first.Writer.WriteAsync(Encoding.UTF8.GetBytes("0,1,2\n"), timeout.Token);
            var packet = Assert.IsType<FastStreamFrame>(await output.Reader.ReadAsync(timeout.Token));
            Assert.Equal(1, packet.Samples[0].Span[0]);
            await SendCommandAsync(node, "Stop", timeout.Token);
            Assert.True(await stopped.Reader.ReadAsync(timeout.Token));
            await SendCommandAsync(node, "Stop", timeout.Token);
            await SendCommandAsync(node, "Start", timeout.Token);
            var second = await starts.Reader.ReadAsync(timeout.Token);
            await second.Writer.WriteAsync(Encoding.UTF8.GetBytes("0,3,4\n"), timeout.Token);
            var restarted = Assert.IsType<FastStreamFrame>(await output.Reader.ReadAsync(timeout.Token));
            Assert.Equal(0, restarted.SequenceNumber);
            Assert.Equal(3, restarted.Samples[0].Span[0]);
        }
        finally
        {
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await running);
            await node.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task RejectsInvalidPayload()
    {
        var node = new BleNotifyNode(new BleNotifySettings(BleInputSettings.Default, false));
        await node.InitializeAsync(new OutputContext(Channel.CreateUnbounded<IDataPacket>().Writer), CancellationToken.None);
        using var json = JsonDocument.Parse("""{"command":"Pause"}""");
        await Assert.ThrowsAsync<ArgumentException>(async () => await node.OnPacketAsync(
            BleNotifyBlock.ControlPortId, new JsonMessage("control", json.RootElement, DateTimeOffset.UnixEpoch), CancellationToken.None));
    }

    [Fact]
    public async Task ReceiverFailure_CompletesQueuedCommands()
    {
        var node = new BleNotifyNode(new BleNotifySettings(BleInputSettings.Default, true),
            () => throw new InvalidOperationException("Synthetic receiver failure."));
        await node.InitializeAsync(new OutputContext(Channel.CreateUnbounded<IDataPacket>().Writer), CancellationToken.None);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var stop = SendCommandAsync(node, "Stop", timeout.Token);
        var queued = SendCommandAsync(node, "Start", timeout.Token);

        await Assert.ThrowsAsync<InvalidOperationException>(async () => await node.StartAsync(timeout.Token));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await stop);
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () => await queued);
        Assert.Contains("stopped before processing", exception.Message);
    }

    private static async Task SendCommandAsync(BleNotifyNode node, string command, CancellationToken token)
    {
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(new { command }));
        await node.OnPacketAsync(BleNotifyBlock.ControlPortId,
            new JsonMessage("control", json.RootElement, DateTimeOffset.UnixEpoch), token);
    }

    private static async IAsyncEnumerable<ReadOnlyMemory<byte>> Notifications(
        ChannelWriter<Channel<byte[]>> started, ChannelWriter<bool> stopped,
        [EnumeratorCancellation] CancellationToken token)
    {
        var notifications = Channel.CreateUnbounded<byte[]>();
        await started.WriteAsync(notifications, token);
        try
        {
            await foreach (var value in notifications.Reader.ReadAllAsync(token))
            {
                yield return value;
            }
        }
        finally
        {
            stopped.TryWrite(true);
        }
    }

    private sealed class OutputContext(ChannelWriter<IDataPacket> output) : IOutputSchemaAwareNodeContext
    {
        public string NodeId => "ble-notify";
        public PortDataSchema GetResolvedOutputSchema(string outputPortId) => PortDataSchema.TimeSeries1D;
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            output.WriteAsync(packet, cancellationToken);
    }
}

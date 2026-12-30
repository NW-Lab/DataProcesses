using System.Buffers;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

using DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;
using DataProcesses.Plugin.Abstractions;
using MQTTnet;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.MqttBroker;

public sealed class MqttBrokerBlockTests
{
    [Fact]
    public async Task Broker_RelaysMessagesAndEmitsJsonDebugData()
    {
        var port = GetFreePort();
        var node = new MqttBrokerNode(new MqttBrokerSettings(port, LocalOnly: true));
        var events = Channel.CreateUnbounded<JsonMessage>();
        await node.InitializeAsync(new OutputContext(events.Writer), CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        var run = node.StartAsync(cancellation.Token).AsTask();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var factory = new MqttClientFactory();
        using var publisher = factory.CreateMqttClient();
        using var subscriber = factory.CreateMqttClient();
        var received = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        subscriber.ApplicationMessageReceivedAsync += args =>
        {
            received.TrySetResult(Encoding.UTF8.GetString(args.ApplicationMessage.Payload.ToArray()));
            return Task.CompletedTask;
        };
        try
        {
            await subscriber.ConnectAsync(new MqttClientOptionsBuilder().WithTcpServer("127.0.0.1", port).WithClientId("subscriber").Build(), timeout.Token);
            await subscriber.SubscribeAsync(factory.CreateSubscribeOptionsBuilder()
                .WithTopicFilter(factory.CreateTopicFilterBuilder().WithTopic("test/sensor").Build()).Build(), timeout.Token);
            await publisher.ConnectAsync(new MqttClientOptionsBuilder().WithTcpServer("127.0.0.1", port).WithClientId("arduino").Build(), timeout.Token);
            await publisher.PublishAsync(new MqttApplicationMessageBuilder().WithTopic("test/sensor")
                .WithPayload("""{"value":12}""").Build(), timeout.Token);

            Assert.Equal("""{"value":12}""", await received.Task.WaitAsync(timeout.Token));
            var message = await events.Reader.ReadAsync(timeout.Token);
            Assert.Equal("test/sensor", message.Topic);
            Assert.Equal("arduino", message.Payload.GetProperty("clientId").GetString());
            Assert.Equal("""{"value":12}""", message.Payload.GetProperty("content").GetString());
            Assert.Equal("utf8", message.Payload.GetProperty("encoding").GetString());
            await publisher.PublishAsync(new MqttApplicationMessageBuilder().WithTopic("test/binary")
                .WithPayload(new byte[] { 0xff, 0x00 }).Build(), timeout.Token);
            var binary = await events.Reader.ReadAsync(timeout.Token);
            Assert.Equal("/wA=", binary.Payload.GetProperty("content").GetString());
            Assert.Equal("base64", binary.Payload.GetProperty("encoding").GetString());
        }
        finally
        {
            if (publisher.IsConnected) await publisher.DisconnectAsync();
            if (subscriber.IsConnected) await subscriber.DisconnectAsync();
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await run);
            await node.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public void Settings_DefaultToNetworkAccessAndValidatePort()
    {
        Assert.False(MqttBrokerSettings.FromJson("{}").LocalOnly);
        Assert.True(MqttBrokerSettings.FromJson("""{"localOnly":true}""").LocalOnly);
        Assert.Throws<ArgumentOutOfRangeException>(() => MqttBrokerSettings.FromJson("""{"port":0}"""));
    }

    [Fact]
    public async Task Broker_QueuesEarlyMessagesAndReleasesPort()
    {
        var port = GetFreePort();
        var node = new MqttBrokerNode(new MqttBrokerSettings(port));
        var events = Channel.CreateUnbounded<JsonMessage>();
        await node.InitializeAsync(new OutputContext(events.Writer), CancellationToken.None);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var publisher = new MqttClientFactory().CreateMqttClient();
        using var cancellation = new CancellationTokenSource();
        Task? run = null;
        try
        {
            await publisher.ConnectAsync(new MqttClientOptionsBuilder().WithTcpServer("127.0.0.1", port).Build(), timeout.Token);
            await publisher.PublishAsync(new MqttApplicationMessageBuilder().WithTopic("early").WithPayload("ready").Build(), timeout.Token);
            run = node.StartAsync(cancellation.Token).AsTask();
            var message = await events.Reader.ReadAsync(timeout.Token);
            Assert.Equal("early", message.Topic);
            Assert.Equal("ready", message.Payload.GetProperty("content").GetString());
        }
        finally
        {
            if (publisher.IsConnected) await publisher.DisconnectAsync();
            await cancellation.CancelAsync();
            if (run is not null) await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await run);
            await node.StopAsync(CancellationToken.None);
        }

        using var listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private sealed class OutputContext(ChannelWriter<JsonMessage> output) : INodeContext
    {
        public string NodeId => "broker";
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            output.WriteAsync(Assert.IsType<JsonMessage>(packet), cancellationToken);
    }
}

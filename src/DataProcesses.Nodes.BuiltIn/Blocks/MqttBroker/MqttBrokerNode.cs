using System.Buffers;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;

using DataProcesses.Plugin.Abstractions;
using MQTTnet.Server;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;

public sealed class MqttBrokerNode : INode
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly MqttBrokerSettings settings;
    private readonly Channel<JsonMessage> messages = Channel.CreateBounded<JsonMessage>(256);
    private INodeContext? context;
    private MqttServer? server;
    private int stopping;

    public MqttBrokerNode(MqttBrokerSettings settings)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        settings.Validate();
    }

    public NodeDefinition Definition => MqttBrokerBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        this.context = context;
        var factory = new MqttServerFactory();
        var options = factory.CreateServerOptionsBuilder()
            .WithDefaultEndpoint()
            .WithDefaultEndpointPort(settings.Port)
            .WithDefaultEndpointBoundIPAddress(settings.LocalOnly ? IPAddress.Loopback : IPAddress.Any)
            .WithDefaultEndpointBoundIPV6Address(settings.LocalOnly ? IPAddress.IPv6Loopback : IPAddress.IPv6Any)
            .Build();
        var instance = factory.CreateMqttServer(options);
        instance.InterceptingPublishAsync += OnPublishAsync;
        try
        {
            await instance.StartAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            server = instance;
        }
        catch
        {
            instance.Dispose();
            throw;
        }
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("MqttBroker does not define input ports.");

    public async ValueTask StartAsync(CancellationToken cancellationToken)
    {
        var current = context ?? throw new InvalidOperationException("MqttBroker must be initialized before starting.");
        await foreach (var message in messages.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
        {
            await current.EmitAsync(MqttBrokerBlock.OutputPortId, message, cancellationToken).ConfigureAwait(false);
        }
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Exchange(ref stopping, 1);
        messages.Writer.TryComplete();
        if (server is not null)
        {
            await server.StopAsync().ConfigureAwait(false);
            server.Dispose();
            server = null;
        }
    }

    private async Task OnPublishAsync(InterceptingPublishEventArgs args)
    {
        var bytes = args.ApplicationMessage.Payload.ToArray();
        string content;
        string encoding;
        try
        {
            content = StrictUtf8.GetString(bytes);
            encoding = "utf8";
        }
        catch (DecoderFallbackException)
        {
            content = Convert.ToBase64String(bytes);
            encoding = "base64";
        }

        var payload = JsonSerializer.SerializeToElement(new
        {
            clientId = args.ClientId,
            content,
            encoding,
            qos = (int)args.ApplicationMessage.QualityOfServiceLevel,
            retain = args.ApplicationMessage.Retain,
        });
        var message = new JsonMessage(args.ApplicationMessage.Topic, payload, DateTimeOffset.UtcNow);
        try
        {
            await messages.Writer.WriteAsync(message, args.CancellationToken).ConfigureAwait(false);
        }
        catch (ChannelClosedException) when (Volatile.Read(ref stopping) != 0)
        {
        }
    }
}

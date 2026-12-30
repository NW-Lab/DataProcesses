using System.Text.Json;
using System.Threading.Channels;

using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;

public sealed class BleNotifyNode : INode
{
    private readonly BleNotifySettings settings;
    private readonly Func<BleInputNode> createReceiver;
    private readonly Channel<Command> commands = Channel.CreateBounded<Command>(32);
    private IOutputSchemaAwareNodeContext? context;

    public BleNotifyNode(BleNotifySettings settings)
        : this(settings, () => new BleInputNode(settings.Ble))
    {
    }

    internal BleNotifyNode(BleNotifySettings settings, Func<BleInputNode> createReceiver)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        ArgumentNullException.ThrowIfNull(settings.Ble);
        this.createReceiver = createReceiver ?? throw new ArgumentNullException(nameof(createReceiver));
    }

    public NodeDefinition Definition => BleNotifyBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.context = context as IOutputSchemaAwareNodeContext
            ?? throw new InvalidOperationException("BleNotify requires a context that resolves connected output schemas.");
        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        if (context is null)
        {
            throw new InvalidOperationException("BleNotify must be initialized before receiving commands.");
        }

        if (inputPortId != BleNotifyBlock.ControlPortId || packet is not JsonMessage message
            || message.Payload.ValueKind != JsonValueKind.Object
            || !message.Payload.TryGetProperty("command", out var value)
            || value.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException("BleNotify requires a JSON Message payload containing command Start or Stop.", nameof(packet));
        }

        var text = value.GetString();
        var start = string.Equals(text, "Start", StringComparison.OrdinalIgnoreCase);
        if (!start && !string.Equals(text, "Stop", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("BleNotify command must be Start or Stop.", nameof(packet));
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await commands.Writer.WriteAsync(new Command(start, completion), cancellationToken).ConfigureAwait(false);
        await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask StartAsync(CancellationToken cancellationToken)
    {
        var current = context ?? throw new InvalidOperationException("BleNotify must be initialized before starting.");
        cancellationToken.ThrowIfCancellationRequested();
        CancellationTokenSource? receiverCancellation = null;
        Task? receiver = null;
        Task<Command>? pending = null;
        try
        {
            if (settings.StartOnFlowStart)
            {
                receiverCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                receiver = RunReceiverAsync(current, receiverCancellation.Token);
            }

            while (true)
            {
                pending ??= commands.Reader.ReadAsync(cancellationToken).AsTask();
                if (receiver is not null && await Task.WhenAny(pending, receiver).ConfigureAwait(false) == receiver)
                {
                    await receiver.ConfigureAwait(false);
                    receiverCancellation!.Dispose();
                    receiverCancellation = null;
                    receiver = null;
                    continue;
                }

                var command = await pending.ConfigureAwait(false);
                pending = null;
                try
                {
                    if (command.Start && receiver is null)
                    {
                        receiverCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                        receiver = RunReceiverAsync(current, receiverCancellation.Token);
                    }
                    else if (!command.Start && receiver is not null)
                    {
                        await receiverCancellation!.CancelAsync().ConfigureAwait(false);
                        try
                        {
                            await receiver.ConfigureAwait(false);
                        }
                        catch (OperationCanceledException) when (receiverCancellation.IsCancellationRequested)
                        {
                        }
                        receiverCancellation.Dispose();
                        receiverCancellation = null;
                        receiver = null;
                    }

                    command.Completion.TrySetResult();
                }
                catch (Exception exception)
                {
                    command.Completion.TrySetException(exception);
                    throw;
                }
            }
        }
        finally
        {
            commands.Writer.TryComplete();
            var stopped = new InvalidOperationException("BleNotify stopped before processing the command.");
            if (pending is { IsCompletedSuccessfully: true })
            {
                pending.Result.Completion.TrySetException(stopped);
            }
            while (commands.Reader.TryRead(out var queued))
            {
                queued.Completion.TrySetException(stopped);
            }

            if (receiverCancellation is not null)
            {
                await receiverCancellation.CancelAsync().ConfigureAwait(false);
                if (receiver is not null)
                {
                    try
                    {
                        await receiver.ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (receiverCancellation.IsCancellationRequested)
                    {
                    }
                }
                receiverCancellation.Dispose();
            }
        }
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    private async Task RunReceiverAsync(IOutputSchemaAwareNodeContext nodeContext, CancellationToken cancellationToken)
    {
        var receiver = createReceiver();
        await receiver.InitializeAsync(new ReceiverContext(nodeContext), cancellationToken).ConfigureAwait(false);
        try
        {
            await receiver.StartAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            await receiver.StopAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    private sealed record Command(bool Start, TaskCompletionSource Completion);

    private sealed class ReceiverContext(IOutputSchemaAwareNodeContext inner) : IOutputSchemaAwareNodeContext
    {
        public string NodeId => inner.NodeId;
        public PortDataSchema GetResolvedOutputSchema(string outputPortId) =>
            inner.GetResolvedOutputSchema(BleNotifyBlock.DataPortId);
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            inner.EmitAsync(BleNotifyBlock.DataPortId, packet, cancellationToken);
    }
}

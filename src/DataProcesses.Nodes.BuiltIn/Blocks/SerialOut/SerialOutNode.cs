using DataProcesses.Nodes.BuiltIn.SerialConnections;
using DataProcesses.Nodes.BuiltIn.TransportFormatting;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;

public sealed class SerialOutNode : INode
{
    private readonly SerialOutSettings settings;
    private readonly SerialConnectionPool connections;
    private readonly SemaphoreSlim packetGate = new(1, 1);
    private SerialConnectionPool.Lease? lease;
    private LinePacketFormatter? formatter;

    public SerialOutNode(SerialOutSettings settings) : this(settings, new SerialConnectionPool()) { }

    internal SerialOutNode(SerialOutSettings settings, SerialConnectionPool connections)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.connections = connections ?? throw new ArgumentNullException(nameof(connections));
        settings.Validate();
    }

    public NodeDefinition Definition => SerialOutBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        lease = await connections.AcquireAsync(settings.ComPortName, settings.BaudRate, false, cancellationToken).ConfigureAwait(false);
        formatter = new LinePacketFormatter(settings.TimeMode == "relative");
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        await packetGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var current = lease ?? throw new InvalidOperationException("SerialOut must be initialized before receiving packets.");
            var output = inputPortId switch
            {
                SerialOutBlock.DataPortId when packet is FastStreamFrame frame => formatter!.FormatSamples(frame, cancellationToken),
                SerialOutBlock.DataPortId when packet is NumericVectorFrame vector => LinePacketFormatter.FormatVector(vector),
                SerialOutBlock.DataPortId when packet is NumericMatrixFrame matrix => LinePacketFormatter.FormatMatrix(matrix),
                SerialOutBlock.MessagePortId when packet is JsonMessage message => LinePacketFormatter.FormatMessage(message),
                SerialOutBlock.DataPortId or SerialOutBlock.MessagePortId => throw new ArgumentException("SerialOut received an incompatible packet.", nameof(packet)),
                _ => throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId)),
            };
            if (output.Length > 0)
            {
                await current.WriteAsync(output, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            packetGate.Release();
        }
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (lease is not null)
        {
            await lease.DisposeAsync().ConfigureAwait(false);
            lease = null;
        }
    }
}

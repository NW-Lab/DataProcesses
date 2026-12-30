using System.Text;
using DataProcesses.Nodes.BuiltIn.TransportFormatting;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleOut;

public sealed class BleOutNode : INode
{
    private const int ChunkSize = 20;
    private readonly BleOutSettings settings;
    private readonly Func<BleOutSettings, CancellationToken, ValueTask<IBleOutConnection>> connect;
    private readonly SemaphoreSlim gate = new(1, 1);
    private IBleOutConnection? connection;
    private LinePacketFormatter? formatter;

    public BleOutNode(BleOutSettings settings) : this(settings, BleOutConnection.ConnectAsync) { }

    internal BleOutNode(BleOutSettings settings, Func<BleOutSettings, CancellationToken, ValueTask<IBleOutConnection>> connect)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.connect = connect ?? throw new ArgumentNullException(nameof(connect));
        settings.Validate();
    }

    public NodeDefinition Definition => BleOutBlock.Definition;

    public async ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        connection = await connect(settings, cancellationToken).ConfigureAwait(false);
        formatter = new LinePacketFormatter(settings.TimeMode == "relative");
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var current = connection ?? throw new InvalidOperationException("BleOut must be initialized before receiving packets.");
            var output = inputPortId switch
            {
                BleOutBlock.DataPortId when packet is FastStreamFrame frame => formatter!.FormatSamples(frame, cancellationToken),
                BleOutBlock.DataPortId when packet is NumericVectorFrame vector => LinePacketFormatter.FormatVector(vector),
                BleOutBlock.DataPortId when packet is NumericMatrixFrame matrix => LinePacketFormatter.FormatMatrix(matrix),
                BleOutBlock.MessagePortId when packet is JsonMessage message => LinePacketFormatter.FormatMessage(message),
                BleOutBlock.DataPortId or BleOutBlock.MessagePortId => throw new ArgumentException("BleOut received an incompatible packet.", nameof(packet)),
                _ => throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId)),
            };
            var bytes = Encoding.UTF8.GetBytes(output);
            for (var offset = 0; offset < bytes.Length; offset += ChunkSize)
            {
                await current.WriteAsync(bytes.AsMemory(offset, Math.Min(ChunkSize, bytes.Length - offset)), cancellationToken)
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public async ValueTask StopAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (connection is not null)
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                connection = null;
            }
        }
        finally
        {
            gate.Release();
        }
    }
}

using System.Text;
using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.BleOut;

public sealed class BleOutBlockTests
{
    [Fact]
    public void Definition_HasIconAndTypedInputPorts()
    {
        Assert.EndsWith("icon.png", BleOutBlock.Definition.IconPath);
        Assert.All(BleOutBlock.Definition.Ports, port => Assert.False(string.IsNullOrWhiteSpace(port.Description)));
        var data = BleOutBlock.Definition.Ports.Single(port => port.Id == BleOutBlock.DataPortId);
        Assert.Equal(PortDirection.Input, data.Direction);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D,
            PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D], data.SupportedDataSchemas);
        Assert.Equal(PortDataSchema.JsonEnvelope,
            BleOutBlock.Definition.Ports.Single(port => port.Id == BleOutBlock.MessagePortId).DataSchema);
    }

    [Fact]
    public async Task WritesCsvAndJsonInOrderedChunksAndDisposesConnection()
    {
        var connection = new FakeConnection();
        var node = new BleOutNode(BleOutSettings.Default, (_, _) => ValueTask.FromResult<IBleOutConnection>(connection));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var frame = new FastStreamFrame(1_000_000_000, 500_000, ["a", "b"],
            [new double[] { 1, 2 }, new double[] { 3, 4 }], 0);
        await node.OnPacketAsync(BleOutBlock.DataPortId, frame, CancellationToken.None);
        Assert.Equal("0,1,3\n0.5,2,4\n", connection.Text);
        connection.Chunks.Clear();
        await node.OnPacketAsync(BleOutBlock.DataPortId,
            new NumericMatrixFrame("m", 2, 2, new double[] { 1, 2, 3, 4 }, 0), CancellationToken.None);
        Assert.Equal("[[1,2],[3,4]]\n", connection.Text);
        connection.Chunks.Clear();
        using var payload = JsonDocument.Parse("""{"value":"long enough to require multiple chunks"}""");
        await node.OnPacketAsync(BleOutBlock.MessagePortId,
            new JsonMessage("sensor", payload.RootElement, DateTimeOffset.UnixEpoch, "id"), CancellationToken.None);
        Assert.True(connection.Chunks.Count > 1);
        Assert.All(connection.Chunks, chunk => Assert.InRange(chunk.Length, 1, 20));
        using var parsed = JsonDocument.Parse(connection.Text);
        Assert.Equal("sensor", parsed.RootElement.GetProperty("topic").GetString());
        Assert.Equal("id", parsed.RootElement.GetProperty("correlationId").GetString());
        await node.StopAsync(CancellationToken.None);
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task WriteFailureAndCancellationArePropagated()
    {
        var connection = new FakeConnection { Fail = true };
        var node = new BleOutNode(BleOutSettings.Default, (_, _) => ValueTask.FromResult<IBleOutConnection>(connection));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var packet = new NumericVectorFrame("v", new double[] { 1 }, 0);
        await Assert.ThrowsAsync<IOException>(async () => await node.OnPacketAsync(BleOutBlock.DataPortId, packet, CancellationToken.None));
        using var canceled = new CancellationTokenSource();
        await canceled.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await node.OnPacketAsync(BleOutBlock.DataPortId, packet, canceled.Token));
        await node.StopAsync(CancellationToken.None);
        Assert.True(connection.Disposed);
    }

    [Fact]
    public async Task EmptyFramesDoNotWriteAndInvalidSamplesAreRejected()
    {
        var connection = new FakeConnection();
        var node = new BleOutNode(BleOutSettings.Default, (_, _) => ValueTask.FromResult<IBleOutConnection>(connection));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var empty = new FastStreamFrame(0, 1_000_000, ["a"], [Array.Empty<double>()], 0);
        await node.OnPacketAsync(BleOutBlock.DataPortId, empty, CancellationToken.None);
        Assert.Empty(connection.Chunks);
        var invalid = new FastStreamFrame(0, 1_000_000, ["a"], [new double[] { double.NaN }], 1);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(BleOutBlock.DataPortId, invalid, CancellationToken.None));
        Assert.Empty(connection.Chunks);
        await node.StopAsync(CancellationToken.None);
        await node.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void Settings_ValidateUuidsAndTimeMode()
    {
        Assert.Equal(BleOutSettings.NordicUartRxCharacteristicUuid, BleOutSettings.FromJson("{}").WriteCharacteristicUuid);
        Assert.Throws<ArgumentException>(() => BleOutSettings.FromJson("""{"writeCharacteristicUuid":"bad"}"""));
        Assert.Throws<ArgumentException>(() => BleOutSettings.FromJson("""{"timeMode":"utc"}"""));
    }

    private sealed class FakeConnection : IBleOutConnection
    {
        public List<byte[]> Chunks { get; } = [];
        public bool Disposed { get; private set; }
        public bool Fail { get; init; }
        public string Text => Encoding.UTF8.GetString(Chunks.SelectMany(static chunk => chunk).ToArray());
        public ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Fail) throw new IOException("Synthetic BLE write failure.");
            Chunks.Add(bytes.ToArray());
            return ValueTask.CompletedTask;
        }
        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }
}

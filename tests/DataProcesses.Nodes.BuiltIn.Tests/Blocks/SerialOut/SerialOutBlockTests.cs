using System.Collections.Concurrent;
using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;
using DataProcesses.Nodes.BuiltIn.SerialConnections;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.SerialOut;

public sealed class SerialOutBlockTests
{
    [Fact]
    public void Definition_ExcludesImagesAndAcceptsNumericAndJson()
    {
        var data = SerialOutBlock.Definition.Ports.Single(port => port.Id == SerialOutBlock.DataPortId);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D,
            PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D], data.SupportedDataSchemas);
        Assert.Equal(PortDataKind.JsonMessage,
            SerialOutBlock.Definition.Ports.Single(port => port.Id == SerialOutBlock.MessagePortId).DataKind);
        Assert.All(SerialOutBlock.Definition.Ports, port => Assert.False(string.IsNullOrWhiteSpace(port.Description)));
    }

    [Theory]
    [InlineData("relative", "0,1,3\n0.5,2,4\n2,5,6\n")]
    [InlineData("none", "1,3\n2,4\n5,6\n")]
    public async Task WritesTimeSeriesAsCsv(string mode, string expected)
    {
        using var transport = new FakeTransport();
        var pool = new SerialConnectionPool((_, _) => transport);
        var node = new SerialOutNode(new SerialOutSettings(TimeMode: mode), pool);
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        try
        {
            await node.OnPacketAsync(SerialOutBlock.DataPortId,
                new FastStreamFrame(1_000_000_000, 500_000, ["a", "b"], [new double[] { 1, 2 }, new double[] { 3, 4 }], 0), CancellationToken.None);
            await node.OnPacketAsync(SerialOutBlock.DataPortId,
                new FastStreamFrame(1_002_000_000, 500_000, ["a", "b"], [new double[] { 5 }, new double[] { 6 }], 1), CancellationToken.None);
            Assert.Equal(expected, string.Concat(transport.Writes));
        }
        finally
        {
            await node.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task WritesArraysAndCompleteEnvelopeAsJsonLines()
    {
        using var transport = new FakeTransport();
        var node = new SerialOutNode(SerialOutSettings.Default, new SerialConnectionPool((_, _) => transport));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        try
        {
            await node.OnPacketAsync(SerialOutBlock.DataPortId, new NumericVectorFrame("v", new double[] { 1, 2 }, 0), CancellationToken.None);
            await node.OnPacketAsync(SerialOutBlock.DataPortId, new NumericMatrixFrame("m", 2, 2, new double[] { 1, 2, 3, 4 }, 0), CancellationToken.None);
            using var json = JsonDocument.Parse("""{"value":12}""");
            await node.OnPacketAsync(SerialOutBlock.MessagePortId,
                new JsonMessage("sensor", json.RootElement, DateTimeOffset.UnixEpoch, "id"), CancellationToken.None);
            Assert.Equal("[1,2]\n", transport.Writes[0]);
            Assert.Equal("[[1,2],[3,4]]\n", transport.Writes[1]);
            using var envelope = JsonDocument.Parse(transport.Writes[2]);
            Assert.Equal("sensor", envelope.RootElement.GetProperty("topic").GetString());
            Assert.Equal(12, envelope.RootElement.GetProperty("payload").GetProperty("value").GetInt32());
            Assert.Equal(DateTimeOffset.UnixEpoch, envelope.RootElement.GetProperty("timestamp").GetDateTimeOffset());
            Assert.Equal("id", envelope.RootElement.GetProperty("correlationId").GetString());
        }
        finally
        {
            await node.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task SharedPortBroadcastsAndRejectsMismatchedBaud()
    {
        using var transport = new FakeTransport();
        var opens = 0;
        var pool = new SerialConnectionPool((_, _) => { opens++; return transport; });
        var first = new SerialInputNode(SerialInputSettings.Default, pool);
        var second = new SerialInputNode(SerialInputSettings.Default, pool);
        var output = new SerialOutNode(SerialOutSettings.Default, pool);
        var firstContext = new RecordingNodeContext();
        var secondContext = new RecordingNodeContext();
        await first.InitializeAsync(firstContext, CancellationToken.None);
        await second.InitializeAsync(secondContext, CancellationToken.None);
        await output.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var mismatch = new SerialOutNode(SerialOutSettings.Default with { BaudRate = 9600 }, pool);
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await mismatch.InitializeAsync(new RecordingNodeContext(), CancellationToken.None));

        using var cancellation = new CancellationTokenSource();
        var firstTask = first.StartAsync(cancellation.Token).AsTask();
        var secondTask = second.StartAsync(cancellation.Token).AsTask();
        try
        {
            transport.Lines.Add("0,1,2");
            await WaitUntilAsync(() => firstContext.EmittedPackets.Count == 1 && secondContext.EmittedPackets.Count == 1);
            await output.OnPacketAsync(SerialOutBlock.DataPortId,
                new NumericVectorFrame("v", new double[] { 8 }, 0), CancellationToken.None);
            Assert.Equal("[8]\n", Assert.Single(transport.Writes));
            Assert.Equal(1, opens);
        }
        finally
        {
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await firstTask);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await secondTask);
            await first.StopAsync(CancellationToken.None);
            await second.StopAsync(CancellationToken.None);
            Assert.False(transport.IsDisposed);
            await output.StopAsync(CancellationToken.None);
        }
        Assert.True(transport.IsDisposed);
    }

    [Fact]
    public void Settings_RejectInvalidOptions()
    {
        Assert.Throws<ArgumentException>(() => SerialOutSettings.FromJson("""{"timeMode":"utc"}"""));
        Assert.Throws<ArgumentOutOfRangeException>(() => SerialOutSettings.FromJson("""{"baudRate":0}"""));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private sealed class FakeTransport : ISerialTransport
    {
        public BlockingCollection<string> Lines { get; } = new();
        public List<string> Writes { get; } = [];
        public bool IsDisposed { get; private set; }
        public string? ReadLine() => Lines.TryTake(out var line, 20) ? line : null;
        public void Write(string text) => Writes.Add(text);
        public void Dispose() => IsDisposed = true;
    }
}

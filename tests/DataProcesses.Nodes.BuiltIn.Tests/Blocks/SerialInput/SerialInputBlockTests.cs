using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.SerialInput;

public sealed class SerialInputBlockTests
{
    [Fact]
    public void Definition_ExposesOneSelectableOutput()
    {
        var port = Assert.Single(SerialInputBlock.Definition.Ports);
        Assert.Equal(SerialInputBlock.DataPortId, port.Id);
        Assert.Equal(PortDirection.Output, port.Direction);
        Assert.Equal([PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D], port.SupportedDataSchemas);
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, "0,1,2", typeof(FastStreamFrame))]
    [InlineData(PortDataSchema.NumericVector1D, "0,1,2,3", typeof(NumericVectorFrame))]
    public async Task StartAsync_UsesConfiguredFormat(PortDataSchema format, string row, Type expected)
    {
        var context = new RecordingNodeContext { ResolvedOutputSchema = format };
        var node = new SerialInputNode(new SerialInputSettings(SerialInputTSSettings.Default, format),
            () => DateTimeOffset.UnixEpoch, _ => Lines(row));
        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
        var emitted = Assert.Single(context.EmittedPackets);
        Assert.Equal(SerialInputBlock.DataPortId, emitted.OutputPortId);
        Assert.Equal(expected, emitted.Packet.GetType());
        if (emitted.Packet is NumericVectorFrame vector)
        {
            Assert.Equal(new double[] { 1, 2, 3 }, vector.Values.ToArray());
        }
    }

    [Fact]
    public async Task InitializeAsync_RejectsConflictingConnection()
    {
        var node = new SerialInputNode(SerialInputSettings.Default);
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await node.InitializeAsync(new RecordingNodeContext { ResolvedOutputSchema = PortDataSchema.NumericVector1D }, CancellationToken.None));
    }

    [Fact]
    public async Task StartAsync_ReportsMalformedInput()
    {
        var node = new SerialInputNode(SerialInputSettings.Default, lineSource: _ => Lines("0,1"));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        await Assert.ThrowsAsync<InvalidDataException>(async () => await node.StartAsync(CancellationToken.None));
    }

    [Fact]
    public async Task StartAsync_HonorsCancellation()
    {
        var node = new SerialInputNode(SerialInputSettings.Default, lineSource: _ => Lines("0,1,2"));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await node.StartAsync(cancellation.Token));
    }

    [Fact]
    public async Task StartAsync_DoesNotBlockCallerDuringSerialRead()
    {
        using var release = new ManualResetEventSlim();
        using var entered = new ManualResetEventSlim();
        var node = new SerialInputNode(SerialInputSettings.Default,
            lineSource: _ => BlockingLines(entered, release));
        await node.InitializeAsync(new RecordingNodeContext(), CancellationToken.None);
        var invocation = Task.Factory.StartNew(() => node.StartAsync(CancellationToken.None).AsTask(),
            CancellationToken.None, TaskCreationOptions.None, TaskScheduler.Default);
        try
        {
            Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
            var task = await invocation.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.False(task.IsCompleted);
        }
        finally
        {
            release.Set();
            await await invocation;
        }
    }

    [Fact]
    public void Settings_RejectUnknownFormat()
    {
        Assert.Throws<ArgumentException>(() => SerialInputSettings.FromJson("{\"outputFormat\":\"FS\"}"));
        Assert.Equal(PortDataSchema.NumericVector1D, SerialInputSettings.FromJson("{\"outputFormat\":\"Vector\"}").Format);
    }

    private static async IAsyncEnumerable<string> Lines(string line)
    {
        yield return line;
        await Task.Yield();
    }

    private static async IAsyncEnumerable<string> BlockingLines(ManualResetEventSlim entered, ManualResetEventSlim release)
    {
        entered.Set();
        release.Wait();
        yield return "0,1,2";
        await Task.Yield();
    }
}

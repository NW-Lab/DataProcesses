using System.Text.Json;
using System.Diagnostics;

using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Plugin.Abstractions;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.TextOutput;

public sealed class TextOutputBlockTests(ITestOutputHelper output)
{
    [Fact]
    public async Task VectorPreview_MeasuresBoundedSnapshotCost()
    {
        var settings = TextOutputSettings.Default;
        using var state = new TextOutputSessionState(settings, false);
        var node = new TextOutputNode(settings);
        await node.InitializeAsync(new SessionContext(state), CancellationToken.None);
        var vector = new NumericVectorFrame("synthetic", new double[8192], 1);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, vector, CancellationToken.None);
        var allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        var stopwatch = Stopwatch.StartNew();
        for (var index = 0; index < 10; index++)
        {
            await node.OnPacketAsync(TextOutputBlock.InputPortId, vector, CancellationToken.None);
        }

        stopwatch.Stop();
        var allocated = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
        output.WriteLine($"10 8192-value vectors: {stopwatch.Elapsed.TotalMilliseconds:F2} ms, {allocated} process-wide allocated bytes.");
        var snapshot = Assert.IsType<NumericVectorFrame>(state.DashboardSnapshot?.Packet);
        Assert.Equal(1024, snapshot.Length);
        Assert.True(state.DashboardSnapshot!.IsTruncated);
    }

    [Fact]
    public async Task FrameLimitAndPayloadRestart_PersistAcrossExecutionSteps()
    {
        var context = new SessionContext(new TextOutputSessionState(new TextOutputSettings(MaxFrames: 2), false));
        var settings = new TextOutputSettings(MaxFrames: 2);

        await SendFrameAsync(context, settings, 1);
        await SendFrameAsync(context, settings, 2);
        await SendFrameAsync(context, settings, 3);
        Assert.Contains("sequence=2", context.State.LatestText);

        var node = new TextOutputNode(settings);
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.PayloadInputPortId, Message(new { command = "Start" }), CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(4), CancellationToken.None);
        Assert.Contains("sequence=4", context.State.LatestText);
        await node.OnPacketAsync(TextOutputBlock.PayloadInputPortId, Message(new { command = "Stop" }), CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(5), CancellationToken.None);
        Assert.Contains("sequence=4", context.State.LatestText);
        context.State.Dispose();
    }

    [Fact]
    public async Task DurationLimit_UsesElapsedSessionTime()
    {
        var clock = new TestClock();
        var settings = new TextOutputSettings(DurationSeconds: 2);
        var context = new SessionContext(new TextOutputSessionState(settings, false, clock));
        await SendFrameAsync(context, settings, 1);
        clock.Advance(TimeSpan.FromSeconds(2));
        await SendFrameAsync(context, settings, 2);

        Assert.Contains("sequence=1", context.State.LatestText);
        context.State.Dispose();
    }

    [Fact]
    public async Task Preview_IsBoundedAndInvalidPayloadIsRejected()
    {
        var context = new SessionContext(new TextOutputSessionState(TextOutputSettings.Default, false));
        var node = new TextOutputNode(TextOutputSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, new NumericVectorFrame("large", new double[2000], 1), CancellationToken.None);
        Assert.EndsWith("...", context.State.LatestText);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(TextOutputBlock.PayloadInputPortId, Message(new { maxFrames = "bad" }), CancellationToken.None));
        context.State.Dispose();
    }

    [Fact]
    public async Task Snapshot_KeepsLatestSampleOfTruncatedTimeSeries()
    {
        var context = new SessionContext(new TextOutputSessionState(TextOutputSettings.Default, false));
        var node = new TextOutputNode(TextOutputSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        var first = Enumerable.Range(0, 600).Select(static value => (double)value).ToArray();
        await node.OnPacketAsync(TextOutputBlock.InputPortId,
            new FastStreamFrame(0, 1_000_000, ["a", "b"], [first.AsMemory(), Array.Empty<double>().AsMemory()], 1),
            CancellationToken.None);

        var snapshot = Assert.Single(context.State.GetSnapshotsAfter(0));
        Assert.True(snapshot.IsTruncated);
        Assert.Equal(599, snapshot.LatestSamples[0]);
        Assert.True(double.IsNaN(snapshot.LatestSamples[1]));
        context.State.Dispose();
    }

    [Fact]
    public async Task LoweringFrameLimit_DoesNotEmitAnExtraFrame()
    {
        var context = new SessionContext(new TextOutputSessionState(TextOutputSettings.Default, false));
        var node = new TextOutputNode(TextOutputSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(1), CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.PayloadInputPortId, Message(new { maxFrames = 1 }), CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(2), CancellationToken.None);

        Assert.Contains("sequence=1", context.State.LatestText);
        context.State.Dispose();
    }

    [Fact]
    public async Task InspectorChange_DoesNotDiscardUnrelatedPayloadSettings()
    {
        var context = new SessionContext(new TextOutputSessionState(TextOutputSettings.Default, false));
        var first = new TextOutputNode(TextOutputSettings.Default);
        await first.InitializeAsync(context, CancellationToken.None);
        await first.OnPacketAsync(TextOutputBlock.InputPortId, Vector(1), CancellationToken.None);
        await first.OnPacketAsync(TextOutputBlock.PayloadInputPortId, Message(new { maxFrames = 2 }), CancellationToken.None);
        var next = new TextOutputNode(new TextOutputSettings(DurationSeconds: 30));
        await next.InitializeAsync(context, CancellationToken.None);
        await next.OnPacketAsync(TextOutputBlock.InputPortId, Vector(2), CancellationToken.None);
        await next.OnPacketAsync(TextOutputBlock.InputPortId, Vector(3), CancellationToken.None);

        Assert.Contains("sequence=2", context.State.LatestText);
        context.State.Dispose();
    }

    [Fact]
    public async Task DisplayBuffer_RetainsRecentFramesAndReportsRevisionGaps()
    {
        using var state = new TextOutputSessionState(TextOutputSettings.Default, false);
        var node = new TextOutputNode(TextOutputSettings.Default);
        await node.InitializeAsync(new SessionContext(state), CancellationToken.None);
        for (var index = 0; index < 65; index++)
        {
            await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(index), CancellationToken.None);
        }

        var snapshots = state.GetSnapshotsAfter(0);
        Assert.Equal(64, snapshots.Count);
        Assert.Equal(2, snapshots[0].Revision);
        Assert.Equal(65, snapshots[^1].Revision);
    }

    [Fact]
    public async Task FixedRateInput_RejectsMissingSampleRate()
    {
        var state = new TextOutputSessionState(TextOutputSettings.Default, false);
        var context = new FixedRateContext(state);
        var node = new TextOutputNode(TextOutputSettings.Default);
        await node.InitializeAsync(context, CancellationToken.None);
        var frame = new FastStreamFrame(0, 1, ["signal"], [new double[] { 1 }], 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(TextOutputBlock.InputPortId, frame, "source", "out", null, CancellationToken.None));

        state.Dispose();
    }

    private static async Task SendFrameAsync(SessionContext context, TextOutputSettings settings, int sequence)
    {
        var node = new TextOutputNode(settings);
        await node.InitializeAsync(context, CancellationToken.None);
        await node.StartAsync(CancellationToken.None);
        await node.OnPacketAsync(TextOutputBlock.InputPortId, Vector(sequence), CancellationToken.None);
        await node.StopAsync(CancellationToken.None);
    }

    private static NumericVectorFrame Vector(int sequence) => new("synthetic", new double[] { sequence }, sequence);

    private static JsonMessage Message<T>(T payload) => new("test", JsonSerializer.SerializeToElement(payload), DateTimeOffset.UnixEpoch);

    private sealed class SessionContext(TextOutputSessionState state) : IFlowSessionNodeContext
    {
        public string NodeId => "text";
        public TextOutputSessionState State => state;
        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class => Assert.IsType<T>(state);
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class TestClock : TimeProvider
    {
        private long timestamp;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => timestamp;
        public void Advance(TimeSpan duration) => timestamp += duration.Ticks;
    }

    private sealed class FixedRateContext(TextOutputSessionState state) : IFlowSessionNodeContext, IInputSchemaAwareNodeContext
    {
        public string NodeId => "text";
        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class => Assert.IsType<T>(state);
        public PortDataSchema GetResolvedInputSchema(string inputPortId, string sourceNodeId, string sourcePortId) =>
            PortDataSchema.FixedRateTimeSeries1D;
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
}

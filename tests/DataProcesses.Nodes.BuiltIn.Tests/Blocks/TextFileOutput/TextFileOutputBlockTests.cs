using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Plugin.Abstractions;
using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.TextFileOutput;

public sealed class TextFileOutputBlockTests
{
    [Fact]
    public async Task ManualStart_RequiresPathOnlyWhenFrameIsWritten()
    {
        var settings = new TextOutputSettings(StartOnFlowStart: false);
        using var state = new TextOutputSessionState(settings, true);
        var node = new TextFileOutputNode(settings);
        await node.InitializeAsync(new SessionContext(state), CancellationToken.None);
        var vector = new NumericVectorFrame("test", new double[] { 1 }, 1);
        await node.OnPacketAsync(TextFileOutputBlock.InputPortId, vector, CancellationToken.None);
        var start = new JsonMessage("test", JsonSerializer.SerializeToElement(new { command = "Start" }), DateTimeOffset.UnixEpoch);
        await node.OnPacketAsync(TextFileOutputBlock.PayloadInputPortId, start, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(TextFileOutputBlock.InputPortId, vector, CancellationToken.None));
    }

    [Theory]
    [InlineData("Append", true)]
    [InlineData("New", false)]
    public async Task Output_WritesCompleteVectorsAndRespectsWriteModeAcrossSteps(string mode, bool retainsExisting)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-text-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(path, "existing\n");
            var settings = new TextOutputSettings(FilePath: path, WriteMode: mode);
            using var state = new TextOutputSessionState(settings, true);
            var context = new SessionContext(state);
            for (var index = 1; index <= 2; index++)
            {
                var node = new TextFileOutputNode(settings);
                await node.InitializeAsync(context, CancellationToken.None);
                await node.StartAsync(CancellationToken.None);
                await node.OnPacketAsync(TextFileOutputBlock.InputPortId,
                    new NumericVectorFrame("test", new double[] { index, index + 10 }, index), CancellationToken.None);
                await node.StopAsync(CancellationToken.None);
            }

            var text = await File.ReadAllTextAsync(path);
            Assert.Equal(retainsExisting, text.Contains("existing", StringComparison.Ordinal));
            Assert.Contains("sequence=1", text);
            Assert.Contains("sequence=2", text);
            Assert.Contains("11", text);
            Assert.Contains("12", text);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    private sealed class SessionContext(TextOutputSessionState state) : IFlowSessionNodeContext
    {
        public string NodeId => "file";
        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class => Assert.IsType<T>(state);
        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }
}

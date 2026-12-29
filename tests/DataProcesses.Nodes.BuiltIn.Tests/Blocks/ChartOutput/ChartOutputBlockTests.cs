using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Plugin.Abstractions;
using System.Diagnostics;
using Xunit.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.ChartOutput;

public sealed class ChartOutputBlockTests(ITestOutputHelper output)
{
    [Fact]
    public void Definition_SupportsSixteenTsInputsAndOneFsInput()
    {
        Assert.Equal(16, ChartOutputBlock.Definition.Ports.Count);
        Assert.Contains(PortDataSchema.FixedRateTimeSeries1D, ChartOutputBlock.Definition.Ports[0].SupportedDataSchemas!);
        Assert.All(ChartOutputBlock.Definition.Ports, port =>
        {
            Assert.Equal("chart", port.InputSchemaGroup);
            Assert.Equal(1, port.MaximumConnections);
            Assert.False(string.IsNullOrWhiteSpace(port.Description));
        });
    }

    [Fact]
    public void State_UsesCsvValueColumnAndPreservesAllFrames()
    {
        var state = new ChartOutputSessionState();
        var settings = StreamChartTSSettings.Default;
        var frame = new FastStreamFrame(0, 1_000_000, ["millis", "value"],
            [new double[] { 0 }, new double[] { 42 }], 0);
        state.Append(1, PortDataSchema.TimeSeries1D, frame, settings);
        state.Append(2, PortDataSchema.TimeSeries1D, frame with
        {
            Samples = [new double[] { 0 }, new double[] { 84 }],
        }, settings);
        var snapshot = state.Render(settings, Enumerable.Repeat(true, 16).ToArray());
        Assert.Equal("value", snapshot.SeriesNames[0]);
        Assert.Equal("value", snapshot.SeriesNames[1]);
        Assert.True(snapshot.Image.MinimumValue > 0);
        Assert.True(snapshot.Image.MaximumValue > 84);
    }

    [Fact]
    public void State_RejectsMixedSchemasAndInvalidFixedRate()
    {
        var state = new ChartOutputSessionState();
        var settings = StreamChartTSSettings.Default;
        var frame = new FastStreamFrame(0, 1_000_000, ["value"], [new double[] { 1 }], 0);
        state.Append(1, PortDataSchema.TimeSeries1D, frame, settings);
        Assert.Throws<ArgumentException>(() => state.Append(1, PortDataSchema.FixedRateTimeSeries1D, frame, settings));
        Assert.Throws<InvalidOperationException>(() => state.Append(1, PortDataSchema.FixedRateTimeSeries1D,
            frame with { SampleRateHertz = 1000 }, settings));
    }

    [Fact]
    public void State_ChartsEachFixedRateChannelAndRejectsInvalidSamples()
    {
        var state = new ChartOutputSessionState();
        var settings = StreamChartTSSettings.Default;
        var frame = new FastStreamFrame(0, 1_000_000, ["left", "right"],
            [new double[] { 1, 2 }, new double[] { 10, 20 }], 0, SampleRateHertz: 1000);
        state.Append(1, PortDataSchema.FixedRateTimeSeries1D, frame, settings);
        var snapshot = state.Render(settings, Enumerable.Repeat(true, 16).ToArray());
        Assert.Equal("left", snapshot.SeriesNames[0]);
        Assert.Equal("right", snapshot.SeriesNames[1]);
        Assert.True(snapshot.Image.MaximumValue > 20);
        Assert.Throws<ArgumentException>(() => state.Append(1, PortDataSchema.FixedRateTimeSeries1D,
            frame with { Samples = [new double[] { double.NaN, 2 }, new double[] { 10, 20 }] }, settings));
    }

    [Fact]
    public void State_MeasuresSyntheticFixedRateFrameCollection()
    {
        var state = new ChartOutputSessionState();
        var samples = Enumerable.Range(0, 8).Select(_ => new ReadOnlyMemory<double>(new double[512])).ToArray();
        var frame = new FastStreamFrame(0, 1_000_000, Enumerable.Range(1, 8).Select(i => $"CH{i}").ToArray(),
            samples, 0, SampleRateHertz: 1000);
        state.Append(1, PortDataSchema.FixedRateTimeSeries1D, frame, StreamChartTSSettings.Default);
        var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        var watch = Stopwatch.StartNew();
        for (var index = 1; index <= 128; index++)
        {
            state.Append(1, PortDataSchema.FixedRateTimeSeries1D,
                frame with { StartTimeUnixNanoseconds = index * 512_000_000L }, StreamChartTSSettings.Default);
        }

        watch.Stop();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        output.WriteLine($"128 synthetic 8x512 FS frames: {watch.Elapsed.TotalMilliseconds:F2} ms, {allocated} bytes allocated.");
        Assert.Equal(8, state.GetSeriesNames().Count(name => name is not null));
    }
}

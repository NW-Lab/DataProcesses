using System.Text.Json;
using System.Reflection;
using System.Globalization;

using DataProcesses.Core;
using DataProcesses.Desktop.Services;
using DataProcesses.Desktop.Resources;
using DataProcesses.Desktop.ViewModels;
using DataProcesses.Engine;
using DataProcesses.Nodes.BuiltIn;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;
using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvInput;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.PayloadOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalImg;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalTS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalFS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalVec;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Trigger;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.Tests;

public sealed class FlowEditorViewModelTests
{
    [Theory]
    [InlineData("ja", CameraInputImageBlock.TypeId, "CameraIn", "RGB24", "getCameraInfo")]
    [InlineData("en", CameraInputImageBlock.TypeId, "CameraIn", "RGB24", "getCameraInfo")]
    [InlineData("ja", MicInputFSBlock.TypeId, "MicIn", "Windows", "Fast Stream")]
    [InlineData("en", MicInputFSBlock.TypeId, "MicIn", "Windows", "Fast Stream")]
    [InlineData("ja", MovieInputImageBlock.TypeId, "MovieIn", "RGB24", "isPlay")]
    [InlineData("en", MovieInputImageBlock.TypeId, "MovieIn", "RGB24", "isPlay")]
    [InlineData("ja", UVCameraInputImageBlock.TypeId, "UVCameraIn", "RGB24", "isPlay")]
    [InlineData("en", UVCameraInputImageBlock.TypeId, "UVCameraIn", "RGB24", "isPlay")]
    [InlineData("ja", TestSignalOutputBlock.TypeId, "TestSignal", "Vector", "Payload")]
    [InlineData("en", TestSignalOutputBlock.TypeId, "TestSignal", "Vector", "Payload")]
    [InlineData("ja", MqttInBlock.TypeId, "MqttIn", "MQTT", "topic")]
    [InlineData("en", MqttInBlock.TypeId, "MqttIn", "MQTT", "topic")]
    [InlineData("ja", MqttOutBlock.TypeId, "MqttOut", "MQTT", "payload")]
    [InlineData("en", MqttOutBlock.TypeId, "MqttOut", "MQTT", "payload")]
    public void RenamedSource_HelpMatchesPaletteAndPlacedNode(
        string culture, string typeId, string title, string description, string portDetail)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == typeId);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal(title, palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains(title, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(description, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(portDetail, node.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData("ja", "必須入力")]
    [InlineData("en", "Required interleaved")]
    public void ImageDisplay_HelpMatchesPaletteAndPlacedNode(string culture, string imageDescription)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == ImageOutputBlock.TypeId);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal("ImageOut", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains("ImageOut", node.InfoText, StringComparison.Ordinal);
            Assert.Contains("Dashboard", node.InfoText, StringComparison.Ordinal);
            Assert.Contains(imageDescription, node.InfoText, StringComparison.Ordinal);
            Assert.DoesNotContain("JSON Message", node.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Wave2Audio_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == AudioOutFSBlock.TypeId);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal("AudioOut", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains(Wave2AudioStrings.Description, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(Wave2AudioStrings.Input, node.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Image2FaceCount_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == HumansImageBlock.TypeId);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal("Image2FaceCount", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains(Image2FaceCountStrings.Description, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(Image2FaceCountStrings.Input, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(Image2FaceCountStrings.Output, node.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void FpsMeasurement_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == FpsMeasurementBlock.TypeId);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal("FpsMeasurement", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains(FpsMeasurementStrings.Description, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(FpsMeasurementStrings.Input, node.InfoText, StringComparison.Ordinal);
            Assert.Contains(FpsMeasurementStrings.Output, node.InfoText, StringComparison.Ordinal);
            Assert.Contains("FPS", FpsMeasurementStrings.Help, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D)]
    public async Task WaveFilters_RunConnectedFlowAndPreserveSchemaTiming(PortDataSchema schema)
    {
        var fs = schema == PortDataSchema.FixedRateTimeSeries1D;
        var source = new TestNodeFactory("synthetic.filter", "Synthetic", NodeType.Input,
            packetFactory: () => new FastStreamFrame(123, 1_000_000, ["signal"],
                [new double[] { 0, 1, 1 }.AsMemory()], 3, fs ? 1000 : null),
            ports: [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream, DataSchema: schema)]);
        INodeFactory[] factories = [source, new WaveFrequencyFilterNodeFactory(), new WaveMovingAverageNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Filters",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("filter", WaveFrequencyFilterBlock.TypeId, 0, 0, "{}"),
             new NodeInstance("average", WaveMovingAverageBlock.TypeId, 0, 0, """{"windowSize":2}""")],
            [new Connection("source", "out", "filter", "input", PortDataKind.FastStream, DataSchema: schema),
             new Connection("filter", "output", "average", "input", PortDataKind.FastStream, DataSchema: schema)]);
        var result = await new FlowRunner(factories).RunAsync(flow, CancellationToken.None);
        Assert.Equal(FlowExecutionState.Stopped, result.State);
        var output = Assert.IsType<FastStreamFrame>(Assert.Single(result.OutputPackets, item => item.NodeId == "average").Packet);
        Assert.Equal(fs ? 1000 : null, output.SampleRateHertz);
        Assert.Equal(123, output.StartTimeUnixNanoseconds);
        Assert.Equal(3, output.SampleCount);
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void WaveFilters_ShowMatchingLocalizedHelpAndPropagateSourceSchema(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
            var filterPalette = editor.Palette.FilteredNodes.Single(item => item.TypeId == WaveFrequencyFilterBlock.TypeId);
            var filter = editor.PlacePaletteNode(filterPalette, 100, 0);
            var averagePalette = editor.Palette.FilteredNodes.Single(item => item.TypeId == WaveMovingAverageBlock.TypeId);
            var average = editor.PlacePaletteNode(averagePalette, 200, 0);
            var sink = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TextOutputBlock.TypeId), 300, 0);
            Assert.Equal(filterPalette.InfoText, filter.InfoText);
            Assert.Equal(averagePalette.InfoText, average.InfoText);
            Assert.Contains("WaveFrequencyFilter", filter.InfoText, StringComparison.Ordinal);
            Assert.Contains("WaveMovingAverage", average.InfoText, StringComparison.Ordinal);
            filter.FilterFSFilterType = "notch";
            Assert.True(filter.FilterFSIsNotchVisible);
            editor.HandlePortConnection(source.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId), filter.Inputs.Single());
            editor.HandlePortConnection(filter.Outputs.Single(), average.Inputs.Single());
            editor.HandlePortConnection(average.Outputs.Single(), sink.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));
            Assert.All(editor.Connections, connection => Assert.Equal(PortDataSchema.TimeSeries1D, connection.Connection.DataSchema));
            source.TestSignalOutputFormat = "FS";
            Assert.All(editor.Connections, connection => Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, connection.Connection.DataSchema));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData(true, "ja")]
    [InlineData(true, "en")]
    [InlineData(false, "ja")]
    [InlineData(false, "en")]
    public void HeartRate_InspectorAndInformationMatchSelectedNode(bool wave, string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var editor = new MainViewModel().FlowEditor;
            var type = wave ? HeartRateTSBlock.TypeId : HeartRateImageBlock.TypeId;
            var palette = editor.Palette.FilteredNodes.Single(item => item.TypeId == type);
            var node = editor.PlacePaletteNode(palette, 0, 0);
            Assert.Equal(wave ? "Wave2HeartRate" : "Image2HeartRate", palette.Title);
            Assert.Equal(palette.InfoText, node.InfoText);
            Assert.Contains("heartRateBpm", node.InfoText, StringComparison.Ordinal);
            Assert.Equal(1, node.HeartRateOutputModeIndex);
            node.HeartRateOutputModeIndex = 0;
            Assert.Equal("rate-json", JsonDocument.Parse(node.SettingsJson).RootElement.GetProperty("outputMode").GetString());
            if (!wave)
            {
                node.HeartRateOutputModeIndex = 2;
                Assert.Equal("waveform", JsonDocument.Parse(node.SettingsJson).RootElement.GetProperty("outputMode").GetString());
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeartRate_ModeChangeReportsInactiveConnectedOutput(bool wave)
    {
        var editor = new MainViewModel().FlowEditor;
        var type = wave ? HeartRateTSBlock.TypeId : HeartRateImageBlock.TypeId;
        var heart = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == type), 0, 0);
        var output = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TextOutputBlock.TypeId), 200, 0);
        editor.HandlePortConnection(heart.Outputs.Single(port => port.Id == HeartRateTSBlock.OutputPortId),
            output.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));
        Assert.Single(editor.Connections);
        Assert.DoesNotContain(editor.ValidationIssues, issue => issue.Message == HeartRateStrings.InactiveOutput);
        heart.HeartRateOutputModeIndex = 0;
        Assert.Contains(editor.ValidationIssues, issue => issue.Message == HeartRateStrings.InactiveOutput);
    }

    [Fact]
    public async Task Wave2HeartRate_FlowRunnerRetainsSingleSampleHistory()
    {
        var index = -1;
        var source = new TestNodeFactory("synthetic.heart", "Synthetic", NodeType.Input,
            packetFactory: () =>
            {
                var sequence = ++index;
                return new FastStreamFrame(sequence * 100_000_000L, 100_000_000, ["signal"],
                    [new double[] { sequence % 10 == 1 ? 1 : 0 }], sequence);
            },
            ports: [new PortDefinition("out", "Wave", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        INodeFactory[] factories = [source, new HeartRateTSNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Heart",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("heart", HeartRateTSBlock.TypeId, 0, 0, "{\"outputMode\":\"rate-stream\"}")],
            [new Connection("source", "out", "heart", HeartRateTSBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        using var session = new FlowExecutionSession();
        var runner = new FlowRunner(factories);
        FlowRunResult? last = null;
        for (var step = 0; step <= 50; step++)
        {
            last = await runner.RunAsync(flow, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, last.State);
        }

        var result = Assert.Single(last!.OutputPackets, item =>
            item.NodeId == "heart" && item.OutputPortId == HeartRateTSBlock.OutputPortId);
        Assert.Equal(60, Assert.IsType<FastStreamFrame>(result.Packet).Samples[0].Span[0], 8);
    }

    [Fact]
    public async Task Image2HeartRate_FlowRunnerRetainsImageHistory()
    {
        var index = -1;
        var source = new TestNodeFactory("synthetic.heart-image", "Synthetic", NodeType.Input,
            packetFactory: () =>
            {
                var sequence = ++index;
                var green = (byte)Math.Round(100 + (20 * Math.Sin(2 * Math.PI * 1.25 * sequence / 10)));
                return new ImageFrame("synthetic", 1, 1, ImagePixelFormat.Rgb24,
                    new byte[] { 80, green, 60 }, sequence, DateTimeOffset.UnixEpoch.AddMilliseconds(sequence * 100));
            },
            ports: [new PortDefinition("out", "Image", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D)]);
        INodeFactory[] factories = [source, new HeartRateImageNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Heart",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("heart", HeartRateImageBlock.TypeId, 0, 0,
                 "{\"outputMode\":\"rate-stream\",\"minimumSampleCount\":16,\"windowSeconds\":4}")],
            [new Connection("source", "out", "heart", HeartRateImageBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)]);
        using var session = new FlowExecutionSession();
        var runner = new FlowRunner(factories);
        FlowRunResult? last = null;
        for (var step = 0; step <= 50; step++)
        {
            last = await runner.RunAsync(flow, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, last.State);
        }

        var result = Assert.Single(last!.OutputPackets, item =>
            item.NodeId == "heart" && item.OutputPortId == HeartRateImageBlock.OutputPortId);
        Assert.InRange(Assert.IsType<FastStreamFrame>(result.Packet).Samples[0].Span[0], 65, 85);
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Wavelet_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new WaveletNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("wavelet", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.All(factory.Definition.Ports, port => Assert.Contains(port.DisplayName, placed.InfoText, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Wavelet_ReportsInputModeMismatch()
    {
        var editor = new MainViewModel().FlowEditor;
        var signal = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        var wavelet = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == WaveletBlock.TypeId), 200, 0);
        editor.HandlePortConnection(signal.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            wavelet.Inputs.Single(port => port.Id == WaveletBlock.InputPortId));
        Assert.Empty(editor.ValidationIssues);
        wavelet.FftInputModeIndex = 1;
        Assert.Contains(editor.ValidationIssues, issue => issue.Message == WaveletStrings.Mismatch);
    }

    [Theory]
    [InlineData(FftTSBlock.TypeId)]
    [InlineData(WaveletBlock.TypeId)]
    public void FixedRateInput_ConnectsOnlyWhenModeMatches(string typeId)
    {
        var editor = new MainViewModel().FlowEditor;
        var signal = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        var processor = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == typeId), 200, 0);
        signal.TestSignalOutputFormat = "FS";
        processor.FftInputModeIndex = 3;
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, processor.SelectedFftInputSchema);
        editor.HandlePortConnection(signal.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            processor.Inputs.Single(port => port.Id == FftTSBlock.InputPortId));
        Assert.Empty(editor.ValidationIssues);
        processor.FftInputModeIndex = 0;
        Assert.NotEmpty(editor.ValidationIssues);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FixedRateInput_FlowRunnerProcessesFrame(bool fft)
    {
        var source = new TestNodeFactory("synthetic.fs", "Synthetic", NodeType.Input,
            packetFactory: () => new FastStreamFrame(0, 22_675, ["signal"],
                [new double[] { 0, 1, 0, -1 }], 7, 44_100),
            ports: [new PortDefinition("out", "FS", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.FixedRateTimeSeries1D)]);
        INodeFactory processor = fft ? new FftTSNodeFactory() : new WaveletNodeFactory();
        INodeFactory[] factories = [source, processor];
        var flow = new FlowDocument(Guid.NewGuid(), "FS",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("processor", processor.Definition.TypeId, 0, 0, "{\"inputMode\":\"fs\"}")],
            [new Connection("source", "out", "processor", FftTSBlock.InputPortId, PortDataKind.FastStream,
                DataSchema: PortDataSchema.FixedRateTimeSeries1D)]);
        var result = await new FlowRunner(factories).RunAsync(flow, CancellationToken.None);
        Assert.Equal(FlowExecutionState.Stopped, result.State);
        var vector = Assert.Single(result.OutputPackets, item =>
            item.NodeId == "processor" && item.OutputPortId == (fft ? FftTSBlock.OutputPortId : WaveletBlock.VectorPortId));
        Assert.Equal(7, Assert.IsType<NumericVectorFrame>(vector.Packet).SequenceNumber);
        if (fft)
        {
            var spectrum = Assert.Single(result.OutputPackets, item =>
                item.NodeId == "processor" && item.OutputPortId == FftTSBlock.SpectrumPortId);
            Assert.Equal(44_100, Assert.IsType<SpectrumFrame>(spectrum.Packet).SourceSampleRateHertz);
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Fft_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new FftTSNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("fft", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal("FFT", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.All(factory.Definition.Ports, port => Assert.Contains(port.DisplayName, placed.InfoText, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Fft_ReportsInputModeMismatch()
    {
        var editor = new MainViewModel().FlowEditor;
        var signal = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        var fft = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == FftTSBlock.TypeId), 200, 0);
        editor.HandlePortConnection(signal.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            fft.Inputs.Single(port => port.Id == FftTSBlock.InputPortId));
        Assert.Empty(editor.ValidationIssues);
        fft.FftInputModeIndex = 1;
        Assert.Contains(editor.ValidationIssues, issue => issue.Message == FftStrings.Mismatch);
    }

    [Fact]
    public async Task Fft_FlowRunnerAccumulatesAcrossExecutionSteps()
    {
        var index = -1;
        var source = new TestNodeFactory("synthetic.fft", "Synthetic", NodeType.Input,
            packetFactory: () =>
            {
                var sequence = ++index;
                var value = Math.Cos(2 * Math.PI * 4 * sequence / 256);
                return new FastStreamFrame(sequence * 1_000_000L, 1_000_000, ["signal"],
                    [new[] { value }.AsMemory()], sequence);
            },
            ports: [new PortDefinition("out", "Wave", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        INodeFactory[] factories = [source, new FftTSNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "FFT",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("fft", FftTSBlock.TypeId, 0, 0, "{}")],
            [new Connection("source", "out", "fft", FftTSBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        using var session = new FlowExecutionSession();
        var runner = new FlowRunner(factories);
        FlowRunResult? last = null;
        for (var step = 0; step < 256; step++)
        {
            last = await runner.RunAsync(flow, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, last.State);
        }

        var result = Assert.Single(last!.OutputPackets, item =>
            item.NodeId == "fft" && item.OutputPortId == FftTSBlock.OutputPortId);
        Assert.Equal(1, Assert.IsType<NumericVectorFrame>(result.Packet).Values.Span[4], 10);
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Wave2Breath_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new Wave2BreathNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("breath", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal("Wave2Breath", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("Wave2Breath", placed.InfoText, StringComparison.Ordinal);
            Assert.Contains("breathRateBpm", placed.InfoText, StringComparison.Ordinal);
            Assert.All(factory.Definition.Ports, port => Assert.Contains(port.DisplayName, placed.InfoText, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Wave2Breath_ModeChangeReportsInactiveConnectedOutput()
    {
        var editor = new MainViewModel().FlowEditor;
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        var breath = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == Wave2BreathBlock.TypeId), 200, 0);
        var sink = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TextOutputBlock.TypeId), 400, 0);
        editor.HandlePortConnection(source.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            breath.Inputs.Single(port => port.Id == Wave2BreathBlock.InputPortId));
        editor.HandlePortConnection(breath.Outputs.Single(port => port.Id == Wave2BreathBlock.RateOutputPortId),
            sink.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));
        editor.HandlePortConnection(breath.Outputs.Single(port => port.Id == Wave2BreathBlock.EventOutputPortId),
            sink.Inputs.Single(port => port.Id == TextOutputBlock.PayloadInputPortId));
        Assert.Empty(editor.ValidationIssues);
        breath.Wave2BreathOutputModeIndex = 0;
        Assert.Equal(Wave2BreathStrings.InactiveOutput, Assert.Single(editor.ValidationIssues).Message);
        breath.Wave2BreathOutputModeIndex = 1;
        Assert.Empty(editor.ValidationIssues);
    }

    [Theory]
    [InlineData("rate-stream", Wave2BreathBlock.RateOutputPortId)]
    [InlineData("rate-json", Wave2BreathBlock.JsonRateOutputPortId)]
    public async Task Wave2Breath_FlowRunnerPreservesSingleSampleHistory(string mode, string expectedPort)
    {
        var index = -1;
        var source = new TestNodeFactory("synthetic.wave", "Synthetic", NodeType.Input,
            packetFactory: () =>
            {
                var sequence = ++index;
                var value = sequence is 1 or 6 ? 1.0 : 0.0;
                return new FastStreamFrame(sequence * 500_000_000L, 500_000_000, ["signal"], [new[] { value }.AsMemory()], sequence);
            },
            ports: [new PortDefinition("out", "Wave", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        INodeFactory[] factories = [source, new Wave2BreathNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Wave2Breath",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("breath", Wave2BreathBlock.TypeId, 0, 0, $"{{\"outputMode\":\"{mode}\",\"emitAnomalyEvents\":false}}")],
            [new Connection("source", "out", "breath", Wave2BreathBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        using var session = new FlowExecutionSession();
        var runner = new FlowRunner(factories);
        FlowRunResult? last = null;
        for (var step = 0; step <= 10; step++)
        {
            last = await runner.RunAsync(flow, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, last.State);
        }

        var output = Assert.Single(last!.OutputPackets, item => item.NodeId == "breath");
        Assert.Equal(expectedPort, output.OutputPortId);
        var rate = output.Packet switch
        {
            JsonMessage json => json.Payload.GetProperty("breathRateBpm").GetDouble(),
            FastStreamFrame stream => stream.Samples[0].Span[0],
            _ => throw new InvalidOperationException("Unexpected output packet."),
        };
        Assert.Equal(24, rate, 6);
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Image2Breath_HelpMatchesPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new Image2BreathNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("breath", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal("Image2Breath", palette.Title);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("Image2Breath", placed.InfoText, StringComparison.Ordinal);
            Assert.Contains("breathRateBpm", placed.InfoText, StringComparison.Ordinal);
            Assert.All(factory.Definition.Ports, port => Assert.Contains(port.DisplayName, placed.InfoText, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Image2Breath_ModeChangeReportsInactiveConnectedOutput()
    {
        var editor = new MainViewModel().FlowEditor;
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        source.TestSignalOutputFormat = "Image";
        var breath = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == Image2BreathBlock.TypeId), 200, 0);
        var sink = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TextOutputBlock.TypeId), 400, 0);
        editor.HandlePortConnection(source.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            breath.Inputs.Single(port => port.Id == Image2BreathBlock.InputPortId));
        editor.HandlePortConnection(breath.Outputs.Single(port => port.Id == Image2BreathBlock.OutputPortId),
            sink.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));
        Assert.Empty(editor.ValidationIssues);
        breath.Image2BreathOutputModeIndex = 0;
        Assert.Contains(editor.ValidationIssues, issue => issue.Message == Image2BreathStrings.InactiveOutput);
        breath.Image2BreathOutputModeIndex = 2;
        Assert.Empty(editor.ValidationIssues);
        Assert.Equal(Image2BreathOutputMode.Waveform, Image2BreathSettings.FromJson(breath.SettingsJson).OutputMode);
    }

    [Theory]
    [InlineData("rate-stream", Image2BreathBlock.OutputPortId)]
    [InlineData("rate-json", Image2BreathBlock.JsonOutputPortId)]
    public async Task Image2Breath_FlowRunnerPreservesImageHistoryAcrossSteps(string mode, string expectedPort)
    {
        var index = -1;
        var source = new TestNodeFactory("synthetic.image", "Synthetic", NodeType.Input,
            packetFactory: () =>
            {
                var sequence = ++index;
                var green = (byte)Math.Round(100 + (20 * Math.Sin(2 * Math.PI * 0.2 * sequence / 30)));
                return new ImageFrame("image", 1, 1, ImagePixelFormat.Rgb24,
                    new byte[] { 80, green, 60 }, sequence,
                    DateTimeOffset.UnixEpoch.AddTicks(sequence * TimeSpan.TicksPerSecond / 30));
            },
            ports: [new PortDefinition("out", "Image", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D)]);
        INodeFactory[] factories = [source, new Image2BreathNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Image2Breath",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("breath", Image2BreathBlock.TypeId, 0, 0, $"{{\"outputMode\":\"{mode}\"}}")],
            [new Connection("source", "out", "breath", Image2BreathBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)]);
        using var session = new FlowExecutionSession();
        var runner = new FlowRunner(factories);
        FlowRunResult? last = null;
        for (var step = 0; step <= 150; step++)
        {
            last = await runner.RunAsync(flow, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, last.State);
        }

        var output = Assert.Single(last!.OutputPackets, item => item.NodeId == "breath");
        Assert.Equal(expectedPort, output.OutputPortId);
        var rate = output.Packet switch
        {
            JsonMessage json => json.Payload.GetProperty("breathRateBpm").GetDouble(),
            FastStreamFrame stream => stream.Samples[0].Span[0],
            _ => throw new InvalidOperationException("Unexpected output packet."),
        };
        Assert.InRange(rate, 11, 13);
    }

    [Fact]
    public async Task Image2Breath_RejectsInactiveLegacyStreamConnectionAtRuntime()
    {
        var source = new TestNodeFactory("synthetic.image", "Synthetic", NodeType.Input,
            ports: [new PortDefinition("out", "Image", PortDirection.Output, PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D)]);
        INodeFactory[] factories = [source, new Image2BreathNodeFactory(), new TextOutputNodeFactory()];
        var flow = new FlowDocument(Guid.NewGuid(), "Image2Breath",
            [new NodeInstance("source", source.Definition.TypeId, 0, 0, "{}"),
             new NodeInstance("breath", Image2BreathBlock.TypeId, 0, 0, "{\"outputMode\":\"rate-json\"}"),
             new NodeInstance("sink", TextOutputBlock.TypeId, 0, 0, "{}")],
            [new Connection("source", "out", "breath", Image2BreathBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D),
             new Connection("breath", Image2BreathBlock.OutputPortId, "sink", TextOutputBlock.InputPortId,
                PortDataKind.FastStream)]);
        var result = await new FlowRunner(factories).RunAsync(flow, CancellationToken.None);
        Assert.Equal(FlowExecutionState.Faulted, result.State);
        Assert.Contains(result.Logs, log => log.Message.Contains("inactive", StringComparison.Ordinal));
    }

    [Fact]
    public void TestSignalOutput_InspectorRetainsSettingsPerFormat()
    {
        var editor = new MainViewModel().FlowEditor;
        var node = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        node.TestSignalFrequencyHertz = 25;
        node.TestSignalOutputFormat = "Vector";
        node.TestSignalWaveType = "oneShot";
        node.TestSignalVectorLength = 12;
        node.TestSignalFrequencyHertz = 2;
        node.TestSignalOutputFormat = "FS";
        Assert.Equal(440, node.TestSignalFSFrequencyHertz);
        node.TestSignalFSSampleRateHertz = 2000;
        node.TestSignalOutputFormat = "Image";
        node.TestSignalImageWidth = 120;
        node.TestSignalOutputFormat = "TS";
        Assert.Equal(25, node.TestSignalFrequencyHertz);
        _ = new TestSignalOutputNode(node.SettingsJson);
        node.TestSignalOutputFormat = "Vector";
        Assert.Equal("oneShot", node.TestSignalWaveType);
        Assert.Equal(12, node.TestSignalVectorLength);
        Assert.Equal(2, node.TestSignalFrequencyHertz);
        _ = new TestSignalOutputNode(node.SettingsJson);
        node.TestSignalOutputFormat = "FS";
        Assert.Equal(2000, node.TestSignalFSSampleRateHertz);
        _ = new TestSignalOutputNode(node.SettingsJson);
        node.TestSignalOutputFormat = "Image";
        Assert.Equal(120, node.TestSignalImageWidth);
        _ = new TestSignalOutputNode(node.SettingsJson);
    }

    [Fact]
    public void TestSignalOutput_ChangingFormatUpdatesStreamButNotPayloadConnections()
    {
        var editor = new MainViewModel().FlowEditor;
        var signal = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == TestSignalOutputBlock.TypeId), 0, 0);
        var image = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == ImageOutputBlock.TypeId), 200, 0);
        var payload = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(item => item.TypeId == PayloadOutputBlock.TypeId), 400, 0);
        signal.TestSignalOutputFormat = "Image";
        editor.HandlePortConnection(signal.Outputs.Single(port => port.Id == TestSignalOutputBlock.StreamPortId),
            image.Inputs.Single(port => port.Id == ImageOutputBlock.InputPortId));
        editor.HandlePortConnection(signal.Outputs.Single(port => port.Id == TestSignalOutputBlock.PayloadOutputPortId),
            payload.Inputs.Single());
        Assert.Empty(editor.ValidationIssues);
        signal.TestSignalOutputFormat = "TS";
        Assert.Equal(PortDataSchema.TimeSeries1D, editor.Connections.Single(item => item.SourcePort.Id == TestSignalOutputBlock.StreamPortId).DataSchema);
        Assert.Equal(PortDataSchema.JsonEnvelope, editor.Connections.Single(item => item.SourcePort.Id == TestSignalOutputBlock.PayloadOutputPortId).DataSchema);
        Assert.NotEmpty(editor.ValidationIssues);
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void TestSignalOutput_HelpAppearsOnPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new TestSignalOutputNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("signal", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("Vector", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("Payload", palette.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void SerialInput_InspectorFormatControlsConnections()
    {
        var editor = new MainViewModel().FlowEditor;
        var serial = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == SerialInputBlock.TypeId), 0, 0);
        var sink = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == HeatmapOutputBlock.TypeId), 200, 0);
        serial.SerialInputFormat = "Vector";
        editor.HandlePortConnection(serial.Outputs.Single(), sink.Inputs.Single(port => port.Id == HeatmapOutputBlock.InputPortId));
        Assert.Equal(PortDataSchema.NumericVector1D, Assert.Single(editor.Connections).DataSchema);
        Assert.Empty(editor.ValidationIssues);
        serial.SerialInputFormat = "TS";
        Assert.Equal(PortDataSchema.TimeSeries1D, Assert.Single(editor.Connections).DataSchema);
        Assert.NotEmpty(editor.ValidationIssues);
        Assert.True(serial.SerialInputIsTimeSeries);
        serial.SerialInputFormat = "Vector";
        Assert.Empty(editor.ValidationIssues);
        Assert.False(serial.SerialInputIsTimeSeries);
        Assert.Contains("\"outputFormat\":\"Vector\"", serial.SettingsJson, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("ja")]
    public void SerialInput_HelpAppearsOnPaletteAndPlacedNode(string culture)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new SerialInputNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("serial", SerialInputBlock.TypeId, 0, 0, "{}"), factory.Definition);
            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("millis", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("Vector", palette.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public async Task ChartOutput_CsvSeriesCanBeSelectedFromInspectorAndDashboard()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-chart-{Guid.NewGuid():N}.csv");
        try
        {
            await File.WriteAllTextAsync(path, "millis,ch1,ch2\n0,1,100\n1,2,200\n");
            IReadOnlyList<DashboardDocument> dashboards = [];
            INodeFactory[] factories = [new CsvInputNodeFactory(), new ChartOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
                () => dashboards, documents => dashboards = documents);
            var input = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == CsvInputBlock.TypeId), 0, 0);
            input.CsvInputOutputCount = 2;
            input.CsvInputFilePath = path;
            var chart = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == ChartOutputBlock.TypeId), 200, 0);
            chart.ChartDashboardSelectionEnabled = true;
            chart.StreamChartTSChannel1Name = "Temperature";
            for (var index = 1; index <= 2; index++)
            {
                editor.HandlePortConnection(input.Outputs.Single(port => port.Id == CsvInputBlock.GetStreamPortId(index)),
                    chart.Inputs.Single(port => port.Id == ChartOutputBlock.GetInputPortId(index)));
            }

            Assert.Equal(2, chart.ChartSeries.Count(series => series.IsAvailable));
            Assert.Equal("Temperature", chart.ChartSeries[0].Name);
            var run = editor.StartExecutionAsync(debugMode: false);
            try
            {
                await WaitForDashboardContentAsync(() => dashboards, "chartSelectionEnabled");
                var widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == chart.Id);
                using (var parsed = JsonDocument.Parse(widget.SettingsJson))
                {
                    var data = parsed.RootElement.GetProperty("displayData");
                    Assert.True(data.GetProperty("chartSelectionEnabled").GetBoolean());
                    Assert.Equal(2, data.GetProperty("chartSeries").GetArrayLength());
                    Assert.True(data.GetProperty("maximumValue").GetDouble() > 200);
                }

                editor.SetChartSeriesFromDashboard(chart.Id, 2, false);
                widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == chart.Id);
                using var updated = JsonDocument.Parse(widget.SettingsJson);
                Assert.True(updated.RootElement.GetProperty("displayData").GetProperty("maximumValue").GetDouble() < 3);
                Assert.False(chart.ChartSeries[1].IsSelected);
            }
            finally
            {
                editor.StopExecution();
                await run;
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void ChartOutput_SelectsSchemaForFlexibleSource()
    {
        var editor = new MainViewModel().FlowEditor;
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == BleInputBlock.TypeId), 0, 0);
        var chart = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == ChartOutputBlock.TypeId), 200, 0);
        editor.HandlePortConnection(source.Outputs.Single(port => port.Id == BleInputBlock.DataPortId),
            chart.Inputs.Single(port => port.Id == ChartOutputBlock.GetInputPortId(1)));
        Assert.True(chart.ChartInputSchemaCanChange);
        Assert.Equal(PortDataSchema.TimeSeries1D, Assert.Single(editor.Connections).Connection.DataSchema);

        chart.ChartInputSchema = "FS";
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, Assert.Single(editor.Connections).Connection.DataSchema);
        Assert.Equal("FS", chart.ChartInputSchema);
    }

    [Fact]
    public async Task ChartOutput_DisplaysFixedRateSource()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories = [new TestSignalFSNodeFactory(), new ChartOutputNodeFactory()];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
            () => dashboards, documents => dashboards = documents);
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId), 0, 0);
        var chart = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == ChartOutputBlock.TypeId), 200, 0);
        editor.HandlePortConnection(source.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId),
            chart.Inputs.Single(port => port.Id == ChartOutputBlock.GetInputPortId(1)));
        Assert.Equal("FS", chart.ChartInputSchema);
        Assert.False(chart.ChartInputSchemaCanChange);
        chart.ChartInputSchema = "TS";
        Assert.Equal("FS", chart.ChartInputSchema);

        var run = editor.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "\"maximumValue\":");
            var widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == chart.Id);
            using var settings = JsonDocument.Parse(widget.SettingsJson);
            var display = settings.RootElement.GetProperty("displayData");
            Assert.True(display.GetProperty("maximumValue").GetDouble() > 0);
            Assert.False(string.IsNullOrEmpty(display.GetProperty("image").GetProperty("pixelsBase64").GetString()));
        }
        finally
        {
            editor.StopExecution();
            await run;
        }
    }

    [Fact]
    public async Task ChartOutput_UpdatesWhileCsvPlaybackIsStillRunning()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-chart-live-{Guid.NewGuid():N}.csv");
        try
        {
            await File.WriteAllTextAsync(path, "millis,value\n0,100\n5000,200\n");
            IReadOnlyList<DashboardDocument> dashboards = [];
            INodeFactory[] factories = [new CsvInputNodeFactory(), new ChartOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
                () => dashboards, documents => dashboards = documents);
            var input = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == CsvInputBlock.TypeId), 0, 0);
            input.CsvInputOutputCount = 1;
            input.CsvInputFilePath = path;
            input.CsvInputFilePlaybackMode = "millis";
            var chart = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == ChartOutputBlock.TypeId), 200, 0);
            editor.HandlePortConnection(input.Outputs.Single(port => port.Id == CsvInputBlock.GetStreamPortId(1)),
                chart.Inputs.Single(port => port.Id == ChartOutputBlock.GetInputPortId(1)));

            var run = editor.StartExecutionAsync(debugMode: false);
            try
            {
                await WaitForDashboardContentAsync(() => dashboards, "\"maximumValue\":", timeoutMilliseconds: 2_000);
                var widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == chart.Id);
                using var settings = JsonDocument.Parse(widget.SettingsJson);
                Assert.True(settings.RootElement.GetProperty("displayData").GetProperty("maximumValue").GetDouble() > 100);
            }
            finally
            {
                editor.StopExecution();
                await run;
            }
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task TextOutput_FrameLimitPersistsAcrossFlowRunnerSteps()
    {
        INodeFactory[] factories = [new TestSignalVecNodeFactory(), new TextOutputNodeFactory()];
        var runner = new FlowRunner(factories);
        using var session = new FlowExecutionSession();
        var flow = new FlowDocument(Guid.NewGuid(), "Text output",
            [
                new NodeInstance("source", TestSignalVecBlock.TypeId, 0, 0, "{}"),
                new NodeInstance("output", TextOutputBlock.TypeId, 0, 0, "{\"maxFrames\":2}"),
            ],
            [new Connection("source", TestSignalVecBlock.StreamOutputPortId, "output", TextOutputBlock.InputPortId,
                PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)]);

        for (var step = 0; step < 3; step++)
        {
            var source = flow.Nodes[0] with { SettingsJson = $"{{\"executionStep\":{step}}}" };
            var result = await runner.RunAsync(flow with { Nodes = [source, flow.Nodes[1]] }, session, CancellationToken.None);
            Assert.Equal(FlowExecutionState.Stopped, result.State);
        }

        Assert.True(session.TryGetState<TextOutputSessionState>("output", out var state));
        Assert.NotNull(state?.DashboardSnapshot);
        Assert.Equal(2, state.DashboardSnapshot.Revision);
    }

    [Fact]
    public async Task TextFileOutput_NewModeWritesOnlyConfiguredNumberAcrossFlowSteps()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-output-{Guid.NewGuid():N}.txt");
        try
        {
            await File.WriteAllTextAsync(path, "old content");
            INodeFactory[] factories = [new TestSignalVecNodeFactory(), new TextFileOutputNodeFactory()];
            var runner = new FlowRunner(factories);
            using var session = new FlowExecutionSession();
            var settings = JsonSerializer.Serialize(new { filePath = path, writeMode = "New", maxFrames = 2 });
            var flow = new FlowDocument(Guid.NewGuid(), "Text file",
                [
                    new NodeInstance("source", TestSignalVecBlock.TypeId, 0, 0, "{}"),
                    new NodeInstance("output", TextFileOutputBlock.TypeId, 0, 0, settings),
                ],
                [new Connection("source", TestSignalVecBlock.StreamOutputPortId, "output", TextFileOutputBlock.InputPortId,
                    PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)]);

            for (var index = 0; index < 3; index++)
            {
                var result = await runner.RunAsync(flow, session, CancellationToken.None);
                Assert.Equal(FlowExecutionState.Stopped, result.State);
            }

            var text = await File.ReadAllTextAsync(path);
            Assert.DoesNotContain("old content", text, StringComparison.Ordinal);
            Assert.Equal(2, text.Split("Vector: signal;", StringSplitOptions.None).Length - 1);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task TextOutput_DisplaysEachAcceptedCsvFrameAndItsValue()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-input-{Guid.NewGuid():N}.csv");
        try
        {
            await File.WriteAllTextAsync(path, "millis,ch1\n0,42\n1,84\n2,126\n");
            IReadOnlyList<DashboardDocument> dashboards = [];
            INodeFactory[] factories = [new CsvInputNodeFactory(), new TextOutputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
                () => dashboards, documents => dashboards = documents);
            var input = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == CsvInputBlock.TypeId), 0, 0);
            input.CsvInputOutputCount = 1;
            input.CsvInputFilePath = path;
            var output = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId), 200, 0);
            output.TextOutputMaxFrames = 2;
            output.TextOutputDebugMode = true;
            editor.HandlePortConnection(input.Outputs.Single(port => port.Id == CsvInputBlock.GetStreamPortId(1)),
                output.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));

            var run = editor.StartExecutionAsync(debugMode: false);
            try
            {
                await WaitForDashboardContentAsync(() => dashboards, "1,84");
            }
            finally
            {
                editor.StopExecution();
                await run;
            }

            var widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == output.Id);
            using var settings = JsonDocument.Parse(widget.SettingsJson);
            var text = settings.RootElement.GetProperty("content").GetString();
            Assert.Contains("0,42", text, StringComparison.Ordinal);
            Assert.Contains("1,84", text, StringComparison.Ordinal);
            Assert.DoesNotContain("2,126", text, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public async Task TextOutput_ReportsTruncatedFrameInDashboard()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestNodeFactory(
                "test.block", "Test Block", NodeType.Input,
                packetToEmit: new FastStreamFrame(0, 1_000_000, ["signal"], [new double[513].AsMemory()], 0),
                ports: [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream,
                    DataSchema: PortDataSchema.TimeSeries1D)]),
            new TextOutputNodeFactory(),
        ];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
            () => dashboards, documents => dashboards = documents);
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == "test.block"), 0, 0);
        var output = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId), 200, 0);
        output.TextOutputMaxFrames = 1;
        output.TextOutputDebugMode = true;
        editor.HandlePortConnection(source.Outputs.Single(), output.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));

        var run = editor.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, JsonSerializer.Serialize(TextOutputStrings.TruncatedFrame).Trim('"'));
        }
        finally
        {
            editor.StopExecution();
            await run;
        }
    }

    [Fact]
    public async Task TextOutput_ShowsCurrentValueByDefaultAndLogInDebugMode()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestNodeFactory(
                "test.block", "Test Block", NodeType.Input,
                packetToEmit: new FastStreamFrame(0, 1_000_000, ["millis", "signal"],
                    [new double[] { 0, 1, 2 }.AsMemory(), new double[] { 5, 6, 7.25 }.AsMemory()], 0),
                ports: [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream,
                    DataSchema: PortDataSchema.TimeSeries1D)]),
            new TextOutputNodeFactory(),
        ];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService(),
            () => dashboards, documents => dashboards = documents);
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == "test.block"), 0, 0);
        var output = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId), 200, 0);
        Assert.False(output.TextOutputDebugMode);
        editor.HandlePortConnection(source.Outputs.Single(), output.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));

        var run = editor.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "7.25");
        }
        finally
        {
            editor.StopExecution();
            await run;
        }

        var widget = Assert.Single(Assert.Single(dashboards).Widgets, item => item.SourcePortId == output.Id);
        using (var settings = JsonDocument.Parse(widget.SettingsJson))
        {
            Assert.Equal("value", settings.RootElement.GetProperty("contentKind").GetString());
            Assert.Equal("7.25", settings.RootElement.GetProperty("content").GetString());
        }

        output.TextOutputDebugMode = true;
        using (var debugSettings = JsonDocument.Parse(Assert.Single(Assert.Single(dashboards).Widgets).SettingsJson))
        {
            Assert.Equal("text", debugSettings.RootElement.GetProperty("contentKind").GetString());
        }

        Assert.Contains("\"displayMode\":\"Debug\"", output.SettingsJson, StringComparison.Ordinal);
        run = editor.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "millis,signal");
        }
        finally
        {
            editor.StopExecution();
            await run;
        }
    }
    [Fact]
    public void TextOutput_FlexibleSourceUsesInspectorSelectionButFixedSourceIsAutomatic()
    {
        var editor = new MainViewModel().FlowEditor;
        var ble = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == BleInputBlock.TypeId), 0, 0);
        var output = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId), 200, 0);
        var blePort = ble.Outputs.Single(port => port.Id == BleInputBlock.DataPortId);
        var target = output.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId);
        editor.HandlePortConnection(blePort, target);
        Assert.Equal(PortDataSchema.TimeSeries1D, Assert.Single(editor.Connections).Connection.DataSchema);

        output.TextOutputInputSchema = "Vector";
        Assert.Equal(PortDataSchema.NumericVector1D, Assert.Single(editor.Connections).Connection.DataSchema);
        output.TextOutputMaxFrames = 3;
        Assert.Equal(PortDataSchema.NumericVector1D, Assert.Single(editor.Connections).Connection.DataSchema);

        INodeFactory[] fixedFactories = [new TestSignalFSNodeFactory(), new TextOutputNodeFactory()];
        var fixedEditor = new FlowEditorViewModel(fixedFactories, new FlowRunner(fixedFactories), new ProjectFileService());
        var source = fixedEditor.PlacePaletteNode(fixedEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId), 0, 0);
        var sink = fixedEditor.PlacePaletteNode(fixedEditor.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId), 200, 0);
        sink.TextOutputInputSchema = "Vector";
        fixedEditor.HandlePortConnection(source.Outputs.Single(), sink.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId));
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, Assert.Single(fixedEditor.Connections).Connection.DataSchema);
    }

    [Fact]
    public void BleOut_UpdatesFlexibleConnectionAndPersistsSettings()
    {
        INodeFactory[] factories = [new BleInputNodeFactory(), new BleOutNodeFactory()];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
        var source = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == BleInputBlock.TypeId), 0, 0);
        var sink = editor.PlacePaletteNode(editor.Palette.FilteredNodes.Single(node => node.TypeId == BleOutBlock.TypeId), 200, 0);
        editor.HandlePortConnection(source.Outputs.Single(), sink.Inputs.Single(port => port.Id == BleOutBlock.DataPortId));
        Assert.Equal(PortDataSchema.TimeSeries1D, Assert.Single(editor.Connections).DataSchema);
        sink.SerialOutInputSchema = "Vector";
        sink.BleInputDeviceId = "synthetic-device";
        sink.BleOutWriteCharacteristicUuid = "12345678-1234-1234-1234-123456789abc";
        Assert.Equal(PortDataSchema.NumericVector1D, Assert.Single(editor.Connections).DataSchema);
        using var settings = JsonDocument.Parse(sink.SettingsJson);
        Assert.Equal("Vector", settings.RootElement.GetProperty("inputSchema").GetString());
        Assert.Equal("synthetic-device", settings.RootElement.GetProperty("deviceId").GetString());
        Assert.Equal("12345678-1234-1234-1234-123456789abc", settings.RootElement.GetProperty("writeCharacteristicUuid").GetString());
        sink.BleInputResetUuidsCommand.Execute(null);
        Assert.Equal(BleOutSettings.NordicUartRxCharacteristicUuid, sink.BleOutWriteCharacteristicUuid);
    }

    [Fact]
    public async Task HeatmapOutput_ConnectsVectorSourceToImageFileOutput()
    {
        var savedImages = new List<ImageFrame>();
        INodeFactory[] factories =
        [
            new TestSignalVecNodeFactory(),
            new HeatmapOutputNodeFactory(),
            new ImageFileOutputNodeFactory((_, image) => savedImages.Add(image)),
        ];
        var path = Path.Combine(Path.GetTempPath(), "heatmap-test.png");
        var settings = JsonSerializer.Serialize(new { filePath = path, writeMode = "Overwrite" });
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Synthetic heatmap",
            [
                new NodeInstance("source", TestSignalVecBlock.TypeId, 0, 0, "{}"),
                new NodeInstance("heatmap", HeatmapOutputBlock.TypeId, 0, 0, "{}"),
                new NodeInstance("output", ImageFileOutputBlock.TypeId, 0, 0, settings),
            ],
            [
                new Connection("source", TestSignalVecBlock.StreamOutputPortId, "heatmap", HeatmapOutputBlock.InputPortId,
                    PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D),
                new Connection("heatmap", HeatmapOutputBlock.ImageOutputPortId, "output", ImageFileOutputBlock.ImageInputPortId,
                    PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D),
            ]);

        var result = await new FlowRunner(factories).RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Equal(ImagePixelFormat.Rgb24, Assert.Single(savedImages).PixelFormat);
    }

    [Fact]
    public void PlacePaletteNode_FilterTSUsesInspectableDefaultSettings()
    {
        var factory = new FilterTSNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);

        Assert.True(node.IsFilterTSNode);
        Assert.Equal("lowPass", node.FilterTSType);
        Assert.True(node.FilterTSIsSingleCutoffVisible);
        Assert.False(node.FilterTSIsBandCutoffVisible);
        Assert.Equal(5.0, node.FilterTSCutoffFrequencyHertz);
        Assert.Equal(1.0, node.FilterTSLowerCutoffFrequencyHertz);
        Assert.Equal(10.0, node.FilterTSUpperCutoffFrequencyHertz);
        Assert.Equal(2, node.FilterTSOrder);
        Assert.Equal(48, node.FilterTSResponsePoints.Count);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesImageAndMovieFileOutputSettingsFromInspectorProperties()
    {
        var imageNode = new CanvasNodeViewModel(
            new NodeInstance("image-file-output", ImageFileOutputBlock.TypeId, 0, 0, "{}"),
            ImageFileOutputBlock.Definition);
        imageNode.ImageFileOutputFilePath = "  C:/measurements/frame.png  ";
        imageNode.ImageFileOutputWriteModeName = ImageFileOutputStrings.OverwriteMode;

        using var imageSettings = JsonDocument.Parse(imageNode.SettingsJson);
        Assert.True(imageNode.IsImageFileOutputNode);
        Assert.Equal("C:/measurements/frame.png", imageSettings.RootElement.GetProperty("filePath").GetString());
        Assert.Equal("Overwrite", imageSettings.RootElement.GetProperty("writeMode").GetString());
        Assert.Contains("writeMode", imageNode.InfoText, StringComparison.Ordinal);

        var movieNode = new CanvasNodeViewModel(
            new NodeInstance("movie-file-output", MovieFileOutputBlock.TypeId, 0, 0, "{}"),
            MovieFileOutputBlock.Definition);
        movieNode.MovieFileOutputFilePath = "C:/measurements/run.avi";
        movieNode.MovieFileOutputFramesPerSecond = 25;
        movieNode.MovieFileOutputFourCc = "XVID";
        movieNode.MovieFileOutputStartOnFlowStart = true;
        movieNode.MovieFileOutputOverwriteExisting = true;

        using var movieSettings = JsonDocument.Parse(movieNode.SettingsJson);
        Assert.True(movieNode.IsMovieFileOutputNode);
        Assert.Equal("C:/measurements/run.avi", movieSettings.RootElement.GetProperty("filePath").GetString());
        Assert.Equal(25, movieSettings.RootElement.GetProperty("framesPerSecond").GetDouble());
        Assert.Equal("XVID", movieSettings.RootElement.GetProperty("fourCc").GetString());
        Assert.True(movieSettings.RootElement.GetProperty("startOnFlowStart").GetBoolean());
        Assert.True(movieSettings.RootElement.GetProperty("overwriteExisting").GetBoolean());
        Assert.Contains("command", movieNode.InfoText, StringComparison.Ordinal);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesFilterTSSettingsJsonFromTypedInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", FilterTSBlock.TypeId, 0, 0, "{}"),
            FilterTSBlock.Definition);

        node.FilterTSType = "bandPass";
        node.FilterTSLowerCutoffFrequencyHertz = 0.8;
        node.FilterTSUpperCutoffFrequencyHertz = 4.0;
        node.FilterTSOrder = 6;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("bandPass", document.RootElement.GetProperty("filterType").GetString());
        Assert.Equal(0.8, document.RootElement.GetProperty("lowerCutoffFrequencyHertz").GetDouble());
        Assert.Equal(4.0, document.RootElement.GetProperty("upperCutoffFrequencyHertz").GetDouble());
        Assert.Equal(6, document.RootElement.GetProperty("order").GetInt32());
        Assert.True(node.FilterTSIsBandCutoffVisible);
        Assert.Equal(["lowPass", "highPass", "bandPass", "bandStop"], node.FilterTSTypes);
        Assert.Equal([2, 3, 4, 5, 6, 7, 8, 9, 10], node.FilterTSOrders);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesFilterFSNotchSettingsJsonFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("filter-fs", FilterFSBlock.TypeId, 0, 0, "{}"),
            FilterFSBlock.Definition);

        Assert.True(node.IsFilterFSNode);
        Assert.Equal("lowPass", node.FilterFSFilterType);
        Assert.True(node.FilterFSIsSingleCutoffVisible);
        Assert.Equal(["lowPass", "highPass", "bandPass", "bandStop", "notch"], node.FilterFSTypes);

        node.FilterFSFilterType = "notch";
        node.FilterFSCutoffFrequencyHertz = 50.0;
        node.FilterFSNotchBandwidthHertz = 4.0;
        node.FilterFSOrder = 4;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("notch", document.RootElement.GetProperty("filterType").GetString());
        Assert.Equal(50.0, document.RootElement.GetProperty("cutoffFrequencyHertz").GetDouble());
        Assert.Equal(4.0, document.RootElement.GetProperty("notchBandwidthHertz").GetDouble());
        Assert.Equal(4, document.RootElement.GetProperty("order").GetInt32());
        Assert.True(node.FilterFSIsNotchVisible);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesMqttInspectorSettingsJson()
    {
        var mqttIn = new CanvasNodeViewModel(
            new NodeInstance("mqtt-in", MqttInBlock.TypeId, 0, 0, "{}"),
            MqttInBlock.Definition);
        mqttIn.MqttInBrokerHost = "broker.example";
        mqttIn.MqttInPort = 8883;
        mqttIn.MqttInClientId = "desktop-in";
        mqttIn.MqttInUsername = "sensor-user";
        mqttIn.MqttInPassword = "test-secret";
        mqttIn.MqttInUseTls = true;
        mqttIn.MqttInTopic = "sensors/+/state";
        mqttIn.MqttInQualityOfService = 2;

        using var mqttInSettings = JsonDocument.Parse(mqttIn.SettingsJson);
        Assert.True(mqttIn.IsMqttInNode);
        Assert.Equal("broker.example", mqttInSettings.RootElement.GetProperty("brokerHost").GetString());
        Assert.Equal(8883, mqttInSettings.RootElement.GetProperty("port").GetInt32());
        Assert.Equal("desktop-in", mqttInSettings.RootElement.GetProperty("clientId").GetString());
        Assert.Equal("sensor-user", mqttInSettings.RootElement.GetProperty("username").GetString());
        Assert.Equal("test-secret", mqttInSettings.RootElement.GetProperty("password").GetString());
        Assert.True(mqttInSettings.RootElement.GetProperty("useTls").GetBoolean());
        Assert.Equal("sensors/+/state", mqttInSettings.RootElement.GetProperty("topic").GetString());
        Assert.Equal(2, mqttInSettings.RootElement.GetProperty("qualityOfService").GetInt32());

        var mqttOut = new CanvasNodeViewModel(
            new NodeInstance("mqtt-out", MqttOutBlock.TypeId, 0, 0, "{}"),
            MqttOutBlock.Definition);
        mqttOut.MqttOutTopic = "sensors/output";
        mqttOut.MqttOutQualityOfService = 1;
        mqttOut.MqttOutRetain = true;

        using var mqttOutSettings = JsonDocument.Parse(mqttOut.SettingsJson);
        Assert.True(mqttOut.IsMqttOutNode);
        Assert.Equal("sensors/output", mqttOutSettings.RootElement.GetProperty("topic").GetString());
        Assert.Equal(1, mqttOutSettings.RootElement.GetProperty("qualityOfService").GetInt32());
        Assert.True(mqttOutSettings.RootElement.GetProperty("retain").GetBoolean());
        Assert.Equal([0, 1, 2], mqttOut.MqttQualityOfServiceLevels);
    }

    [Fact]
    public void PlacePaletteNode_MovingAverageUsesInspectableDefaultSettings()
    {
        var factory = new MovingAverageNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);

        Assert.True(node.IsMovingAverageNode);
        Assert.Equal("samples", node.MovingAverageWindowMode);
        Assert.Equal(10, node.MovingAverageWindowSize);
        Assert.Equal(100, node.MovingAverageWindowDurationMilliseconds);

        node.MovingAverageWindowMode = "duration";
        node.MovingAverageWindowDurationMilliseconds = 250;

        Assert.True(node.IsMovingAverageDurationWindowVisible);
        Assert.Contains("\"windowMode\":\"duration\"", node.SettingsJson, StringComparison.Ordinal);
        Assert.Contains("\"windowDurationMilliseconds\":250", node.SettingsJson, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveFlow_KeepsAtLeastOneFlow()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        viewModel.RemoveFlowCommand.Execute(null);
        Assert.Single(viewModel.Flows);

        viewModel.AddFlowCommand.Execute(null);
        Assert.Equal(2, viewModel.Flows.Count);

        viewModel.RemoveFlowCommand.Execute(null);
        Assert.Single(viewModel.Flows);
    }

    [Fact]
    public async Task FlowDirtyFlag_SetsOnEdit_AndClearsOnSave()
    {
        var factory = new TestNodeFactory();
        var projectDirectory = Path.Combine(Path.GetTempPath(), "DataProcesses.Tests", Guid.NewGuid().ToString("N"));
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());
        viewModel.ProjectDirectory = projectDirectory;
        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);

        try
        {
            viewModel.PlacePaletteNode(paletteNode, 180, 200);
            Assert.True(viewModel.Flows[0].IsDirty);

            await viewModel.SaveCommand.ExecuteAsync(null);
            Assert.False(viewModel.Flows[0].IsDirty);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
            {
                Directory.Delete(projectDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public void AddFlow_AndSwitch_BackPreservesEachFlowCanvas()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());
        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);

        viewModel.PlacePaletteNode(paletteNode, 100, 120);
        viewModel.AddFlowCommand.Execute(null);
        viewModel.PlacePaletteNode(paletteNode, 400, 440);

        Assert.Equal(2, viewModel.Flows.Count);

        viewModel.SelectedFlow = viewModel.Flows[0];
        var firstFlowNode = Assert.Single(viewModel.Nodes);
        Assert.Equal(100, firstFlowNode.X);
        Assert.Equal(120, firstFlowNode.Y);

        viewModel.SelectedFlow = viewModel.Flows[1];
        var secondFlowNode = Assert.Single(viewModel.Nodes);
        Assert.Equal(400, secondFlowNode.X);
        Assert.Equal(440, secondFlowNode.Y);
    }

    [Fact]
    public void SwitchFlow_PreservesValidationAndExecutionLogsPerFlow()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        viewModel.ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
            FlowValidationSeverity.Warning,
            FlowValidationIssueCode.MissingRequiredInput,
            "Flow A warning")));
        viewModel.ExecutionLogs.Add(new ExecutionLogEntryViewModel(new FlowExecutionLogEntry(
            DateTimeOffset.UtcNow,
            FlowExecutionLogLevel.Information,
            "Flow A log")));

        viewModel.AddFlowCommand.Execute(null);

        viewModel.ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
            FlowValidationSeverity.Warning,
            FlowValidationIssueCode.MissingRequiredInput,
            "Flow B warning")));
        viewModel.ExecutionLogs.Add(new ExecutionLogEntryViewModel(new FlowExecutionLogEntry(
            DateTimeOffset.UtcNow,
            FlowExecutionLogLevel.Information,
            "Flow B log")));

        viewModel.SelectedFlow = viewModel.Flows[0];
        Assert.Contains(viewModel.ValidationIssues, issue => issue.Message == "Flow A warning");
        Assert.Contains(viewModel.ExecutionLogs, log => log.Message == "Flow A log");

        viewModel.SelectedFlow = viewModel.Flows[1];
        Assert.Contains(viewModel.ValidationIssues, issue => issue.Message == "Flow B warning");
        Assert.Contains(viewModel.ExecutionLogs, log => log.Message == "Flow B log");
    }

    [Fact]
    public void ClearExecutionLogsCommand_ClearsCurrentLogs()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());
        viewModel.ExecutionLogs.Add(new ExecutionLogEntryViewModel(new FlowExecutionLogEntry(
            DateTimeOffset.UtcNow,
            FlowExecutionLogLevel.Information,
            "Log to clear")));

        viewModel.ClearExecutionLogsCommand.Execute(null);

        Assert.Empty(viewModel.ExecutionLogs);
    }

    [Fact]
    public void GetExecutionLogsClipboardText_FormatsLogLines()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());
        viewModel.ExecutionLogs.Add(new ExecutionLogEntryViewModel(new FlowExecutionLogEntry(
            new DateTimeOffset(2026, 7, 20, 8, 9, 10, TimeSpan.Zero),
            FlowExecutionLogLevel.Information,
            "Formatted log",
            "node-1")));

        var text = viewModel.GetExecutionLogsClipboardText();

        Assert.Contains("Information", text);
        Assert.Contains("node-1", text);
        Assert.Contains("Formatted log", text);
    }

    [Fact]
    public async Task SaveAndLoad_PreservesAdditionalFlows()
    {
        var factory = new TestNodeFactory();
        var service = new ProjectFileService();
        var projectDirectory = Path.Combine(Path.GetTempPath(), "DataProcesses.Tests", Guid.NewGuid().ToString("N"));
        var firstFlow = new FlowDocument(
            Guid.NewGuid(),
            "Flow A",
            [new NodeInstance("node-1", "test.block", 10, 10, "{}")],
            []);
        var secondFlow = new FlowDocument(
            Guid.NewGuid(),
            "Flow B",
            [new NodeInstance("node-2", "test.block", 20, 20, "{}")],
            []);

        try
        {
            await service.SaveAsync(projectDirectory, "Project with two flows", [firstFlow, secondFlow], [], CancellationToken.None);

            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                service);
            viewModel.ProjectDirectory = projectDirectory;

            await viewModel.LoadCommand.ExecuteAsync(null);
            await viewModel.SaveCommand.ExecuteAsync(null);

            var reloaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
            Assert.Equal(2, reloaded.Flows.Count);
            Assert.Contains(reloaded.Flows, flow => flow.Name == "Flow A");
            Assert.Contains(reloaded.Flows, flow => flow.Name == "Flow B");
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
            {
                Directory.Delete(projectDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task SaveAndLoad_UsesDashboardCallbacks()
    {
        var factory = new TestNodeFactory();
        var service = new ProjectFileService();
        var projectDirectory = Path.Combine(Path.GetTempPath(), "DataProcesses.Tests", Guid.NewGuid().ToString("N"));
        IReadOnlyList<DashboardDocument>? loadedDashboards = null;
        var dashboards = new List<DashboardDocument>
        {
            new(
                Guid.NewGuid(),
                "Monitor",
                [new DashboardWidget(Guid.NewGuid(), "dataprocesses.output.stream", 1, 2, 3, 2)]),
        };

        try
        {
            var viewModel = new FlowEditorViewModel(
                [factory],
                new FlowRunner([factory]),
                service,
                () => dashboards,
                documents => loadedDashboards = documents);
            viewModel.ProjectDirectory = projectDirectory;
            viewModel.ProjectName = "Project with dashboard";

            await viewModel.SaveCommand.ExecuteAsync(null);
            await viewModel.LoadCommand.ExecuteAsync(null);

            var loadedDashboard = Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<DashboardDocument>>(loadedDashboards));
            Assert.Equal("Monitor", loadedDashboard.Name);
            var loadedWidget = Assert.Single(loadedDashboard.Widgets);
            Assert.Equal(1, loadedWidget.GridX);
            Assert.Equal(2, loadedWidget.GridY);
            Assert.Equal(3, loadedWidget.GridWidth);
            Assert.Equal(2, loadedWidget.GridHeight);
        }
        finally
        {
            if (Directory.Exists(projectDirectory))
            {
                Directory.Delete(projectDirectory, recursive: true);
            }
        }
    }

    [Fact]
    public void ConnectionFlow_CanBeCanceledAndClearsPreview()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var sourceNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
        var targetNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 220, 0);
        var outputPort = Assert.Single(sourceNode.Outputs);

        viewModel.StartPendingConnection(outputPort);
        Assert.True(viewModel.ShowPreviewConnection);

        viewModel.CancelPendingConnection();

        Assert.False(viewModel.ShowPreviewConnection);
        Assert.False(viewModel.IsConnectionAnimationActive);
        Assert.Equal("Click an output port to start connecting.", viewModel.ConnectionHintText);
    }

    [Fact]
    public void ConnectionFlow_ReleaseOutsidePort_CancelsPreview()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var sourceNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
        var outputPort = Assert.Single(sourceNode.Outputs);

        viewModel.StartPendingConnection(outputPort);
        Assert.True(viewModel.ShowPreviewConnection);

        viewModel.HandlePortConnection(outputPort, null);

        Assert.False(viewModel.ShowPreviewConnection);
        Assert.False(viewModel.IsConnectionAnimationActive);
        Assert.Equal("Click an output port to start connecting.", viewModel.ConnectionHintText);
    }

    [Fact]
    public void ConnectionFlow_ActivatesAnimationHintAndResetsAfterCompletion()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);
        var sourceNode = viewModel.PlacePaletteNode(paletteNode, 0, 0);
        var targetNode = viewModel.PlacePaletteNode(paletteNode, 220, 0);

        var outputPort = Assert.Single(sourceNode.Outputs);
        var inputPort = Assert.Single(targetNode.Inputs);

        viewModel.StartPendingConnection(outputPort);
        Assert.True(viewModel.IsConnectionAnimationActive);
        Assert.Equal($"Connecting from {sourceNode.DisplayName}.{outputPort.DisplayName}. Hold and release on another port to finish.", viewModel.ConnectionHintText);

        viewModel.HandlePortConnection(outputPort, inputPort);
        Assert.False(viewModel.IsConnectionAnimationActive);
        Assert.Contains($"Connected {sourceNode.DisplayName}.{outputPort.DisplayName}", viewModel.ConnectionHintText);
    }

    [Fact]
    public void ConnectionFlow_StartFromInputPort_DoesNotShowPreview()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 0, 0);
        var inputPort = Assert.Single(node.Inputs);

        viewModel.StartPendingConnection(inputPort);

        Assert.False(viewModel.ShowPreviewConnection);
        Assert.False(viewModel.IsConnectionAnimationActive);
    }

    [Fact]
    public void ConnectionFlow_DeleteConnectionCommand_RemovesConnection()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);
        var sourceNode = viewModel.PlacePaletteNode(paletteNode, 0, 0);
        var targetNode = viewModel.PlacePaletteNode(paletteNode, 220, 0);

        var outputPort = Assert.Single(sourceNode.Outputs);
        var inputPort = Assert.Single(targetNode.Inputs);

        viewModel.StartPendingConnection(outputPort);
        viewModel.HandlePortConnection(outputPort, inputPort);

        var connection = Assert.Single(viewModel.Connections);
        viewModel.DeleteConnectionCommand.Execute(connection);

        Assert.Empty(viewModel.Connections);
    }

    [Fact]
    public void ConnectionFlow_UpdateConnectionTag_StoresTagOnConnection()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);
        var sourceNode = viewModel.PlacePaletteNode(paletteNode, 0, 0);
        var targetNode = viewModel.PlacePaletteNode(paletteNode, 220, 0);

        var outputPort = Assert.Single(sourceNode.Outputs);
        var inputPort = Assert.Single(targetNode.Inputs);

        viewModel.StartPendingConnection(outputPort);
        viewModel.HandlePortConnection(outputPort, inputPort);

        var connection = Assert.Single(viewModel.Connections);
        viewModel.UpdateConnectionTag(connection, "CH1");

        var updated = Assert.Single(viewModel.Connections).Connection;
        Assert.Equal("CH1", updated.Tag);
    }

    [Fact]
    public void ConnectionFlow_CreatedConnectionUsesSourcePortDataSchema()
    {
        var sourceDefinition = new NodeDefinition(
            "vector-source",
            "Vector Source",
            "Test",
            "0.1.0",
            [new PortDefinition(
                "out",
                "Vector Out",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericVector1D)],
            NodeType.Input);
        var sinkDefinition = new NodeDefinition(
            "vector-sink",
            "Vector Sink",
            "Test",
            "0.1.0",
            [new PortDefinition(
                "in",
                "Vector In",
                PortDirection.Input,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.NumericVector1D)],
            NodeType.Output);
        var sourceFactory = new StaticDefinitionNodeFactory(sourceDefinition);
        var sinkFactory = new StaticDefinitionNodeFactory(sinkDefinition);
        var viewModel = new FlowEditorViewModel(
            [sourceFactory, sinkFactory],
            new FlowRunner([sourceFactory, sinkFactory]),
            new ProjectFileService());

        var sourceNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes, node => node.TypeId == sourceDefinition.TypeId), 0, 0);
        var targetNode = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes, node => node.TypeId == sinkDefinition.TypeId), 220, 0);
        var outputPort = Assert.Single(sourceNode.Outputs);
        var inputPort = Assert.Single(targetNode.Inputs);

        viewModel.HandlePortConnection(outputPort, inputPort);

        var connection = Assert.Single(viewModel.Connections).Connection;
        Assert.Equal(PortDataSchema.NumericVector1D, connection.DataSchema);
    }

    [Fact]
    public void DeleteNodeCommand_RemovesSpecifiedNode()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 120, 120);
        Assert.Single(viewModel.Nodes);

        viewModel.DeleteNodeCommand.Execute(node);

        Assert.Empty(viewModel.Nodes);
    }

    [Fact]
    public void PlacePaletteNode_AddsNodeAtCanvasPosition()
    {
        var factory = new TestNodeFactory();
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());
        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);

        viewModel.PlacePaletteNode(paletteNode, 320, 180);

        var node = Assert.Single(viewModel.Nodes);
        Assert.Equal("test.block", node.TypeId);
        Assert.Equal(320, node.X);
        Assert.Equal(180, node.Y);
        Assert.Same(node, viewModel.SelectedNode);
    }

    [Fact]
    public void PlacePaletteNode_AddsDashboardWidgetWhenDefaultIsEnabled()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var factory = new TestNodeFactory(
            dashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 1, GridHeight: 2));
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 320, 180);

        var dashboard = Assert.Single(dashboards);
        var widget = Assert.Single(dashboard.Widgets);
        Assert.Equal("dataprocesses.dashboard.node-block", widget.WidgetType);
        Assert.Equal(0, widget.GridX);
        Assert.Equal(0, widget.GridY);
        Assert.Equal(1, widget.GridWidth);
        Assert.Equal(2, widget.GridHeight);
    }

    [Fact]
    public void PlacePaletteNode_UpdatesDashboardViewModelWidgetsThroughMainViewModel()
    {
        var mainViewModel = new MainViewModel();
        var testSignal = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == "dataprocesses.test-signal");

        mainViewModel.FlowEditor.PlacePaletteNode(testSignal, 320, 180);

        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("dataprocesses.dashboard.node-block", widget.WidgetType);
        Assert.Equal(2, widget.GridWidth);
        Assert.Equal(1, widget.GridHeight);
        Assert.Equal("TestSignal", widget.Title);
    }

    [Fact]
    public void PlacePaletteNode_TriggerNodeCreatesButtonDashboardWidget()
    {
        var mainViewModel = new MainViewModel();
        var trigger = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TriggerBlock.TypeId);

        mainViewModel.FlowEditor.PlacePaletteNode(trigger, 240, 220);

        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal(1, widget.GridWidth);
        Assert.Equal(1, widget.GridHeight);
        Assert.True(widget.IsTriggerButtonContent);
        Assert.Equal("Trigger", widget.Content);
    }

    [Fact]
    public void CameraInputImageDashboardAction_RequestsCaptureWithoutTogglingNode()
    {
        var mainViewModel = new MainViewModel();
        var camera = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == "dataprocesses.input.camera-image");

        var node = mainViewModel.FlowEditor.PlacePaletteNode(camera, 240, 220);
        Assert.Equal("Camera", node.CameraInputImageMode);
        Assert.Equal("Stop", node.CameraInputImagePlayState);
        Assert.True(node.CameraInputImageAutoGain);
        Assert.True(node.CameraWhiteBalanceAuto);
        node.CameraInputImageWidth = 3840;
        node.CameraInputImageHeight = 2160;
        node.CameraInputImageContinuousCapture = true;
        node.CameraInputImageFramesPerSecond = 30;
        node.CameraInputImageMode = "Movie";
        node.CameraInputImagePlayState = "Play";
        node.CameraInputImageMoviePath = "synthetic.mp4";
        node.CameraInputImageMovieWidth = 1280;
        node.CameraInputImageMovieHeight = 720;
        node.CameraInputImageAutoGain = false;
        node.CameraWhiteBalanceAuto = false;
        node.CameraWhiteBalanceTemperature = 5200;
        Assert.True(node.IsCameraInputImageMovieMode);
        Assert.False(node.IsCameraInputImageCameraMode);
        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.True(widget.IsTriggerButtonContent);
        Assert.Equal("Capture", widget.Content);

        mainViewModel.FlowEditor.TriggerNodeById(node.Id);

        using var settings = JsonDocument.Parse(node.BuildRuntimeSettingsJson(1));
        Assert.Equal(1, settings.RootElement.GetProperty("manualTriggerNonce").GetInt64());
        Assert.Equal(0, settings.RootElement.GetProperty("deviceIndex").GetInt32());
        Assert.Equal(3840, settings.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(2160, settings.RootElement.GetProperty("height").GetInt32());
        Assert.True(settings.RootElement.GetProperty("continuousCapture").GetBoolean());
        Assert.Equal(30, settings.RootElement.GetProperty("fps").GetDouble());
        Assert.Equal("Movie", settings.RootElement.GetProperty("mode").GetString());
        Assert.True(settings.RootElement.GetProperty("isPlay").GetBoolean());
        Assert.Equal("synthetic.mp4", settings.RootElement.GetProperty("moviePath").GetString());
        Assert.Equal(1280, settings.RootElement.GetProperty("movieWidth").GetInt32());
        Assert.Equal(720, settings.RootElement.GetProperty("movieHeight").GetInt32());
        Assert.False(settings.RootElement.GetProperty("autoGain").GetBoolean());
        Assert.False(settings.RootElement.GetProperty("isWhiteBalanceAuto").GetBoolean());
        Assert.Equal(5200, settings.RootElement.GetProperty("whiteBalanceTemperature").GetDouble());
    }

    [Fact]
    public void PlacePaletteNode_MovieInputImageInitializesInspectableFps()
    {
        var mainViewModel = new MainViewModel();
        var movie = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == "dataprocesses.input.movie-image");

        var node = mainViewModel.FlowEditor.PlacePaletteNode(movie, 240, 220);
        node.MovieInputImageFramesPerSecond = 24;
        node.MovieInputImageWidth = 1280;
        node.MovieInputImageHeight = 720;

        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(string.Empty, settings.RootElement.GetProperty("moviePath").GetString());
        Assert.Equal(24, settings.RootElement.GetProperty("fps").GetDouble());
        Assert.Equal(1280, settings.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(720, settings.RootElement.GetProperty("height").GetInt32());
        Assert.True(settings.RootElement.GetProperty("isPlay").GetBoolean());
    }

    [Fact]
    public void PlacePaletteNode_TestSignalNodeCreatesOnOffButtonDashboardWidget()
    {
        var mainViewModel = new MainViewModel();
        var testSignal = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);

        mainViewModel.FlowEditor.PlacePaletteNode(testSignal, 260, 220);

        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.True(widget.IsTriggerButtonContent);
        Assert.Equal("ON", widget.Content);
    }

    [Fact]
    public void PlacePaletteNode_TestSignalVecNodeInitializesOneShotDefaults()
    {
        var mainViewModel = new MainViewModel();
        var testSignalVec = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalOutputBlock.TypeId);

        var node = mainViewModel.FlowEditor.PlacePaletteNode(testSignalVec, 260, 220);
        node.TestSignalOutputFormat = "Vector";

        Assert.Equal("oneShot", node.TestSignalWaveType);
        Assert.Equal(10.0, node.TestSignalFrequencyHertz);
        Assert.Equal(16, node.TestSignalVectorLength);
        Assert.True(node.TestSignalIsEnabled);
    }

    [Fact]
    public void PlacePaletteNode_TestSignalImgNodeInitializesImageDefaults()
    {
        var mainViewModel = new MainViewModel();
        var testSignalImg = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalOutputBlock.TypeId);

        var node = mainViewModel.FlowEditor.PlacePaletteNode(testSignalImg, 260, 220);
        node.TestSignalOutputFormat = "Image";

        Assert.Equal("number", node.TestSignalImageType);
        Assert.Equal("mono", node.TestSignalImageMode);
        Assert.Equal(1.0, node.TestSignalImageFrequencyHertz);
        Assert.Equal(100, node.TestSignalImageWidth);
        Assert.Equal(100, node.TestSignalImageHeight);
    }

    [Fact]
    public void PlacePaletteNode_Wave2BreathInitializesInspectableDefaults()
    {
        var mainViewModel = new MainViewModel();
        var breathSt = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == Wave2BreathBlock.TypeId);

        var node = mainViewModel.FlowEditor.PlacePaletteNode(breathSt, 260, 220);

        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("breathBelt", settings.RootElement.GetProperty("method").GetString());
        Assert.True(settings.RootElement.GetProperty("emitAnomalyEvents").GetBoolean());
        Assert.Equal(0.55, settings.RootElement.GetProperty("peakThresholdFraction").GetDouble());
        Assert.Equal(0.75, settings.RootElement.GetProperty("coughSpikeThresholdFraction").GetDouble());
    }

    [Fact]
    public void PlacePaletteNode_TextOutputNodeIsShownOnDashboardByDefault()
    {
        var mainViewModel = new MainViewModel();
        var streamOutput = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputTSBlock.TypeId);

        mainViewModel.FlowEditor.PlacePaletteNode(streamOutput, 260, 220);

        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("TextOut", widget.Title);
        Assert.Equal(3, widget.GridWidth);
        Assert.Equal(3, widget.GridHeight);
    }

    [Fact]
    public void TriggerNodeById_TogglesTestSignalSettingsAndDashboardLabel()
    {
        var mainViewModel = new MainViewModel();
        var testSignalPaletteNode = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);

        var node = mainViewModel.FlowEditor.PlacePaletteNode(testSignalPaletteNode, 260, 220);
        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("ON", widget.Content);

        mainViewModel.FlowEditor.TriggerNodeById(node.Id);

        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.False(settings.RootElement.GetProperty("isEnabled").GetBoolean());
        var refreshedWidget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("OFF", refreshedWidget.Content);
    }

    [Fact]
    public void TriggerNodeById_TogglesTestSignalVecSettingsAndDashboardLabel()
    {
        var mainViewModel = new MainViewModel();
        var testSignalVecPaletteNode = mainViewModel.FlowEditor.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalOutputBlock.TypeId);

        var node = mainViewModel.FlowEditor.PlacePaletteNode(testSignalVecPaletteNode, 260, 220);
        node.TestSignalOutputFormat = "Vector";
        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("ON", widget.Content);

        mainViewModel.FlowEditor.TriggerNodeById(node.Id);

        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.False(settings.RootElement.GetProperty("isEnabled").GetBoolean());
        var refreshedWidget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.Equal("OFF", refreshedWidget.Content);
    }

    [Fact]
    public void PlacePaletteNode_PlacesDashboardWidgetWithoutOverlap()
    {
        IReadOnlyList<DashboardDocument> dashboards =
        [
            new DashboardDocument(
                Guid.NewGuid(),
                "Monitor",
                [new DashboardWidget(Guid.NewGuid(), "existing", 0, 0, 1, 2)]),
        ];
        var factory = new TestNodeFactory(
            dashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 1, GridHeight: 2));
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 320, 180);

        var widget = Assert.Single(Assert.Single(dashboards).Widgets, widget => widget.WidgetType == "dataprocesses.dashboard.node-block");
        Assert.Equal(1, widget.GridX);
        Assert.Equal(0, widget.GridY);
    }

    [Fact]
    public void CanvasNodeSettings_UpdateDashboardWidgetWithoutOverwritingDashboardSize()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var factory = new TestNodeFactory(
            dashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 1, GridHeight: 2));
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var node = viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 320, 180);
        var firstWidget = Assert.Single(Assert.Single(dashboards).Widgets);
        dashboards = [Assert.Single(dashboards) with
        {
            Widgets = [firstWidget with { GridWidth = 4, GridHeight = 3 }],
        }];

        node.Name = "Renamed source";
        node.IsEnabled = false;

        var widget = Assert.Single(Assert.Single(dashboards).Widgets);
        Assert.Equal(4, widget.GridWidth);
        Assert.Equal(3, widget.GridHeight);
        using var document = JsonDocument.Parse(widget.SettingsJson);
        Assert.Equal("Renamed source", document.RootElement.GetProperty("title").GetString());
        Assert.False(document.RootElement.GetProperty("isSourceNodeEnabled").GetBoolean());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesTestSignalSettingsJsonFromTypedInspectorProperties()
    {
        var factory = new TestNodeFactory("dataprocesses.test-signal", "Test Signal", NodeType.Input);
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", factory.Definition.TypeId, 0, 0, "{}"),
            factory.Definition);

        node.TestSignalWaveType = "square";
        node.TestSignalFrequencyHertz = 25.5;
        node.TestSignalSamplePeriodMilliseconds = 0.5;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("square", document.RootElement.GetProperty("waveType").GetString());
        Assert.Equal(25.5, document.RootElement.GetProperty("frequency").GetDouble());
        Assert.Equal(0.5, document.RootElement.GetProperty("samplePeriodMillis").GetDouble());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesTestSignalFSSettingsJsonFromTypedInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalFSBlock.TypeId, 0, 0, "{}"),
            TestSignalFSBlock.Definition);

        Assert.True(node.IsTestSignalFSNode);
        Assert.True(node.IsTestSignalInspectorNode);
        Assert.Contains("square", node.TestSignalWaveTypes);
        node.TestSignalWaveType = "square";
        node.TestSignalFSFrequencyHertz = 1_000;
        node.TestSignalFSPeakIntensity = 2.5;
        node.TestSignalFSSampleRateHertz = 48_000;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("square", document.RootElement.GetProperty("waveType").GetString());
        Assert.Equal(1_000, document.RootElement.GetProperty("frequency").GetDouble());
        Assert.Equal(2.5, document.RootElement.GetProperty("peakIntensity").GetDouble());
        Assert.Equal(48_000, document.RootElement.GetProperty("sampleRateHertz").GetInt32());

        node.TestSignalFSSampleRateHertz = 1_000;
        Assert.Equal(500.0, node.TestSignalFSNyquistFrequencyHertz);
        Assert.Equal(500.0, node.TestSignalFSFrequencyHertz);
        using var adjustedSettings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(500.0, adjustedSettings.RootElement.GetProperty("frequency").GetDouble());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesMicInputFSSettingsJsonFromTypedInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("mic-1", MicInputFSBlock.TypeId, 0, 0, "{}"),
            MicInputFSBlock.Definition);

        Assert.True(node.IsMicInputFSNode);
        Assert.True(node.IsSignalInspectorNode);
        node.MicInputFSSampleRateHertz = 48_000;
        node.MicInputFSChannelMode = "Right";

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(48_000, document.RootElement.GetProperty("sampleRateHertz").GetInt32());
        Assert.Equal("Right", document.RootElement.GetProperty("channelMode").GetString());
    }

    [Fact]
    public void AudioOutFSDashboardControlsToggleMuteAndRecordingWithoutChangingInspectorPaths()
    {
        var mainViewModel = new MainViewModel();
        var audioOutPaletteNode = mainViewModel.FlowEditor.Palette.FilteredNodes
            .Single(node => node.TypeId == AudioOutFSBlock.TypeId);
        var audioOutNode = mainViewModel.FlowEditor.PlacePaletteNode(audioOutPaletteNode, 120, 120);
        audioOutNode.AudioOutFSRecordingFolder = Path.Combine(Path.GetTempPath(), "DataProcessesAudioTests");
        audioOutNode.AudioOutFSFileNamePrefix = "meeting";

        var widget = Assert.Single(mainViewModel.Dashboard.Widgets);
        Assert.True(widget.IsAudioOutputContent);
        Assert.False(widget.IsAudioOutputMuted);
        Assert.False(widget.IsAudioOutputRecording);
        Assert.Equal("Mute", widget.AudioOutputMuteButtonLabel);
        Assert.Equal("Start Recording", widget.AudioOutputRecordButtonLabel);

        mainViewModel.Dashboard.RequestAudioOutputMuteToggle(audioOutNode.Id);
        mainViewModel.Dashboard.RequestAudioOutputRecordingToggle(audioOutNode.Id);

        Assert.True(audioOutNode.AudioOutFSIsMuted);
        Assert.True(audioOutNode.AudioOutFSIsRecording);
        Assert.True(widget.IsAudioOutputMuted);
        Assert.True(widget.IsAudioOutputRecording);
        Assert.Equal("Unmute", widget.AudioOutputMuteButtonLabel);
        Assert.Equal("Stop Recording", widget.AudioOutputRecordButtonLabel);

        using var settings = JsonDocument.Parse(audioOutNode.SettingsJson);
        Assert.Equal(Path.Combine(Path.GetTempPath(), "DataProcessesAudioTests"), settings.RootElement.GetProperty("recordingFolder").GetString());
        Assert.Equal("meeting", settings.RootElement.GetProperty("fileNamePrefix").GetString());
    }

    [Fact]
    public async Task RunAsync_ResetsAudioOutputMuteAndRecordingToggles()
    {
        var mainViewModel = new MainViewModel();
        var audioOutPaletteNode = mainViewModel.FlowEditor.Palette.FilteredNodes
            .Single(node => node.TypeId == AudioOutFSBlock.TypeId);
        var audioOutNode = mainViewModel.FlowEditor.PlacePaletteNode(audioOutPaletteNode, 120, 120);
        mainViewModel.Dashboard.RequestAudioOutputMuteToggle(audioOutNode.Id);
        mainViewModel.Dashboard.RequestAudioOutputRecordingToggle(audioOutNode.Id);
        Assert.True(audioOutNode.AudioOutFSIsMuted);
        Assert.True(audioOutNode.AudioOutFSIsRecording);

        var runTask = mainViewModel.FlowEditor.StartExecutionAsync(debugMode: false);
        try
        {
            var resetDeadline = DateTimeOffset.UtcNow.AddSeconds(2);
            while ((audioOutNode.AudioOutFSIsMuted || audioOutNode.AudioOutFSIsRecording)
                   && DateTimeOffset.UtcNow < resetDeadline)
            {
                await Task.Delay(10);
            }
        }
        finally
        {
            mainViewModel.FlowEditor.StopExecution();
            await runTask;
        }

        Assert.False(audioOutNode.AudioOutFSIsMuted);
        Assert.False(audioOutNode.AudioOutFSIsRecording);
    }

    [Fact]
    public async Task RunAsync_PacesFastStreamFramesForAudioOutputDuration()
    {
        var audioFrameCount = 0;
        INodeFactory[] factories =
        [
            new TestSignalFSNodeFactory(),
            new AudioOutFSNodeFactory((_, _, _) => Interlocked.Increment(ref audioFrameCount)),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        var signalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId);
        var audioPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == AudioOutFSBlock.TypeId);
        var signalNode = viewModel.PlacePaletteNode(signalPaletteNode, 120, 120);
        var audioNode = viewModel.PlacePaletteNode(audioPaletteNode, 440, 120);
        signalNode.ShowOnDashboard = false;
        audioNode.ShowOnDashboard = false;

        var sourcePort = signalNode.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId);
        var targetPort = audioNode.Inputs.Single(port => port.Id == AudioOutFSBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await Task.Delay(200);
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        Assert.True(Volatile.Read(ref audioFrameCount) > 5);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesTestSignalVecSettingsJsonFromTypedInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalVecBlock.TypeId, 0, 0, "{}"),
            TestSignalVecBlock.Definition);

        node.TestSignalFrequencyHertz = 12.5;
        node.TestSignalVectorLength = 24;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(12.5, document.RootElement.GetProperty("frequency").GetDouble());
        Assert.Equal(24, document.RootElement.GetProperty("length").GetInt32());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesWave2BreathSettingsJsonFromTypedInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", Wave2BreathBlock.TypeId, 0, 0, "{}"),
            Wave2BreathBlock.Definition);

        node.Wave2BreathDetectionMethod = "ledOxygen";
        node.Wave2BreathEmitAnomalyEvents = false;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("ledOxygen", document.RootElement.GetProperty("method").GetString());
        Assert.False(document.RootElement.GetProperty("emitAnomalyEvents").GetBoolean());
        Assert.Equal(["breathBelt", "ledOxygen"], node.Wave2BreathDetectionMethods);
    }

    [Fact]
    public void CanvasNodeViewModel_TestSignalVec_DefaultWaveTypeAndOptions()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalVecBlock.TypeId, 0, 0, "{}"),
            TestSignalVecBlock.Definition);

        Assert.Equal("oneShot", node.TestSignalWaveType);
        Assert.Equal(["oneShot", "sine"], node.TestSignalWaveTypes);
    }

    [Fact]
    public void CanvasNodeViewModel_TestSignalVec_WaveTypeNullDefaultsToOneShot()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalVecBlock.TypeId, 0, 0, "{}"),
            TestSignalVecBlock.Definition);

        node.TestSignalWaveType = null!;

        Assert.Equal("oneShot", node.TestSignalWaveType);
        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("oneShot", settings.RootElement.GetProperty("waveType").GetString());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesTestSignalImgSettingsFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalImgBlock.TypeId, 0, 0, "{}"),
            TestSignalImgBlock.Definition);

        node.TestSignalImageType = "circle";
        node.TestSignalImageMode = "color";
        node.TestSignalImageFrequencyHertz = 2.5;
        node.TestSignalImageWidth = 320;
        node.TestSignalImageHeight = 240;

        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("circle", settings.RootElement.GetProperty("type").GetString());
        Assert.Equal("color", settings.RootElement.GetProperty("kind").GetString());
        Assert.Equal(2.5, settings.RootElement.GetProperty("frequency").GetDouble());
        Assert.Equal(320, settings.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(240, settings.RootElement.GetProperty("height").GetInt32());
    }

    [Fact]
    public void CanvasNodeViewModel_TestSignalImg_DefaultTypeAndOptions()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TestSignalImgBlock.TypeId, 0, 0, "{}"),
            TestSignalImgBlock.Definition);

        Assert.Equal("number", node.TestSignalImageType);
        Assert.Equal(["number", "circle"], node.TestSignalImageTypes);
    }

    [Fact]
    public void CanvasNodeViewModel_BuildRuntimeSettingsJson_InjectsTriggerSessionAndManualNonce()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", TriggerBlock.TypeId, 0, 0, "{}"),
            TriggerBlock.Definition);

        node.RequestTriggerNow();
        node.RequestTriggerNow();

        var runtimeSettingsJson = node.BuildRuntimeSettingsJson(42);

        Assert.Equal("{}", node.SettingsJson);
        using var document = JsonDocument.Parse(runtimeSettingsJson);
        Assert.Equal(42, document.RootElement.GetProperty("executionSessionId").GetInt64());
        Assert.Equal(2, document.RootElement.GetProperty("manualTriggerNonce").GetInt64());
    }

    [Fact]
    public void CsvInput_OutputCountChange_UpdatesVisiblePortsAndDropsHiddenConnections()
    {
        INodeFactory[] factories =
        [
            new CsvInputNodeFactory(),
            new StreamOutputTSNodeFactory(),
        ];

        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        var csvInputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == CsvInputBlock.TypeId);
        var streamOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputTSBlock.TypeId);

        var csvInputNode = viewModel.PlacePaletteNode(csvInputPaletteNode, 100, 100);
        var streamOutputNode1 = viewModel.PlacePaletteNode(streamOutputPaletteNode, 380, 80);
        var streamOutputNode2 = viewModel.PlacePaletteNode(streamOutputPaletteNode, 380, 200);

        var stream1 = csvInputNode.Outputs.Single(port => port.Id == CsvInputBlock.GetStreamPortId(1));
        var stream2 = csvInputNode.Outputs.Single(port => port.Id == CsvInputBlock.GetStreamPortId(2));
        var target1 = Assert.Single(streamOutputNode1.Inputs);
        var target2 = Assert.Single(streamOutputNode2.Inputs);

        viewModel.StartPendingConnection(stream1);
        viewModel.HandlePortConnection(stream1, target1);
        viewModel.StartPendingConnection(stream2);
        viewModel.HandlePortConnection(stream2, target2);

        Assert.Equal(2, viewModel.Connections.Count);

        csvInputNode.CsvInputOutputCount = 1;

        var visibleOutput = Assert.Single(csvInputNode.Outputs);
        Assert.Equal(CsvInputBlock.GetStreamPortId(1), visibleOutput.Id);
        var remainingConnection = Assert.Single(viewModel.Connections);
        Assert.Equal(CsvInputBlock.GetStreamPortId(1), remainingConnection.Connection.SourcePortId);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesSerialInputTSSettingsFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", SerialInputTSBlock.TypeId, 0, 0, "{}"),
            SerialInputTSBlock.Definition);

        node.SerialInputTSComPortName = "COM77";
        node.SerialInputTSBaudRate = 230400;
        node.SerialInputTSChannelCount = 3;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("COM77", document.RootElement.GetProperty("comPortName").GetString());
        Assert.Equal(230400, document.RootElement.GetProperty("baudRate").GetInt32());
        Assert.Equal(3, document.RootElement.GetProperty("channelCount").GetInt32());
        Assert.Contains("COM77", node.SerialInputTSComPorts, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesSerialInputVectorSettingsFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", SerialInputVectorBlock.TypeId, 0, 0, "{}"),
            SerialInputVectorBlock.Definition);

        node.SerialInputVectorComPortName = "COM88";
        node.SerialInputVectorBaudRate = 230400;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("COM88", document.RootElement.GetProperty("comPortName").GetString());
        Assert.Equal(230400, document.RootElement.GetProperty("baudRate").GetInt32());
        Assert.Contains("COM88", node.SerialInputTSComPorts, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesBleInputSettingsFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", BleInputBlock.TypeId, 0, 0, "{}"),
            BleInputBlock.Definition);

        node.BleInputDeviceId = "ble-device-1";
        node.BleInputDeviceName = "Arduino Nano 33 BLE";
        node.BleInputAutoConnect = false;
        node.BleInputServiceUuid = "0000180d-0000-1000-8000-00805f9b34fb";
        node.BleInputNotifyCharacteristicUuid = "00002a37-0000-1000-8000-00805f9b34fb";
        node.BleInputChannelCount = 3;
        node.BleInputTimeoutMilliseconds = 2500;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("ble-device-1", document.RootElement.GetProperty("deviceId").GetString());
        Assert.Equal("Arduino Nano 33 BLE", document.RootElement.GetProperty("deviceName").GetString());
        Assert.False(document.RootElement.GetProperty("autoConnect").GetBoolean());
        Assert.Equal("0000180d-0000-1000-8000-00805f9b34fb", document.RootElement.GetProperty("serviceUuid").GetString());
        Assert.Equal("00002a37-0000-1000-8000-00805f9b34fb", document.RootElement.GetProperty("notifyCharacteristicUuid").GetString());
        Assert.Equal(3, document.RootElement.GetProperty("channelCount").GetInt32());
        Assert.Equal(2500, document.RootElement.GetProperty("timeoutMilliseconds").GetInt32());
        Assert.Contains(node.BleInputDeviceChoices, choice => string.Equals(choice.DeviceId, "ble-device-1", StringComparison.Ordinal));
    }

    [Fact]
    public void CanvasNodeViewModel_SelectsBleInputDeviceChoiceIntoPersistedSettings()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", BleInputBlock.TypeId, 0, 0, "{}"),
            BleInputBlock.Definition)
        {
            BleInputDeviceId = "ble-device-1",
            BleInputDeviceName = "Arduino Nano 33 BLE",
        };

        node.BleInputSelectedDevice = node.BleInputDeviceChoices.Single();

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("ble-device-1", document.RootElement.GetProperty("deviceId").GetString());
        Assert.Equal("Arduino Nano 33 BLE", document.RootElement.GetProperty("deviceName").GetString());
    }

    [Fact]
    public void CanvasNodeViewModel_ResetBleInputNordicUuids_RestoresDefaultUuids()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", BleInputBlock.TypeId, 0, 0, "{}"),
            BleInputBlock.Definition)
        {
            BleInputServiceUuid = "0000180d-0000-1000-8000-00805f9b34fb",
            BleInputNotifyCharacteristicUuid = "00002a37-0000-1000-8000-00805f9b34fb",
        };

        node.BleInputResetUuidsCommand.Execute(null);

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(BleInputTSSettings.NordicUartServiceUuid, document.RootElement.GetProperty("serviceUuid").GetString());
        Assert.Equal(BleInputTSSettings.NordicUartTxCharacteristicUuid, document.RootElement.GetProperty("notifyCharacteristicUuid").GetString());
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesBleInputVectorSettingsFromInspectorProperties()
    {
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", BleInputBlock.TypeId, 0, 0, "{}"),
            BleInputBlock.Definition);
        node.SetBleInputOutputSchema(PortDataSchema.NumericVector1D);

        node.BleInputDeviceId = "ble-vector-device-1";
        node.BleInputDeviceName = "Arduino IMU BLE";
        node.BleInputAutoConnect = false;
        node.BleInputServiceUuid = "0000180d-0000-1000-8000-00805f9b34fb";
        node.BleInputNotifyCharacteristicUuid = "00002a37-0000-1000-8000-00805f9b34fb";
        node.BleInputTimeoutMilliseconds = 2500;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal("ble-vector-device-1", document.RootElement.GetProperty("deviceId").GetString());
        Assert.Equal("Arduino IMU BLE", document.RootElement.GetProperty("deviceName").GetString());
        Assert.False(document.RootElement.GetProperty("autoConnect").GetBoolean());
        Assert.Equal("0000180d-0000-1000-8000-00805f9b34fb", document.RootElement.GetProperty("serviceUuid").GetString());
        Assert.Equal("00002a37-0000-1000-8000-00805f9b34fb", document.RootElement.GetProperty("notifyCharacteristicUuid").GetString());
        Assert.Equal(2500, document.RootElement.GetProperty("timeoutMilliseconds").GetInt32());
        Assert.True(node.IsBleInputNode);
        Assert.True(node.IsBleInputVectorNode);
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, true, false, false)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, false, true, false)]
    [InlineData(PortDataSchema.NumericVector1D, false, false, true)]
    public void ConnectingBleInputToReceiverSelectsMatchingOutputSchema(
        PortDataSchema schema,
        bool isTimeSeries,
        bool isFixedRate,
        bool isVector)
    {
        var bleFactory = new BleInputNodeFactory();
        var receiverFactory = new StaticDefinitionNodeFactory(new NodeDefinition(
            $"receiver.{schema}",
            "Receiver",
            "Test",
            "0.1.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: schema)]));
        INodeFactory[] factories = [bleFactory, receiverFactory];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());
        var source = viewModel.PlacePaletteNode(
            Assert.Single(viewModel.Palette.FilteredNodes, node => node.TypeId == BleInputBlock.TypeId),
            0,
            0);
        var receiver = viewModel.PlacePaletteNode(
            Assert.Single(viewModel.Palette.FilteredNodes, node => node.TypeId == receiverFactory.Definition.TypeId),
            220,
            0);

        viewModel.HandlePortConnection(Assert.Single(source.Outputs), Assert.Single(receiver.Inputs));

        Assert.Equal(schema, Assert.Single(viewModel.Connections).Connection.DataSchema);
        Assert.Equal(isTimeSeries, source.IsBleInputTSNode);
        Assert.Equal(isFixedRate, source.IsBleInputFSNode);
        Assert.Equal(isVector, source.IsBleInputVectorNode);
    }

    [Fact]
    public async Task RunAsync_UpdatesDashboardWidgetContentFromLastFastStreamOutput()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var frame = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 1_000_000,
            ChannelNames: ["signal"],
            Samples: [new double[] { 0, 0.5, 1.0 }.AsMemory()],
            SequenceNumber: 0);
        var factory = new TestNodeFactory(
            dashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 1, GridHeight: 2),
            packetToEmit: frame);
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 320, 180);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "0.5");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var widget = Assert.Single(Assert.Single(dashboards).Widgets);
        using var document = JsonDocument.Parse(widget.SettingsJson);
        Assert.Equal("text", document.RootElement.GetProperty("contentKind").GetString());
        var content = document.RootElement.GetProperty("content").GetString();
        var displayText = document.RootElement.GetProperty("displayData").GetProperty("text").GetString();
        Assert.Contains("millis,value", content, StringComparison.Ordinal);
        Assert.Contains("0.5", content, StringComparison.Ordinal);
        Assert.Equal(content, displayText);
    }

    [Fact]
    public async Task RunAsync_DoesNotRenderFastStreamTextIntoTestSignalDashboardWidget()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalNodeFactory(),
            new StreamOutputTSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var testSignalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);
        var streamOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputTSBlock.TypeId);

        var testSignalNode = viewModel.PlacePaletteNode(testSignalPaletteNode, 120, 120);
        var streamOutputNode = viewModel.PlacePaletteNode(streamOutputPaletteNode, 440, 120);

        streamOutputNode.ShowOnDashboard = true;
        streamOutputNode.TextOutputDebugMode = true;

        var sourcePort = testSignalNode.Outputs.Single(port => port.Id == TestSignalBlock.StreamOutputPortId);
        var targetPort = streamOutputNode.Inputs.Single(port => port.Id == StreamOutputTSBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "millis,value");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var testSignalWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == testSignalNode.Id);
        var streamOutputWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == streamOutputNode.Id);

        using var testSignalSettings = JsonDocument.Parse(testSignalWidget.SettingsJson);
        Assert.Equal("button-trigger", testSignalSettings.RootElement.GetProperty("contentKind").GetString());
        Assert.Equal("ON", testSignalSettings.RootElement.GetProperty("content").GetString());

        using var streamOutputSettings = JsonDocument.Parse(streamOutputWidget.SettingsJson);
        Assert.Equal("text", streamOutputSettings.RootElement.GetProperty("contentKind").GetString());
        var streamContent = streamOutputSettings.RootElement.GetProperty("content").GetString();
        Assert.Contains("millis,value", streamContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_StreamOutputFSDashboardShowsFrequencyAndDashboardRateSamples()
    {
        var mainViewModel = new MainViewModel();
        mainViewModel.Dashboard.DashboardFramesPerSecond = 30;
        var viewModel = mainViewModel.FlowEditor;

        var testSignalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalOutputBlock.TypeId);
        var streamOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TextOutputBlock.TypeId);
        var testSignalNode = viewModel.PlacePaletteNode(testSignalPaletteNode, 120, 120);
        testSignalNode.TestSignalOutputFormat = "FS";
        testSignalNode.TestSignalFSSampleRateHertz = 1_000;
        var streamOutputNode = viewModel.PlacePaletteNode(streamOutputPaletteNode, 440, 120);
        streamOutputNode.ShowOnDashboard = true;
        streamOutputNode.TextOutputDebugMode = true;

        var sourcePort = testSignalNode.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId);
        var targetPort = streamOutputNode.Inputs.Single(port => port.Id == TextOutputBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(mainViewModel.Dashboard.GetDocuments, "Frequency: 1000 Hz");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var widget = Assert.Single(
            Assert.Single(mainViewModel.Dashboard.GetDocuments()).Widgets,
            widget => widget.SourcePortId == streamOutputNode.Id);
        using var settings = JsonDocument.Parse(widget.SettingsJson);
        var content = settings.RootElement.GetProperty("content").GetString();
        Assert.Contains("Frequency: 1000 Hz", content, StringComparison.Ordinal);
        Assert.True(settings.RootElement.GetProperty("supportsAutoScroll").GetBoolean());
        Assert.Equal(content, settings.RootElement.GetProperty("displayData").GetProperty("text").GetString());
        var signalLine = Assert.Single(
            content!.Split(Environment.NewLine),
            static line => line.StartsWith("signal:", StringComparison.Ordinal));
        Assert.Equal(8, signalLine.Split(',').Length);
    }

    [Fact]
    public async Task RunAsync_DashboardUpdatesRespectConfiguredFrameRate()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var dashboardUpdateCount = 0;
        var clock = new ManualTimeProvider();
        INodeFactory[] factories =
        [
            new TestSignalFSNodeFactory(),
            new StreamOutputFSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents =>
            {
                dashboards = documents;
                Interlocked.Increment(ref dashboardUpdateCount);
            },
            getDashboardFramesPerSecond: () => 10,
            dashboardTimeProvider: clock);

        var sourcePaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId);
        var sinkPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputFSBlock.TypeId);
        var sourceNode = viewModel.PlacePaletteNode(sourcePaletteNode, 120, 120);
        sourceNode.TestSignalFSSampleRateHertz = 1_000;
        var sinkNode = viewModel.PlacePaletteNode(sinkPaletteNode, 440, 120);
        sourceNode.ShowOnDashboard = false;
        sinkNode.ShowOnDashboard = true;

        var sourcePort = sourceNode.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId);
        var targetPort = sinkNode.Inputs.Single(port => port.Id == StreamOutputFSBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "Frequency: 1000 Hz");
            var initialUpdateCount = Volatile.Read(ref dashboardUpdateCount);

            await Task.Delay(250);
            Assert.Equal(initialUpdateCount, Volatile.Read(ref dashboardUpdateCount));

            clock.Advance(TimeSpan.FromMilliseconds(100));
            var deadline = DateTimeOffset.UtcNow.AddSeconds(2);
            while (Volatile.Read(ref dashboardUpdateCount) == initialUpdateCount && DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            Assert.True(Volatile.Read(ref dashboardUpdateCount) > initialUpdateCount);
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }
    }

    [Fact]
    public async Task RunAsync_DashboardUpdateAcceptsPassArrivingSlightlyEarly()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var dashboardUpdateCount = 0;
        var clock = new ManualTimeProvider();
        INodeFactory[] factories =
        [
            new TestSignalFSNodeFactory(),
            new StreamOutputFSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents =>
            {
                dashboards = documents;
                Interlocked.Increment(ref dashboardUpdateCount);
            },
            getDashboardFramesPerSecond: () => 10,
            dashboardTimeProvider: clock);

        var sourceNode = viewModel.PlacePaletteNode(
            viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId), 120, 120);
        sourceNode.TestSignalFSSampleRateHertz = 1_000;
        var sinkNode = viewModel.PlacePaletteNode(
            viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputFSBlock.TypeId), 440, 120);
        sourceNode.ShowOnDashboard = false;
        sinkNode.ShowOnDashboard = true;
        viewModel.HandlePortConnection(
            sourceNode.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId),
            sinkNode.Inputs.Single(port => port.Id == StreamOutputFSBlock.InputPortId));

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "Frequency: 1000 Hz");
            var initialUpdateCount = Volatile.Read(ref dashboardUpdateCount);

            // 90 ms is within the tolerance of a 100 ms Dashboard period, so the refresh must not be dropped.
            clock.Advance(TimeSpan.FromMilliseconds(90));
            var deadline = DateTimeOffset.UtcNow.AddSeconds(2);
            while (Volatile.Read(ref dashboardUpdateCount) == initialUpdateCount && DateTimeOffset.UtcNow < deadline)
            {
                await Task.Delay(10);
            }

            Assert.True(Volatile.Read(ref dashboardUpdateCount) > initialUpdateCount);
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private long timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => timestamp;

        public void Advance(TimeSpan elapsed) => timestamp += elapsed.Ticks;
    }

    [Fact]
    public async Task RunAsync_UpdatesDashboardWidgetContentForStreamOutputVector()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalVecNodeFactory(),
            new StreamOutputVectorNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var testSignalVecPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalVecBlock.TypeId);
        var streamOutputVectorPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputVectorBlock.TypeId);

        var testSignalVecNode = viewModel.PlacePaletteNode(testSignalVecPaletteNode, 120, 120);
        var streamOutputVectorNode = viewModel.PlacePaletteNode(streamOutputVectorPaletteNode, 440, 120);

        streamOutputVectorNode.ShowOnDashboard = true;

        var sourcePort = testSignalVecNode.Outputs.Single(port => port.Id == TestSignalVecBlock.StreamOutputPortId);
        var targetPort = streamOutputVectorNode.Inputs.Single(port => port.Id == StreamOutputVectorBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "millis,v0,v1");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var streamOutputWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == streamOutputVectorNode.Id);

        using var streamOutputSettings = JsonDocument.Parse(streamOutputWidget.SettingsJson);
        Assert.Equal("text", streamOutputSettings.RootElement.GetProperty("contentKind").GetString());
        var streamContent = streamOutputSettings.RootElement.GetProperty("content").GetString();
        Assert.Contains("millis,v0,v1", streamContent, StringComparison.Ordinal);
        Assert.Contains("0,1.0,0.0", streamContent, StringComparison.Ordinal);
        Assert.Contains(",0.0,0.0,0.0", streamContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_PublishesLiveImagesWithoutPixelJsonUntilStop()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var publishedNodeIds = new List<string>();
        INodeFactory[] factories =
        [
            new TestSignalImgNodeFactory(),
            new ImageOutputNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents,
            publishDashboardImage: (nodeId, _) =>
            {
                lock (publishedNodeIds)
                {
                    publishedNodeIds.Add(nodeId);
                }

                return dashboards.SelectMany(static dashboard => dashboard.Widgets).Any(widget => widget.SourcePortId == nodeId);
            });

        var source = viewModel.PlacePaletteNode(
            viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalImgBlock.TypeId), 120, 120);
        var imageOutput = viewModel.PlacePaletteNode(
            viewModel.Palette.FilteredNodes.Single(node => node.TypeId == ImageOutputBlock.TypeId), 440, 120);
        source.ShowOnDashboard = false;
        viewModel.HandlePortConnection(
            source.Outputs.Single(port => port.Id == TestSignalImgBlock.StreamOutputPortId),
            imageOutput.Inputs.Single(port => port.Id == ImageOutputBlock.InputPortId));

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            var deadline = DateTimeOffset.UtcNow.AddSeconds(5);
            while (DateTimeOffset.UtcNow < deadline)
            {
                lock (publishedNodeIds)
                {
                    if (publishedNodeIds.Count >= 2)
                    {
                        break;
                    }
                }

                await Task.Delay(10);
            }

            lock (publishedNodeIds)
            {
                Assert.True(publishedNodeIds.Count >= 2);
                Assert.All(publishedNodeIds, nodeId => Assert.Equal(imageOutput.Id, nodeId));
            }

            var liveWidget = Assert.Single(Assert.Single(dashboards).Widgets, widget => widget.SourcePortId == imageOutput.Id);
            using var liveSettings = JsonDocument.Parse(liveWidget.SettingsJson);
            var liveImage = liveSettings.RootElement.GetProperty("displayData").GetProperty("image");
            Assert.Equal(100, liveImage.GetProperty("width").GetInt32());
            Assert.False(liveImage.TryGetProperty("pixelsBase64", out _));
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var storedWidget = Assert.Single(Assert.Single(dashboards).Widgets, widget => widget.SourcePortId == imageOutput.Id);
        using var storedSettings = JsonDocument.Parse(storedWidget.SettingsJson);
        var storedImage = storedSettings.RootElement.GetProperty("displayData").GetProperty("image");
        Assert.False(string.IsNullOrWhiteSpace(storedImage.GetProperty("pixelsBase64").GetString()));
    }

    [Fact]
    public async Task RunAsync_UpdatesDashboardWidgetContentForImageOutput()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalImgNodeFactory(),
            new ImageOutputNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var testSignalImgPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalImgBlock.TypeId);
        var imageOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == ImageOutputBlock.TypeId);

        var testSignalImgNode = viewModel.PlacePaletteNode(testSignalImgPaletteNode, 120, 120);
        var imageOutputNode = viewModel.PlacePaletteNode(imageOutputPaletteNode, 440, 120);

        var sourcePort = testSignalImgNode.Outputs.Single(port => port.Id == TestSignalImgBlock.StreamOutputPortId);
        var targetPort = imageOutputNode.Inputs.Single(port => port.Id == ImageOutputBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "Gray8");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var streamOutputWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == imageOutputNode.Id);

        using var streamOutputSettings = JsonDocument.Parse(streamOutputWidget.SettingsJson);
        Assert.Equal("image", streamOutputSettings.RootElement.GetProperty("contentKind").GetString());
        Assert.Contains("Gray8", streamOutputSettings.RootElement.GetProperty("content").GetString(), StringComparison.Ordinal);

        var imageData = streamOutputSettings.RootElement.GetProperty("displayData").GetProperty("image");
        Assert.Equal(100, imageData.GetProperty("width").GetInt32());
        Assert.Equal(100, imageData.GetProperty("height").GetInt32());
        Assert.Equal("Gray8", imageData.GetProperty("pixelFormat").GetString());
        Assert.False(string.IsNullOrWhiteSpace(imageData.GetProperty("pixelsBase64").GetString()));
    }

    [Fact]
    public async Task RunAsync_RendersFftTSDashboardWidgetAsEqualizerImage()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestNodeFactory("test.block", "Test Block", NodeType.Input,
                packetToEmit: new FastStreamFrame(
                    StartTimeUnixNanoseconds: 0,
                    SamplePeriodNanoseconds: 250_000_000,
                    ChannelNames: ["signal"],
                    Samples: [Enumerable.Range(0, 256).Select(index => Math.Cos(2 * Math.PI * index / 256)).ToArray().AsMemory()],
                    SequenceNumber: 5),
                ports: [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream,
                    DataSchema: PortDataSchema.TimeSeries1D)]),
            new FftTSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var sourcePaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == "test.block");
        var fftPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == FftTSBlock.TypeId);

        var sourceNode = viewModel.PlacePaletteNode(sourcePaletteNode, 120, 120);
        var fftNode = viewModel.PlacePaletteNode(fftPaletteNode, 440, 120);

        var sourcePort = sourceNode.Outputs.Single(port => port.Id == "out");
        var targetPort = fftNode.Inputs.Single(port => port.Id == FftTSBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "fft-magnitude bins=129 seq=5");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var fftWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == fftNode.Id);

        using var settings = JsonDocument.Parse(fftWidget.SettingsJson);
        Assert.Equal("image", settings.RootElement.GetProperty("contentKind").GetString());
        Assert.Equal("fft-magnitude bins=129 seq=5", settings.RootElement.GetProperty("content").GetString());

        var imageData = settings.RootElement.GetProperty("displayData").GetProperty("image");
        Assert.Equal(160, imageData.GetProperty("width").GetInt32());
        Assert.Equal(80, imageData.GetProperty("height").GetInt32());
        Assert.Equal("Rgb24", imageData.GetProperty("pixelFormat").GetString());
        Assert.False(string.IsNullOrWhiteSpace(imageData.GetProperty("pixelsBase64").GetString()));
    }

    [Fact]
    public async Task RunAsync_UpdatesDashboardWidgetContentForStreamChartTS()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalNodeFactory(),
            new StreamChartTSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var testSignalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);
        var streamChartStPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamChartTSBlock.TypeId);

        var testSignalNode = viewModel.PlacePaletteNode(testSignalPaletteNode, 120, 120);
        var streamChartStNode = viewModel.PlacePaletteNode(streamChartStPaletteNode, 440, 120);

        var sourcePort = testSignalNode.Outputs.Single(port => port.Id == TestSignalBlock.StreamOutputPortId);
        var targetPort = streamChartStNode.Inputs.Single(port => port.Id == "stream-1");
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "pixelsBase64");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var streamChartWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == streamChartStNode.Id);

        using var streamChartSettings = JsonDocument.Parse(streamChartWidget.SettingsJson);
        Assert.Equal("image", streamChartSettings.RootElement.GetProperty("contentKind").GetString());
        Assert.Contains("StreamChartTS", streamChartSettings.RootElement.GetProperty("content").GetString(), StringComparison.Ordinal);

        var imageData = streamChartSettings.RootElement.GetProperty("displayData").GetProperty("image");
        Assert.Equal(StreamChartTSHistory.DefaultPixelWidth, imageData.GetProperty("width").GetInt32());
        Assert.Equal(StreamChartTSHistory.DefaultPixelHeight, imageData.GetProperty("height").GetInt32());
        Assert.Equal("Rgb24", imageData.GetProperty("pixelFormat").GetString());
        Assert.False(string.IsNullOrWhiteSpace(imageData.GetProperty("pixelsBase64").GetString()));
    }

    [Fact]
    public async Task RunAsync_UpdatesDashboardWidgetImageForStreamChartFS()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalFSNodeFactory(),
            new StreamChartFSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var signalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalFSBlock.TypeId);
        var chartPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamChartFSBlock.TypeId);
        var signalNode = viewModel.PlacePaletteNode(signalPaletteNode, 120, 120);
        var chartNode = viewModel.PlacePaletteNode(chartPaletteNode, 440, 120);
        signalNode.ShowOnDashboard = false;

        var sourcePort = signalNode.Outputs.Single(port => port.Id == TestSignalFSBlock.StreamOutputPortId);
        var targetPort = Assert.Single(chartNode.Inputs);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "StreamChartFS channels=1 rate=44100Hz");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var chartWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == chartNode.Id);
        using var chartSettings = JsonDocument.Parse(chartWidget.SettingsJson);
        Assert.Equal("image", chartSettings.RootElement.GetProperty("contentKind").GetString());
        Assert.Contains("rate=44100Hz", chartSettings.RootElement.GetProperty("content").GetString(), StringComparison.Ordinal);

        var imageData = chartSettings.RootElement.GetProperty("displayData").GetProperty("image");
        Assert.Equal(StreamChartTSHistory.DefaultPixelWidth, imageData.GetProperty("width").GetInt32());
        Assert.Equal(StreamChartTSHistory.DefaultPixelHeight, imageData.GetProperty("height").GetInt32());
        Assert.Equal("Rgb24", imageData.GetProperty("pixelFormat").GetString());
        Assert.False(string.IsNullOrWhiteSpace(imageData.GetProperty("pixelsBase64").GetString()));
    }

    [Fact]
    public async Task RunAsync_StreamOutputDashboardContent_DoesNotAdvanceWhenAutoScrollIsOff()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalNodeFactory(),
            new StreamOutputTSNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var testSignalPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);
        var streamOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == StreamOutputTSBlock.TypeId);

        var testSignalNode = viewModel.PlacePaletteNode(testSignalPaletteNode, 120, 120);
        var streamOutputNode = viewModel.PlacePaletteNode(streamOutputPaletteNode, 440, 120);
        streamOutputNode.ShowOnDashboard = true;

        var sourcePort = testSignalNode.Outputs.Single(port => port.Id == TestSignalBlock.StreamOutputPortId);
        var targetPort = streamOutputNode.Inputs.Single(port => port.Id == StreamOutputTSBlock.InputPortId);
        viewModel.StartPendingConnection(sourcePort);
        viewModel.HandlePortConnection(sourcePort, targetPort);

        var initialRunTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "millis,value");
        }
        finally
        {
            viewModel.StopExecution();
            await initialRunTask;
        }

        var dashboard = Assert.Single(dashboards);
        var streamWidget = Assert.Single(dashboard.Widgets, widget => widget.SourcePortId == streamOutputNode.Id);
        var frozenContent = "frozen-content-marker";

        using var streamSettingsBefore = JsonDocument.Parse(streamWidget.SettingsJson);
        Assert.True(streamSettingsBefore.RootElement.GetProperty("supportsAutoScroll").GetBoolean());

        var updatedSettings = JsonSerializer.Serialize(new
        {
            title = streamSettingsBefore.RootElement.GetProperty("title").GetString(),
            contentKind = streamSettingsBefore.RootElement.GetProperty("contentKind").GetString(),
            content = frozenContent,
            displayData = new
            {
                text = frozenContent,
            },
            isTextWrapEnabled = streamSettingsBefore.RootElement.GetProperty("isTextWrapEnabled").GetBoolean(),
            isSourceNodeEnabled = streamSettingsBefore.RootElement.GetProperty("isSourceNodeEnabled").GetBoolean(),
            supportsAutoScroll = true,
            isAutoScrollEnabled = false,
        });

        dashboards =
        [
            dashboard with
            {
                Widgets = dashboard.Widgets
                    .Select(widget => widget.Id == streamWidget.Id
                        ? widget with { SettingsJson = updatedSettings }
                        : widget)
                    .ToArray(),
            },
        ];

        var secondRunTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await Task.Delay(400);
        }
        finally
        {
            viewModel.StopExecution();
            await secondRunTask;
        }

        var streamWidgetAfterRun = Assert
            .Single(Assert.Single(dashboards).Widgets, widget => widget.SourcePortId == streamOutputNode.Id);
        using var streamSettingsAfter = JsonDocument.Parse(streamWidgetAfterRun.SettingsJson);
        Assert.False(streamSettingsAfter.RootElement.GetProperty("isAutoScrollEnabled").GetBoolean());
        Assert.Equal(frozenContent, streamSettingsAfter.RootElement.GetProperty("content").GetString());
    }

    [Fact]
    public async Task RunAsync_AppendsTimestampedPayloadOutputContentToDashboard()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        INodeFactory[] factories =
        [
            new TestSignalNodeFactory(),
            new PayloadOutputNodeFactory(),
        ];
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        var sourcePaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == TestSignalBlock.TypeId);
        var payloadOutputPaletteNode = viewModel.Palette.FilteredNodes.Single(node => node.TypeId == PayloadOutputBlock.TypeId);

        var sourceNode = viewModel.PlacePaletteNode(sourcePaletteNode, 100, 100);
        var payloadOutputNode = viewModel.PlacePaletteNode(payloadOutputPaletteNode, 380, 100);

        var payloadSourcePort = sourceNode.Outputs.Single(port => port.Id == TestSignalBlock.PayloadOutputPortId);
        var payloadTargetPort = payloadOutputNode.Inputs.Single(port => port.Id == PayloadOutputBlock.InputPortId);

        viewModel.StartPendingConnection(payloadSourcePort);
        viewModel.HandlePortConnection(payloadSourcePort, payloadTargetPort);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "topic=dataprocesses.test-signal.status");
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        var dashboard = Assert.Single(dashboards);
        var widget = Assert.Single(dashboard.Widgets, candidate => candidate.SourcePortId == payloadOutputNode.Id);
        Assert.Equal(3, widget.GridWidth);
        Assert.Equal(3, widget.GridHeight);

        using var document = JsonDocument.Parse(widget.SettingsJson);
        var content = document.RootElement.GetProperty("content").GetString() ?? string.Empty;
        Assert.Contains("topic=dataprocesses.test-signal.status", content, StringComparison.Ordinal);
        Assert.Contains("payload=", content, StringComparison.Ordinal);
        Assert.StartsWith("[", content, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartExecutionAsync_RefreshesDashboardWidgetContentUntilStopped()
    {
        IReadOnlyList<DashboardDocument> dashboards = [];
        var frameIndex = -1;
        var factory = new TestNodeFactory(
            dashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 1, GridHeight: 2),
            packetFactory: () =>
            {
                var currentFrame = Interlocked.Increment(ref frameIndex);
                return new FastStreamFrame(
                    StartTimeUnixNanoseconds: currentFrame * 1_000_000_000L,
                    SamplePeriodNanoseconds: 1_000_000,
                    ChannelNames: ["signal"],
                    Samples: [new double[] { 0, 0.5 }.AsMemory()],
                    SequenceNumber: currentFrame);
            });
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService(),
            () => dashboards,
            documents => dashboards = documents);

        viewModel.PlacePaletteNode(Assert.Single(viewModel.Palette.FilteredNodes), 320, 180);

        var runTask = viewModel.StartExecutionAsync(debugMode: false);
        try
        {
            await WaitForDashboardContentAsync(() => dashboards, "1000,0", timeoutMilliseconds: 3_000);
        }
        finally
        {
            viewModel.StopExecution();
            await runTask;
        }

        Assert.True(frameIndex >= 1);
    }

    [Fact]
    public void Palette_GroupsNodesByNodeType()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("debug.block", "Debug Block", NodeType.Debug),
            new TestNodeFactory("input.block", "Input Block", NodeType.Input),
            new TestNodeFactory("process.block", "Process Block", NodeType.BasicProcess),
            new TestNodeFactory("output.block", "Output Block", NodeType.Output),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        Assert.Equal(["DEBUG", "INPUT", "OUTPUT", "Basic Process"], viewModel.Palette.Groups.Select(static group => group.DisplayName));
        Assert.All(viewModel.Palette.Groups, group => Assert.Single(group.Nodes));
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Palette_OrdersInputGroupsAndPreservesUnclassifiedInputs(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factories = new BuiltInNodePlugin().NodeFactories
                .Concat([new TestNodeFactory("external.input", "External Input", NodeType.Input)]).ToArray();
            var palette = new NodePaletteViewModel(factories);
            var groups = palette.Groups.ToArray();
            var input = Assert.Single(groups, group => group.NodeType == NodeType.Input);
            var inputIndex = Array.IndexOf(groups, input);
            Assert.Equal(NodeType.Debug, groups[inputIndex - 1].NodeType);
            Assert.Equal(NodeType.Output, groups[inputIndex + 1].NodeType);
            Assert.Null(groups[inputIndex + 2].NodeType);
            Assert.Equal(NodeLibraryStrings.Communication, groups[inputIndex + 2].DisplayName);
            Assert.True(input.ShowCategoryHeaders);
            Assert.Equal(["Basic Input", "Audio Input", "Visual Input", "File Input", "Legacy Category"],
                input.Categories.Select(category => category.DisplayName));
            Assert.Equal(["Trigger", "TestSignal"], input.Categories[0].Nodes.Select(node => node.Title));
            Assert.Equal(["MicIn"], input.Categories[1].Nodes.Select(node => node.Title));
            Assert.Equal(["CameraIn", "UVCameraIn"], input.Categories[2].Nodes.Select(node => node.Title));
            Assert.Equal(["CsvIn", "MovieIn"], input.Categories[3].Nodes.Select(node => node.Title));
            Assert.Equal(["External Input"], input.Categories[4].Nodes.Select(node => node.Title));

            palette.SearchText = "Visual Input";
            var filtered = Assert.Single(palette.Groups);
            Assert.True(filtered.ShowCategoryHeaders);
            Assert.Equal(["CameraIn", "UVCameraIn"], Assert.Single(filtered.Categories).Nodes.Select(node => node.Title));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Palette_OrdersOutputGroupsAndMovesHeatmap(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factories = new BuiltInNodePlugin().NodeFactories
                .Concat([new TestNodeFactory("external.output", "External Output", NodeType.Output)]).ToArray();
            var palette = new NodePaletteViewModel(factories);
            var groups = palette.Groups.ToArray();
            var inputIndex = Array.FindIndex(groups, group => group.NodeType == NodeType.Input);
            var output = groups[inputIndex + 1];
            Assert.Equal(NodeType.Output, output.NodeType);
            Assert.Equal(NodeLibraryStrings.Communication, groups[inputIndex + 2].DisplayName);
            Assert.True(output.ShowCategoryHeaders);
            Assert.Equal(["Dashboard", "Audio Output", "FileOutput", "Other", "Legacy Category"],
                output.Categories.Select(category => category.DisplayName));
            Assert.Equal(["TextOut", "ChartOut", "ImageOut"], output.Categories[0].Nodes.Select(node => node.Title));
            Assert.Equal(["AudioOut"], output.Categories[1].Nodes.Select(node => node.Title));
            Assert.Equal(["TextFileOut", "CsvOut", "ImageFileOut", "MovieFileOut"],
                output.Categories[2].Nodes.Select(node => node.Title));
            Assert.Equal(["PythonOut"], output.Categories[3].Nodes.Select(node => node.Title));
            Assert.Equal(["External Output"], output.Categories[4].Nodes.Select(node => node.Title));
            var analysis = groups.Single(group => group.NodeType == NodeType.BasicProcess)
                .Categories.Single(category => category.DisplayName == "Signal Analysis");
            Assert.Contains(analysis.Nodes, node => node.TypeId == HeatmapOutputBlock.TypeId);

            palette.SearchText = "FileOutput";
            var filtered = Assert.Single(palette.Groups);
            Assert.Equal(["TextFileOut", "CsvOut", "ImageFileOut", "MovieFileOut"],
                Assert.Single(filtered.Categories).Nodes.Select(node => node.Title));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Palette_GroupsImageAnalysisBetweenBasicProcessAndBiologicalAnalysis(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var palette = new NodePaletteViewModel(new BuiltInNodePlugin().NodeFactories);
            var names = palette.Groups.Select(group => group.DisplayName).ToList();
            var imageIndex = names.IndexOf(NodeLibraryStrings.ImageAnalysis);
            Assert.Equal(names.IndexOf("Basic Process") + 1, imageIndex);
            Assert.Equal(names.IndexOf(NodeLibraryStrings.BiologicalAnalysis) - 1, imageIndex);

            var image = palette.Groups[imageIndex];
            Assert.False(image.ShowCategoryHeaders);
            Assert.Equal(["Image2FaceCount", "FpsMeasurement"], image.Nodes.Select(node => node.Title));
            Assert.DoesNotContain(palette.Groups.Where(group => group != image).SelectMany(group => group.Nodes),
                node => node.TypeId is HumansImageBlock.TypeId or FpsMeasurementBlock.TypeId);

            palette.SearchText = "Image Analysis";
            var result = Assert.Single(palette.Groups);
            Assert.Equal(NodeLibraryStrings.ImageAnalysis, result.DisplayName);
            Assert.Equal(2, result.Count);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Palette_GroupsBiologicalAnalysisLastWithoutSubgroups(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var palette = new NodePaletteViewModel(new BuiltInNodePlugin().NodeFactories);
            var biological = palette.Groups.Last();
            Assert.Equal(NodeLibraryStrings.BiologicalAnalysis, biological.DisplayName);
            Assert.False(biological.ShowCategoryHeaders);
            Assert.Equal(["Image2Breath", "Wave2Breath", "Image2HeartRate", "Wave2HeartRate"],
                biological.Nodes.Select(node => node.Title));
            Assert.Equal(biological.Nodes, Assert.Single(biological.Categories).Nodes);
            Assert.All(biological.Nodes, node => Assert.Equal(NodeType.BasicProcess, node.NodeType));
            Assert.DoesNotContain(palette.Groups.Where(group => group != biological).SelectMany(group => group.Nodes),
                node => node.TypeId is Image2BreathBlock.TypeId or Wave2BreathBlock.TypeId
                    or HeartRateImageBlock.TypeId or HeartRateTSBlock.TypeId);

            biological.IsExpanded = false;
            palette.SearchText = "Biological Analysis";
            var result = Assert.Single(palette.Groups);
            Assert.True(result.IsExpanded);
            Assert.False(result.ShowCategoryHeaders);
            Assert.Equal(4, result.Count);
            palette.SearchText = "Basic Process";
            Assert.DoesNotContain(palette.FilteredNodes, node => node.TypeId == Image2BreathBlock.TypeId);
            palette.SearchText = string.Empty;
            Assert.False(palette.Groups.Last().IsExpanded);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void Palette_GroupsCommunicationNodesWithoutChangingNodeTypes(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var palette = new NodePaletteViewModel(new BuiltInNodePlugin().NodeFactories);
            var communication = palette.Groups.Single(group => group.DisplayName == NodeLibraryStrings.Communication);

            Assert.Equal(
                new[] { BleInputBlock.TypeId, "dataprocesses.input.ble-notify", "dataprocesses.output.ble", SerialInputBlock.TypeId, "dataprocesses.output.serial", MqttInBlock.TypeId, MqttOutBlock.TypeId, "dataprocesses.communication.mqtt-broker" }.OrderBy(id => id),
                communication.Nodes.Where(node => node.IsAvailable).Select(node => node.TypeId).OrderBy(id => id));
            Assert.Equal(NodeType.Output, communication.Nodes.Single(node => node.TypeId == MqttOutBlock.TypeId).NodeType);
            Assert.All(communication.Nodes.Where(node => node.IsAvailable && node.TypeId is not (MqttOutBlock.TypeId or "dataprocesses.output.serial" or "dataprocesses.output.ble")),
                node => Assert.Equal(NodeType.Input, node.NodeType));
            Assert.DoesNotContain(palette.Groups.Where(group => group != communication).SelectMany(group => group.Nodes),
                node => node.TypeId is BleInputBlock.TypeId or SerialInputBlock.TypeId or MqttInBlock.TypeId or MqttOutBlock.TypeId);
            Assert.Contains(palette.Groups, group => group.NodeType == NodeType.Input);
            Assert.True(communication.ShowCategoryHeaders);
            Assert.Equal(["Serial", "BLE", "MQTT"], communication.Categories.Select(category => category.DisplayName));
            Assert.Equal(["SerialIn", "SerialOut"], communication.Categories[0].Nodes.Select(node => node.DisplayName));
            Assert.Equal(["BleIn", "BleNotify", "BleOut"], communication.Categories[1].Nodes.Select(node => node.DisplayName));
            Assert.Equal(["MqttBroker", "MqttIn", "MqttOut"], communication.Categories[2].Nodes.Select(node => node.DisplayName));
            var placeholders = communication.Nodes.Where(node => node.IsUnavailable).ToArray();
            Assert.Empty(placeholders);
            Assert.All(placeholders, node =>
            {
                Assert.Contains(NodeLibraryStrings.NotImplemented, node.InfoText);
                Assert.Equal(node.InfoText, node.ToolTipText);
                Assert.Equal(node.InfoText, node.AccessibleName);
            });

            communication.IsExpanded = false;
            palette.SearchText = "Communication";
            var searchGroup = Assert.Single(palette.Groups);
            Assert.True(searchGroup.IsExpanded);
            Assert.Equal(8, searchGroup.Count);
            palette.SearchText = "BLE";
            var bleGroup = Assert.Single(palette.Groups);
            Assert.True(bleGroup.ShowCategoryHeaders);
            Assert.Equal("BLE", Assert.Single(bleGroup.Categories).DisplayName);
            Assert.Equal(["BleIn", "BleNotify", "BleOut"], bleGroup.Nodes.Select(node => node.DisplayName));
            palette.SearchText = string.Empty;
            Assert.False(palette.Groups.Single(group => group.DisplayName == NodeLibraryStrings.Communication).IsExpanded);
            Assert.True(palette.Groups.Single(group => group.NodeType == NodeType.Input).IsExpanded);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja")]
    [InlineData("en")]
    public void CommunicationNodes_ShowDescriptionsAndPortsInLibraryAndCanvas(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factories = new BuiltInNodePlugin().NodeFactories;
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            foreach (var typeId in new[] { "dataprocesses.output.serial", "dataprocesses.input.ble-notify", "dataprocesses.output.ble", "dataprocesses.communication.mqtt-broker" })
            {
                var paletteNode = editor.Palette.FilteredNodes.Single(node => node.TypeId == typeId);
                var placed = editor.PlacePaletteNode(paletteNode, 0, 0);
                Assert.Equal(paletteNode.InfoText, paletteNode.ToolTipText);
                Assert.Equal(paletteNode.InfoText, placed.InfoText);
                Assert.Contains(paletteNode.DisplayName, placed.InfoText);
                foreach (var port in placed.Definition.Ports)
                {
                    Assert.Contains(port.DisplayName, placed.InfoText);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Palette_UnimplementedNodesCannotBePlacedAndAreReplacedByRegisteredOutput()
    {
        INodeFactory[] factories = [new BleInputNodeFactory()];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
        var placeholder = editor.Palette.FilteredNodes.Single(node => node.DisplayName == "BleOut");

        Assert.False(placeholder.IsAvailable);
        Assert.Throws<InvalidOperationException>(() => editor.PlacePaletteNode(placeholder, 0, 0));
        editor.AddNodeCommand.Execute(placeholder);
        Assert.Empty(editor.Nodes);
        Assert.Equal(placeholder.InfoText, editor.InteractionStatus);

        var palette = new NodePaletteViewModel([factories[0], new TestNodeFactory("test.ble-output", "BleOut", NodeType.Output)]);
        var output = Assert.Single(palette.FilteredNodes, node => node.DisplayName == "BleOut");
        Assert.True(output.IsAvailable);
        Assert.Equal("BLE", palette.Groups.Single(group => group.DisplayName == NodeLibraryStrings.Communication)
            .Categories.Single().DisplayName);
    }

    [Theory]
    [InlineData("ja", "BLE GATT通知")]
    [InlineData("en", "BLE GATT notifications")]
    public void BleIn_InformationAndHelpDescribeOutput(string culture, string description)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            INodeFactory[] factories = [new BleInputNodeFactory()];
            var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
            var palette = editor.Palette.FilteredNodes.Single(node => node.TypeId == BleInputBlock.TypeId);
            var placed = editor.PlacePaletteNode(palette, 0, 0);

            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains(description, palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("Numeric Vector", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("millis", SourceNodeStrings.BleInHelp, StringComparison.Ordinal);
            Assert.Contains("FS", SourceNodeStrings.BleInHelp, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Palette_SearchMatchesNodeTypeDisplayName()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("input.block", "Input Block", NodeType.Input),
            new TestNodeFactory("process.block", "Process Block", NodeType.BasicProcess),
            new TestNodeFactory("output.block", "Output Block", NodeType.Output),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        viewModel.Palette.SearchText = "Basic";

        var group = Assert.Single(viewModel.Palette.Groups);
        Assert.Equal("Basic Process", group.DisplayName);
        Assert.Equal("process.block", Assert.Single(group.Nodes).TypeId);
    }

    [Fact]
    public void Palette_SplitsGroupIntoCategoriesOnlyWhenMultipleCategoriesExist()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("input.a", "Input A", NodeType.Input, category: "Sources"),
            new TestNodeFactory("input.b", "Input B", NodeType.Input, category: "Sources"),
            new TestNodeFactory("process.fft", "FFT", NodeType.BasicProcess, category: "Signal Processing"),
            new TestNodeFactory("process.rate", "Rate", NodeType.BasicProcess, category: "Signal Analysis"),
            new TestNodeFactory("process.other", "Other", NodeType.BasicProcess, category: " "),
        };
        var palette = new NodePaletteViewModel(factories);

        var input = palette.Groups.Single(static group => group.NodeType == NodeType.Input);
        Assert.Equal(2, input.Count);
        Assert.False(input.ShowCategoryHeaders);

        var process = palette.Groups.Single(static group => group.NodeType == NodeType.BasicProcess);
        Assert.True(process.ShowCategoryHeaders);
        Assert.Equal(["Other", "Signal Analysis", "Signal Processing"], process.Categories.Select(static category => category.DisplayName));
        Assert.Equal(3, process.Count);
    }

    [Fact]
    public void Palette_SearchMatchesCategory()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("process.fft", "FFT", NodeType.BasicProcess, category: "Signal Processing"),
            new TestNodeFactory("process.rate", "Rate", NodeType.BasicProcess, category: "Signal Analysis"),
        };
        var palette = new NodePaletteViewModel(factories);

        palette.SearchText = "analysis";

        Assert.Equal("process.rate", Assert.Single(palette.FilteredNodes).TypeId);
    }

    [Fact]
    public void Palette_PreservesCollapsedGroupsAcrossFilteringButExpandsMatchesWhileFiltering()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("input.block", "Input Block", NodeType.Input),
            new TestNodeFactory("output.block", "Output Block", NodeType.Output),
        };
        var palette = new NodePaletteViewModel(factories);
        Assert.All(palette.Groups, static group => Assert.True(group.IsExpanded));

        palette.Groups.Single(static group => group.NodeType == NodeType.Input).IsExpanded = false;

        palette.SearchText = "Block";
        Assert.All(palette.Groups, static group => Assert.True(group.IsExpanded));

        palette.Groups.Single(static group => group.NodeType == NodeType.Output).IsExpanded = false;
        palette.SearchText = string.Empty;

        Assert.False(palette.Groups.Single(static group => group.NodeType == NodeType.Input).IsExpanded);
        Assert.True(palette.Groups.Single(static group => group.NodeType == NodeType.Output).IsExpanded);
    }

    [Fact]
    public void Palette_ExpandAndCollapseAllCommandsUpdateEveryGroup()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory("input.block", "Input Block", NodeType.Input),
            new TestNodeFactory("output.block", "Output Block", NodeType.Output),
        };
        var palette = new NodePaletteViewModel(factories);

        palette.CollapseAllCommand.Execute(null);
        Assert.All(palette.Groups, static group => Assert.False(group.IsExpanded));

        palette.SearchText = "x";
        palette.SearchText = string.Empty;
        Assert.All(palette.Groups, static group => Assert.False(group.IsExpanded));

        palette.ExpandAllCommand.Execute(null);
        Assert.All(palette.Groups, static group => Assert.True(group.IsExpanded));
    }

    [Fact]
    public void BuiltInNodesExposeDescriptionsAndPortHelpText()
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
            foreach (var factory in new BuiltInNodePlugin().NodeFactories)
            {
                var definition = factory.Definition;
                var paletteNode = new PaletteNodeViewModel(factory);
                var helpText = paletteNode.InfoText;
                var description = definition.TypeId == WaveFrequencyFilterBlock.TypeId ? WaveFilterStrings.FrequencyHelp
                    : definition.TypeId == WaveMovingAverageBlock.TypeId ? WaveFilterStrings.AverageHelp
                    : definition.TypeId == CsvInputBlock.TypeId ? "Reads CSV data from a file or COM port."
                    : definition.TypeId == "dataprocesses.output.csv" ? "Records the latest input values to a CSV file at a configured interval."
                    : definition.TypeId == "dataprocesses.output.python" ? "Placeholder for Python integration. Starting Python and sending data are not implemented."
                    : definition.TypeId == ImageFileOutputBlock.TypeId
                    ? "Writes each incoming image frame to disk with OpenCV imwrite, either as a numbered sequence or to one repeatedly overwritten file."
                    : definition.TypeId == MovieFileOutputBlock.TypeId
                        ? "Records incoming image frames to one video file with OpenCV VideoWriter and closes the file when recording stops or the Flow stops."
                : !string.IsNullOrWhiteSpace(definition.Description)
                    ? definition.Description
                    : !string.IsNullOrWhiteSpace(definition.Subtitle)
                        ? definition.Subtitle
                        : $"{definition.DisplayName} ({definition.Category}).";

                Assert.Contains("Description: ", helpText, StringComparison.Ordinal);
                Assert.StartsWith($"Node: {paletteNode.Title}{Environment.NewLine}", helpText, StringComparison.Ordinal);
                Assert.Contains(description, helpText, StringComparison.Ordinal);
                Assert.Contains("Inputs:", helpText, StringComparison.Ordinal);
                Assert.Contains("Outputs:", helpText, StringComparison.Ordinal);
                Assert.Equal(helpText, paletteNode.ToolTipText);
                foreach (var port in definition.Ports.Where(port => definition.TypeId != CsvInputBlock.TypeId))
                {
                    Assert.Contains(port.DisplayName, helpText, StringComparison.Ordinal);
                }

                if (definition.TypeId == "dataprocesses.input.camera-image")
                {
                    Assert.Contains("payload.mode accepts Camera|Movie", helpText, StringComparison.Ordinal);
                    Assert.Contains("getCameraInfo|setCameraNo", helpText, StringComparison.Ordinal);
                    Assert.Contains("payload.WB accept On|Off", helpText, StringComparison.Ordinal);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("ja", "ファイルまたはCOMポート", "CSVの各チャンネル", "出力数は設定")]
    [InlineData("en", "file or COM port", "corresponding CSV channel", "number of outputs is configurable")]
    public void CsvInput_InformationSummarizesOutputPorts(string culture, string description, string mapping, string configuration)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new CsvInputNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("csv", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);

            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains(description, palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("Stream1–Stream16 (Fast Stream, TS)", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains(mapping, palette.InfoText, StringComparison.Ordinal);
            Assert.Contains(configuration, palette.InfoText, StringComparison.Ordinal);
            Assert.DoesNotContain("Stream2", palette.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void CsvInput_InformationDoesNotHideChangedPorts()
    {
        var definition = CsvInputBlock.Definition with { Ports = [CsvInputBlock.Definition.Ports[0]] };
        var placed = new CanvasNodeViewModel(new NodeInstance("csv", definition.TypeId, 0, 0, "{}"), definition);

        Assert.Contains("Stream1 (", placed.InfoText, StringComparison.Ordinal);
        Assert.DoesNotContain("Stream16", placed.InfoText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ja", "ノード名")]
    [InlineData("en", "Node")]
    public void NodeInformation_IncludesDisplayedTypeNameInLibraryAndCanvas(string culture, string label)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            foreach (var factory in new BuiltInNodePlugin().NodeFactories)
            {
                var palette = new PaletteNodeViewModel(factory);
                var placed = new CanvasNodeViewModel(
                    new NodeInstance("node", factory.Definition.TypeId, 0, 0, "{}", Name: "Custom name"),
                    factory.Definition);

                Assert.StartsWith($"{label}: {palette.Title}{Environment.NewLine}", palette.InfoText, StringComparison.Ordinal);
                Assert.Equal(palette.InfoText, palette.ToolTipText);
                Assert.Equal(palette.InfoText, placed.InfoText);
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("ja")]
    public void ChartOutput_HelpIsAvailableOnPaletteAndPlacedNode(string culture)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            var factory = new ChartOutputNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("chart", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);

            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("TS", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("FS", palette.InfoText, StringComparison.Ordinal);
            Assert.All(factory.Definition.Ports, port => Assert.Contains(port.DisplayName, palette.InfoText, StringComparison.Ordinal));
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TextOutput_HelpIsLocalizedOnPaletteAndPlacedNode(bool fileOutput)
    {
        var previousCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ja");
            INodeFactory factory = fileOutput ? new TextFileOutputNodeFactory() : new TextOutputNodeFactory();
            var palette = new PaletteNodeViewModel(factory);
            var placed = new CanvasNodeViewModel(new NodeInstance("output", factory.Definition.TypeId, 0, 0, "{}"), factory.Definition);

            Assert.Equal(palette.InfoText, palette.ToolTipText);
            Assert.Equal(palette.InfoText, placed.InfoText);
            Assert.Contains("数値フレーム", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("maxFrames", palette.InfoText, StringComparison.Ordinal);
            Assert.Contains("durationSeconds", palette.InfoText, StringComparison.Ordinal);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previousCulture;
        }
    }

    [Fact]
    public void Palette_IsCompactByDefault()
    {
        var palette = new NodePaletteViewModel([new TestNodeFactory()]);

        Assert.True(palette.IsCompact);
        palette.IsCompact = false;
        Assert.False(palette.IsCompact);
    }

    [Fact]
    public void PaletteNode_ExposesDistinctPortBadgesByDirection()
    {
        var factory = new TestNodeFactory(
            "process.mixed",
            "Mixed",
            NodeType.BasicProcess,
            ports:
            [
                new PortDefinition("ts", "TS", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
                new PortDefinition("ts2", "TS 2", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
                new PortDefinition("control", "Control", PortDirection.Input, PortDataKind.JsonMessage, DataSchema: PortDataSchema.JsonEnvelope),
                new PortDefinition("spectrum", "Spectrum", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.Spectrum1D),
                new PortDefinition("vector", "Vector", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D),
            ]);

        var node = new PaletteNodeViewModel(factory);

        Assert.Collection(
            node.InputBadges,
            badge =>
            {
                Assert.True(badge.IsFastStream);
                Assert.Equal("S", badge.KindLetter);
                Assert.Equal("#1D70B8", badge.KindColor);
                Assert.Equal("TS", badge.SchemaLabel);
            },
            badge =>
            {
                Assert.True(badge.IsJsonMessage);
                Assert.Equal("J", badge.KindLetter);
                Assert.Equal("#C2410C", badge.KindColor);
                Assert.False(badge.HasSchemaLabel);
            });
        var output = Assert.Single(node.OutputBadges);
        Assert.Equal("VEC", output.SchemaLabel);
        Assert.Equal("In: Fast Stream TS, JSON Message / Out: Fast Stream VEC", node.PortSummary);
    }

    [Fact]
    public void PaletteNode_ReportsNoneForMissingPortDirection()
    {
        var factory = new TestNodeFactory(
            "input.source",
            "Source",
            NodeType.Input,
            ports: [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream)]);

        var node = new PaletteNodeViewModel(factory);

        Assert.False(node.HasInputBadges);
        Assert.True(node.HasOutputBadges);
        Assert.Equal("In: none / Out: Fast Stream", node.PortSummary);
    }

    [Fact]
    public void NodeViewModels_ResolveIconPathsFromDefinitionPath()
    {
        var iconPath = GetRepositoryFilePath("src", "DataProcesses.Nodes.BuiltIn", "Blocks", "TestSignalTS", "icon.png");
        var factory = new TestNodeFactory(iconPath: iconPath);

        var paletteNode = new PaletteNodeViewModel(factory);
        var canvasNode = new CanvasNodeViewModel(
            new NodeInstance("node-1", factory.Definition.TypeId, 0, 0, "{}"),
            factory.Definition);

        Assert.Equal(iconPath, paletteNode.IconPath);
        Assert.Equal(iconPath, canvasNode.IconPath);
    }

    private static string GetRepositoryFilePath(params string[] segments)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine([directory.FullName, .. segments]);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return Path.Combine(segments);
    }

    private static async Task WaitForDashboardContentAsync(
        Func<IReadOnlyList<DashboardDocument>> getDashboards,
        string expectedContent,
        int timeoutMilliseconds = 2_000)
    {
        using var timeout = new CancellationTokenSource(timeoutMilliseconds);
        while (true)
        {
            var content = getDashboards()
                .SelectMany(static dashboard => dashboard.Widgets)
                .Select(static widget => widget.SettingsJson)
                .FirstOrDefault(settingsJson => settingsJson.Contains(expectedContent, StringComparison.Ordinal));
            if (content is not null)
            {
                return;
            }

            try
            {
                await Task.Delay(25, timeout.Token).ConfigureAwait(true);
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                var snapshot = string.Join(
                    " | ",
                    getDashboards()
                        .SelectMany(static dashboard => dashboard.Widgets)
                        .Select(static widget => widget.SettingsJson));
                throw new TimeoutException($"Dashboard content did not contain '{expectedContent}'. Snapshot: {snapshot}");
            }
        }
    }

    [Fact]
    public void Palette_UsesDefinitionTitleAndSubtitle()
    {
        var factory = new TestNodeFactory(
            "test.signal",
            "Legacy Name",
            NodeType.Input,
            title: "TestSignal(TS)繝悶Ο繝・け",
            subtitle: "TS");
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        var paletteNode = Assert.Single(viewModel.Palette.FilteredNodes);

        Assert.Equal("TestSignal(TS)繝悶Ο繝・け", paletteNode.Title);
        Assert.Equal("TS", paletteNode.Subtitle);
        Assert.Equal("TestSignal(TS)繝悶Ο繝・け", paletteNode.DisplayName);
    }

    [Fact]
    public void Palette_SearchMatchesSubtitle()
    {
        var factory = new TestNodeFactory(
            "test.signal",
            "Legacy Name",
            NodeType.Input,
            title: "TestSignal(TS)繝悶Ο繝・け",
            subtitle: "TS");
        var viewModel = new FlowEditorViewModel(
            [factory],
            new FlowRunner([factory]),
            new ProjectFileService());

        viewModel.Palette.SearchText = "TS";

        Assert.Equal("test.signal", Assert.Single(viewModel.Palette.FilteredNodes).TypeId);
    }

    [Fact]
    public void Palette_ShowsInputNodesAcrossDataSchemas()
    {
        var factories = new INodeFactory[]
        {
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "payload.input",
                "Payload Input",
                "Test",
                "0.1.0",
                [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.JsonMessage, DataSchema: PortDataSchema.JsonEnvelope)])),
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "signal.input",
                "Signal Input",
                "Test",
                "0.1.0",
                [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)])),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        Assert.Equal(
            ["payload.input", "signal.input"],
            viewModel.Palette.FilteredNodes.Select(static node => node.TypeId));
    }

    [Fact]
    public void Palette_ShowsInputNodesAcrossFastStreamSchemas()
    {
        var factories = new INodeFactory[]
        {
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "signal.input",
                "Signal Input",
                "Test",
                "0.1.0",
                [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)])),
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "audio.input",
                "Audio Input",
                "Test",
                "0.1.0",
                [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D)])),
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "image.input",
                "Image Input",
                "Test",
                "0.1.0",
                [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)])),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        Assert.Equal(
            ["audio.input", "image.input", "signal.input"],
            viewModel.Palette.FilteredNodes.Select(static node => node.TypeId));
    }

    [Fact]
    public void Palette_ShowsOutputNodesAcrossDataSchemas()
    {
        var factories = new INodeFactory[]
        {
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "vector.output",
                "Vector Output",
                "Test",
                "0.1.0",
                [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)])),
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "image.output",
                "Image Output",
                "Test",
                "0.1.0",
                [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)])),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        Assert.Equal(
            ["image.output", "vector.output"],
            viewModel.Palette.FilteredNodes.Select(static node => node.TypeId));
    }

    [Fact]
    public void Palette_SearchFiltersNodesWithoutDataTypeFilter()
    {
        var factories = new INodeFactory[]
        {
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "vector.process",
                "Vector Processor",
                "Test",
                "0.1.0",
                [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)])),
            new StaticDefinitionNodeFactory(new NodeDefinition(
                "image.process",
                "Image Processor",
                "Test",
                "0.1.0",
                [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)])),
        };
        var viewModel = new FlowEditorViewModel(
            factories,
            new FlowRunner(factories),
            new ProjectFileService());

        viewModel.Palette.SearchText = "Processor";

        Assert.Equal(
            ["image.process", "vector.process"],
            viewModel.Palette.FilteredNodes.Select(static node => node.TypeId));
    }

    [Fact]
    public void CanvasNodeViewModel_RoundTripsCommonSettings()
    {
        var definition = new NodeDefinition(
            "test.block",
            "Test Block",
            "Test",
            "0.1.0",
            []);
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", "test.block", 10, 20, "{}", "Custom Name", "Notes", IsEnabled: false),
            definition);

        Assert.Equal("Custom Name", node.DisplayName);
        node.Name = "Renamed";
        node.Description = "Updated notes";
        node.IsEnabled = true;

        var instance = node.ToNodeInstance();

        Assert.Equal("Renamed", instance.Name);
        Assert.Equal("Updated notes", instance.Description);
        Assert.True(instance.IsEnabled);
    }

    [Fact]
    public void CanvasNodeViewModel_UpdatesDashboardTextWrapSettingInSettingsJson()
    {
        var definition = new NodeDefinition(
            "test.block",
            "Test Block",
            "Test",
            "0.1.0",
            []);
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", "test.block", 10, 20, "{}"),
            definition);

        Assert.True(node.DashboardTextWrapEnabled);
        node.DashboardTextWrapEnabled = false;

        using var document = JsonDocument.Parse(node.SettingsJson);
        Assert.False(document.RootElement.GetProperty("dashboardTextWrapEnabled").GetBoolean());
    }

    [Fact]
    public void CanvasNodeViewModel_FallsBackToTitleWhenNameIsEmpty()
    {
        var definition = new NodeDefinition(
            "test.signal",
            "Legacy Name",
            "Test",
            "0.1.0",
            [],
            Title: "TestSignal(TS)繝悶Ο繝・け",
            Subtitle: "TS");
        var node = new CanvasNodeViewModel(
            new NodeInstance("node-1", "test.signal", 10, 20, "{}", Name: string.Empty),
            definition);

        Assert.Equal("TestSignal(TS)繝悶Ο繝・け", node.DisplayName);
    }

    [Fact]
    public void CanvasPortViewModel_UsesPayloadLabelForJsonMessagePorts()
    {
        var definition = new NodeDefinition(
            "payload.block",
            "Payload Block",
            "Test",
            "0.1.0",
            [new PortDefinition("payload", "Payload", PortDirection.Output, PortDataKind.JsonMessage)]);
        var node = new CanvasNodeViewModel(new NodeInstance("node-1", "payload.block", 0, 0, "{}"), definition);

        var port = Assert.Single(node.Outputs);

        Assert.Equal("J", port.KindLabel);
        Assert.Equal("payload", port.ShapeClass);
        Assert.Equal("#C2410C", port.KindBadgeBackground);
        Assert.Equal("#FFEDD5", port.SchemaBadgeBackground);
        Assert.Contains("Payload", port.AccessibleName, StringComparison.Ordinal);
    }

    [Fact]
    public void CanvasPortViewModel_ExposesDetailedSchemaLabels()
    {
        var definition = new NodeDefinition(
            "vector.block",
            "Vector Block",
            "Test",
            "0.1.0",
            [new PortDefinition(
                "vector",
                "Vector",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericVector1D)]);
        var node = new CanvasNodeViewModel(new NodeInstance("node-1", "vector.block", 0, 0, "{}"), definition);

        var port = Assert.Single(node.Outputs);

        Assert.True(port.HasDetailedSchema);
        Assert.Equal("Numeric Vector (1D)", port.SchemaLabel);
        Assert.Equal("VEC", port.SchemaBadge);
        Assert.Equal("#1D70B8", port.KindBadgeBackground);
        Assert.Equal("#DBEAFE", port.SchemaBadgeBackground);
        Assert.Contains("Numeric Vector (1D)", port.ToolTipText, StringComparison.Ordinal);
    }

    [Fact]
    public void CanvasConnectionViewModel_UsesOrangeDashedPayloadConnection()
    {
        var sourceDefinition = new NodeDefinition(
            "source",
            "Source",
            "Test",
            "0.1.0",
            [new PortDefinition("out", "Payload Out", PortDirection.Output, PortDataKind.JsonMessage)]);
        var targetDefinition = new NodeDefinition(
            "target",
            "Target",
            "Test",
            "0.1.0",
            [new PortDefinition("in", "Payload In", PortDirection.Input, PortDataKind.JsonMessage)]);
        var source = new CanvasNodeViewModel(new NodeInstance("source-1", "source", 0, 0, "{}"), sourceDefinition);
        var target = new CanvasNodeViewModel(new NodeInstance("target-1", "target", 100, 0, "{}"), targetDefinition);
        var connection = new CanvasConnectionViewModel(
            new Core.Connection("source-1", "out", "target-1", "in", PortDataKind.JsonMessage),
            source,
            Assert.Single(source.Outputs),
            target,
            Assert.Single(target.Inputs));

        Assert.Equal("Payload", connection.KindLabel);
        Assert.Equal("#C2410C", connection.StrokeColor);
        Assert.Equal("6,4", connection.StrokeDashArray);
    }

    [Fact]
    public void CanvasConnectionViewModel_IncludesSchemaInConnectionLabel()
    {
        var sourceDefinition = new NodeDefinition(
            "source",
            "Source",
            "Test",
            "0.1.0",
            [new PortDefinition(
                "out",
                "Matrix Out",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericMatrix2D)]);
        var targetDefinition = new NodeDefinition(
            "target",
            "Target",
            "Test",
            "0.1.0",
            [new PortDefinition(
                "in",
                "Matrix In",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericMatrix2D)]);
        var source = new CanvasNodeViewModel(new NodeInstance("source-1", "source", 0, 0, "{}"), sourceDefinition);
        var target = new CanvasNodeViewModel(new NodeInstance("target-1", "target", 100, 0, "{}"), targetDefinition);
        var connection = new CanvasConnectionViewModel(
            new Core.Connection(
                "source-1",
                "out",
                "target-1",
                "in",
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericMatrix2D),
            source,
            Assert.Single(source.Outputs),
            target,
            Assert.Single(target.Inputs));

        Assert.True(connection.HasDetailedSchema);
        Assert.Equal("Numeric Matrix (2D)", connection.SchemaLabel);
        Assert.Equal("Fast Stream / Numeric Matrix (2D)", connection.ConnectionLabel);
    }

    [Fact]
    public void DashboardWidgetViewModel_UsesSettingsForTitleContentAndDisabledHeader()
    {
        var settingsJson = JsonSerializer.Serialize(new
        {
            title = "TestSignal(TS)繝悶Ο繝・け",
            contentKind = "text",
            content = "millis,value\n0,0",
            displayData = new
            {
                text = "millis,value\n0,0",
            },
            isTextWrapEnabled = false,
            isSourceNodeEnabled = false,
        });

        var widget = new DashboardWidgetViewModel(
            Guid.NewGuid(),
            "Fallback",
            "dataprocesses.dashboard.node-block",
            0,
            0,
            1,
            2,
            settingsJson: settingsJson);

        Assert.Equal("TestSignal(TS)繝悶Ο繝・け", widget.Title);
        Assert.Equal("text", widget.ContentKind);
        Assert.True(widget.IsTextContent);
        Assert.Equal("millis,value\n0,0", widget.Content);
        Assert.Contains("millis,value", widget.DisplayDataJson, StringComparison.Ordinal);
        Assert.False(widget.IsTextWrapEnabled);
        Assert.True(widget.IsTextNoWrapEnabled);
        Assert.False(widget.IsTextContentAndWrapEnabled);
        Assert.True(widget.IsTextContentAndNoWrapEnabled);
        Assert.Equal("#94A3B8", widget.HeaderBackground);
    }

    [Fact]
    public void DashboardWidgetViewModel_PreservesStructuredGraphDisplayData()
    {
        var settingsJson = JsonSerializer.Serialize(new
        {
            title = "Plot",
            contentKind = "time-series",
            displayData = new
            {
                xUnit = "ms",
                series = new[]
                {
                    new
                    {
                        name = "signal",
                        points = new[]
                        {
                            new { x = 0, y = 0.0 },
                            new { x = 1, y = 0.5 },
                        },
                    },
                },
            },
            isSourceNodeEnabled = true,
        });

        var widget = new DashboardWidgetViewModel(
            Guid.NewGuid(),
            "Fallback",
            "dataprocesses.dashboard.node-block",
            0,
            0,
            2,
            2,
            settingsJson: settingsJson);

        Assert.Equal("time-series", widget.ContentKind);
        Assert.False(widget.IsTextContent);
        Assert.Contains("series", widget.DisplayDataJson, StringComparison.Ordinal);
        Assert.Equal(string.Empty, widget.Content);
    }

    [Fact]
    public void DashboardWidgetViewModel_AutoScrollToggle_UpdatesSettingsAndPauseLabel()
    {
        var settingsJson = JsonSerializer.Serialize(new
        {
            title = "StreamOutputTS",
            contentKind = "text",
            content = "millis,value\n0,1",
            displayData = new
            {
                text = "millis,value\n0,1",
            },
            supportsAutoScroll = true,
            isAutoScrollEnabled = true,
        });

        var widget = new DashboardWidgetViewModel(
            Guid.NewGuid(),
            "Fallback",
            "dataprocesses.dashboard.node-block",
            0,
            0,
            3,
            3,
            settingsJson: settingsJson);

        Assert.True(widget.IsAutoScrollToggleVisible);
        Assert.True(widget.IsAutoScrollEnabled);
        Assert.Equal("Pause OFF", widget.PauseButtonLabel);

        widget.ToggleAutoScroll();

        Assert.False(widget.IsAutoScrollEnabled);
        Assert.Equal("Pause ON", widget.PauseButtonLabel);
        using var updatedSettings = JsonDocument.Parse(widget.SettingsJson);
        Assert.False(updatedSettings.RootElement.GetProperty("isAutoScrollEnabled").GetBoolean());
    }

    [Fact]
    public void DashboardWidgetViewModel_ImageContent_ShowsPauseToggle()
    {
        var pixels = Convert.ToBase64String(new byte[] { 0, 255, 127, 64 });
        var settingsJson = JsonSerializer.Serialize(new
        {
            title = "Image Output",
            contentKind = "image",
            content = "2x2 Gray8 seq=0",
            displayData = new
            {
                image = new
                {
                    width = 2,
                    height = 2,
                    pixelFormat = "Gray8",
                    pixelsBase64 = pixels,
                },
            },
            supportsAutoScroll = true,
            isAutoScrollEnabled = true,
        });

        var widget = new DashboardWidgetViewModel(
            Guid.NewGuid(),
            "Fallback",
            "dataprocesses.dashboard.node-block",
            0,
            0,
            3,
            3,
            settingsJson: settingsJson);

        Assert.True(widget.IsImageContent);
        Assert.True(widget.IsAutoScrollToggleVisible);
        Assert.Contains("pixelsBase64", widget.DisplayDataJson, StringComparison.Ordinal);
    }

    [Fact]
    public void DashboardWidgetViewModel_LegacyStreamSettings_ShowsAutoScrollToggle()
    {
        var legacySettingsJson = JsonSerializer.Serialize(new
        {
            title = "StreamOutputTS",
            contentKind = "text",
            content = "millis,value\n1289,-0.1874",
            displayData = new
            {
                text = "millis,value\n1289,-0.1874",
            },
            isTextWrapEnabled = true,
            isSourceNodeEnabled = true,
        });

        var widget = new DashboardWidgetViewModel(
            Guid.NewGuid(),
            "Fallback",
            "dataprocesses.dashboard.node-block",
            0,
            0,
            3,
            3,
            settingsJson: legacySettingsJson);

        Assert.True(widget.IsAutoScrollToggleVisible);
        Assert.True(widget.IsAutoScrollEnabled);
    }

    [Fact]
    public void AppendLogEntry_TrimsToLatest500Lines()
    {
        var appendLogEntryMethod = typeof(FlowEditorViewModel)
            .GetMethod("AppendLogEntry", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(appendLogEntryMethod);

        var content = string.Empty;
        for (var index = 1; index <= 505; index++)
        {
            content = Assert.IsType<string>(appendLogEntryMethod!.Invoke(null, [content, $"line-{index}"]));
        }

        var lines = content.Split(Environment.NewLine, StringSplitOptions.None);
        Assert.Equal(500, lines.Length);
        Assert.Equal("line-6", lines[0]);
        Assert.Equal("line-505", lines[^1]);
    }

    [Fact]
    public void FormatFastStreamFrame_UsesLatest500Samples()
    {
        var formatMethod = typeof(FlowEditorViewModel)
            .GetMethod("FormatFastStreamFrame", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(formatMethod);

        var samples = Enumerable.Range(0, 1_024).Select(static value => (double)value).ToArray();
        var frame = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 1_000_000,
            ChannelNames: ["signal"],
            Samples: [samples.AsMemory()],
            SequenceNumber: 1);

        var content = Assert.IsType<string>(formatMethod!.Invoke(null, [frame, 0L]));
        var lines = content.Split(Environment.NewLine, StringSplitOptions.None);
        Assert.Equal(501, lines.Length);
        Assert.Equal("millis,value", lines[0]);
        Assert.EndsWith(",524", lines[1], StringComparison.Ordinal);
        Assert.EndsWith(",1023", lines[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task Run_ReportsResourceReleaseFailureInsteadOfThrowing()
    {
        INodeFactory[] factories = [new FailingReleaseNodeFactory()];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
        editor.AddNodeCommand.Execute(Assert.Single(editor.Palette.FilteredNodes, node => node.TypeId == "test.failing-release"));

        var run = editor.RunCommand.ExecuteAsync(null);
        editor.StopCommand.Execute(null);
        await run;

        Assert.Contains("release failed", editor.InteractionStatus, StringComparison.Ordinal);
        Assert.Contains(editor.ExecutionLogs, log => log.Message.Contains("release failed", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Run_MovieModeWithoutAFileExplainsWhyNothingIsShown()
    {
        INodeFactory[] factories = [new CameraInputImageNodeFactory()];
        var editor = new FlowEditorViewModel(factories, new FlowRunner(factories), new ProjectFileService());
        editor.AddNodeCommand.Execute(Assert.Single(editor.Palette.FilteredNodes, node => node.IsAvailable && node.DisplayName == "CameraIn"));
        var camera = Assert.Single(editor.Nodes);
        camera.CameraInputImageModeIndex = 1;
        camera.CameraInputImagePlayState = "Play";

        await editor.RunCommand.ExecuteAsync(null);

        Assert.Equal(FlowExecutionState.Faulted, editor.ExecutionState);
        Assert.Equal(CameraInputImageStrings.MovieFileMissing, Assert.Single(editor.ValidationIssues).Message);
    }

    [Fact]
    public async Task CameraInMovieMode_AdvancesThroughAFileWithAJapaneseName()
    {
        var recording = Path.Combine(Path.GetTempPath(), $"dataprocesses-{Guid.NewGuid():N}.avi");
        var path = Path.Combine(Path.GetTempPath(), $"テスト動画-{Guid.NewGuid():N}.avi");
        try
        {
            using (var writer = new OpenCvSharp.VideoWriter(recording, OpenCvSharp.FourCC.MJPG, 10, new OpenCvSharp.Size(32, 32)))
            {
                foreach (var level in new[] { 20, 180 })
                {
                    using var image = new OpenCvSharp.Mat(32, 32, OpenCvSharp.MatType.CV_8UC3, OpenCvSharp.Scalar.All(level));
                    writer.Write(image);
                }
            }

            File.Move(recording, path);
            INodeFactory[] factories = [new CameraInputImageNodeFactory()];
            var settings = System.Text.Json.JsonSerializer.Serialize(new
            {
                mode = "Movie",
                isPlay = true,
                moviePath = path,
                fps = 60,
                executionSessionId = 1,
            });
            var document = new FlowDocument(Guid.NewGuid(), "movie",
                [new NodeInstance("movie-camera", CameraInputImageBlock.TypeId, 0, 0, settings)], []);
            var runner = new FlowRunner(factories);
            using var session = new FlowExecutionSession();
            var levels = new List<byte>();

            for (var step = 0; step < 2; step++)
            {
                var result = await runner.RunAsync(document, session, CancellationToken.None);
                var frame = Assert.Single(result.OutputPackets.Select(static output => output.Packet).OfType<ImageFrame>());
                levels.Add(frame.PixelsInterleaved.Span[0]);
                await Task.Delay(50);
            }

            Assert.InRange(levels[0], 12, 28);
            Assert.InRange(levels[1], 172, 188);
        }
        finally
        {
            File.Delete(recording);
            File.Delete(path);
        }
    }

    private sealed class FailingReleaseNodeFactory : INodeFactory
    {
        public NodeDefinition Definition { get; } = new(
            "test.failing-release", "Failing Release", "Test", "0.1.0", [], NodeType.Input);

        public INode CreateNode(string nodeId) => new FailingReleaseNode(Definition);
    }

    private sealed class FailingReleaseNode(NodeDefinition definition) : INode
    {
        public NodeDefinition Definition { get; } = definition;

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            ((IFlowSessionNodeContext)context).GetOrCreateSessionState(() => new FailingResource());
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;

        public ValueTask StartAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;

        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class FailingResource : IDisposable
    {
        public void Dispose() => throw new InvalidOperationException("release failed");
    }

    private sealed class TestNodeFactory : INodeFactory
    {
        private readonly IDataPacket? packetToEmit;
        private readonly Func<IDataPacket?>? packetFactory;

        public TestNodeFactory(
            DashboardWidgetDefinition? dashboardWidget = null,
            IDataPacket? packetToEmit = null,
            Func<IDataPacket?>? packetFactory = null,
            string? iconPath = null)
            : this("test.block", "Test Block", NodeType.Input, iconPath: iconPath, dashboardWidget: dashboardWidget, packetToEmit: packetToEmit, packetFactory: packetFactory)
        {
        }

        public TestNodeFactory(
            string typeId,
            string displayName,
            NodeType nodeType,
            string? title = null,
            string? subtitle = null,
            string? iconPath = null,
            DashboardWidgetDefinition? dashboardWidget = null,
            IDataPacket? packetToEmit = null,
            Func<IDataPacket?>? packetFactory = null,
            string category = "Legacy Category",
            IReadOnlyList<PortDefinition>? ports = null)
        {
            this.packetToEmit = packetToEmit;
            this.packetFactory = packetFactory;
            Definition = new NodeDefinition(
                typeId,
                displayName,
                category,
                "0.1.0",
                ports ??
                [
                    new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, IsRequired: false),
                    new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream),
                ],
                nodeType,
                Title: title,
                Subtitle: subtitle,
                IconPath: iconPath,
                DashboardWidget: dashboardWidget);
        }

        public NodeDefinition Definition { get; }

        public INode CreateNode(string nodeId)
        {
            return new TestNode(Definition, packetFactory?.Invoke() ?? packetToEmit);
        }
    }

    private sealed class TestNode(NodeDefinition definition, IDataPacket? packetToEmit) : INode
    {
        private INodeContext? context;

        public NodeDefinition Definition { get; } = definition;

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            this.context = context;
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            if (packetToEmit is not null)
            {
                return context!.EmitAsync("out", packetToEmit, cancellationToken);
            }

            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StaticDefinitionNodeFactory(NodeDefinition definition) : INodeFactory
    {
        public NodeDefinition Definition { get; } = definition;

        public INode CreateNode(string nodeId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
            return new TestNode(Definition, packetToEmit: null);
        }
    }
}

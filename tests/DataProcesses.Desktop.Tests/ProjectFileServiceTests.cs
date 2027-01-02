using DataProcesses.Core;
using DataProcesses.Desktop.Services;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.FftFS;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;
using DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputVector;
using DataProcesses.Plugin.Abstractions;
using System.Text.Json;

namespace DataProcesses.Desktop.Tests;

public sealed class ProjectFileServiceTests : IDisposable
{
    private readonly string projectDirectory = Path.Combine(Path.GetTempPath(), "DataProcesses.Tests", Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("dataprocesses.output.stream", "TextOutput", "TextOut")]
    [InlineData("dataprocesses.output.stream-chart-st", "ChartOutput", "ChartOut")]
    [InlineData("dataprocesses.output.image", "ImageDisplay", "ImageOut")]
    [InlineData("dataprocesses.output.audio-fs", "Wave2Audio", "AudioOut")]
    [InlineData("dataprocesses.output.text-file", "TextFileOutput", "TextFileOut")]
    [InlineData("dataprocesses.output.image-file", "Image File Output", "ImageFileOut")]
    [InlineData("dataprocesses.output.movie-file", "Movie File Output", "MovieFileOut")]
    [InlineData("dataprocesses.output.csv", "CsvOutput", "CsvOut")]
    [InlineData("dataprocesses.output.python", "Python Output", "PythonOut")]
    public async Task LoadAsync_RenamesOutputDefaultsAndKeepsSettingsConnectionsAndCustomNames(
        string typeId, string oldName, string newName)
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var flow = new FlowDocument(flowId, "Output",
            [new NodeInstance("default", typeId, 0, 0, """{"filePath":"example","writeMode":"Append"}""", Name: oldName),
             new NodeInstance("custom", typeId, 0, 0, "{}", Name: "Custom")],
            [new Connection("source", "out", "default", "input", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        var dashboard = new DashboardDocument(Guid.NewGuid(), "Output",
            [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 2, 1,
                flowId.ToString(), "default", JsonSerializer.Serialize(new { title = oldName }))]);
        await service.SaveAsync(projectDirectory, "Output", [flow], [dashboard], CancellationToken.None);
        var loaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        var migrated = Assert.Single(loaded.Flows);
        Assert.Equal(newName, migrated.Nodes[0].Name);
        Assert.Equal("Custom", migrated.Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, migrated.Nodes[0].SettingsJson);
        Assert.Equal(flow.Connections, migrated.Connections);
        using var settings = JsonDocument.Parse(Assert.Single(Assert.Single(loaded.Dashboards).Widgets).SettingsJson);
        Assert.Equal(newName, settings.RootElement.GetProperty("title").GetString());
    }

    [Theory]
    [InlineData(MqttInBlock.TypeId, "MQTT_In", "MqttIn", true)]
    [InlineData(MqttOutBlock.TypeId, "MQTT_Out", "MqttOut", false)]
    public async Task LoadAsync_RenamesMqttDefaultsWithoutChangingCustomNamesOrConnections(
        string typeId, string oldName, string newName, bool isInput)
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var connection = isInput
            ? new Connection("default", "message", "sink", "input", PortDataKind.JsonMessage, DataSchema: PortDataSchema.JsonEnvelope)
            : new Connection("source", "output", "default", "message", PortDataKind.JsonMessage, DataSchema: PortDataSchema.JsonEnvelope);
        var flow = new FlowDocument(flowId, "MQTT",
            [new NodeInstance("default", typeId, 0, 0, """{"brokerHost":"localhost","port":1883}""", Name: oldName),
             new NodeInstance("custom", typeId, 0, 0, "{}", Name: "Custom MQTT")], [connection]);
        var other = new FlowDocument(otherId, "Other",
            [new NodeInstance("default", typeId, 0, 0, "{}", Name: "Other MQTT")], []);
        var dashboard = new DashboardDocument(Guid.NewGuid(), "MQTT",
            [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 2, 1,
                 flowId.ToString(), "default", JsonSerializer.Serialize(new { title = oldName, content = "keep" })),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 2, 0, 2, 1,
                 flowId.ToString(), "default", """{"title":"Custom widget"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 4, 0, 2, 1,
                 flowId.ToString(), "custom", JsonSerializer.Serialize(new { title = oldName })),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 6, 0, 2, 1,
                 otherId.ToString(), "default", JsonSerializer.Serialize(new { title = oldName }))]);
        await service.SaveAsync(projectDirectory, "MQTT", [flow, other], [dashboard], CancellationToken.None);
        var project = await service.LoadAsync(projectDirectory, CancellationToken.None);
        Assert.Equal(newName, project.Flows[0].Nodes[0].Name);
        Assert.Equal("Custom MQTT", project.Flows[0].Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, project.Flows[0].Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, project.Flows[0].Nodes[0].SettingsJson);
        Assert.Equal(flow.Connections, project.Flows[0].Connections);
        var widgets = Assert.Single(project.Dashboards).Widgets;
        using (var settings = JsonDocument.Parse(widgets[0].SettingsJson))
        {
            Assert.Equal(newName, settings.RootElement.GetProperty("title").GetString());
            Assert.Equal("keep", settings.RootElement.GetProperty("content").GetString());
        }
        Assert.Equal(dashboard.Widgets.Skip(1), widgets.Skip(1));
        await service.SaveAsync(projectDirectory, "MQTT", project.Flows, project.Dashboards, CancellationToken.None);
        var reloaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        Assert.Equal(project.Flows[0].Nodes, reloaded.Flows[0].Nodes);
        Assert.Equal(project.Flows[0].Connections, reloaded.Flows[0].Connections);
        Assert.Equal(widgets, Assert.Single(reloaded.Dashboards).Widgets);
    }

    [Theory]
    [InlineData(CameraInputImageBlock.TypeId, "CameraInputImage", "CameraIn", "image", PortDataSchema.Image2D)]
    [InlineData(CameraInputImageBlock.TypeId, "Camera2Image", "CameraIn", "image", PortDataSchema.Image2D)]
    [InlineData(MicInputFSBlock.TypeId, "MicInputFS", "MicIn", "stream", PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(MicInputFSBlock.TypeId, "Mic2Wave", "MicIn", "stream", PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(MovieInputImageBlock.TypeId, "MovieInputImage", "MovieIn", "image", PortDataSchema.Image2D)]
    [InlineData(MovieInputImageBlock.TypeId, "MovieFile2Image", "MovieIn", "image", PortDataSchema.Image2D)]
    [InlineData(UVCameraInputImageBlock.TypeId, "UVCameraInputImage", "UVCameraIn", "image", PortDataSchema.Image2D)]
    [InlineData(UVCameraInputImageBlock.TypeId, "UVCamera2Image", "UVCameraIn", "image", PortDataSchema.Image2D)]
    [InlineData("dataprocesses.input.csv", "CsvInput", "CsvIn", "stream-1", PortDataSchema.TimeSeries1D)]
    [InlineData("dataprocesses.input.csv", "CSV Input", "CsvIn", "stream-1", PortDataSchema.TimeSeries1D)]
    [InlineData(TestSignalOutputBlock.TypeId, "TestSignal Output", "TestSignal", "stream", PortDataSchema.TimeSeries1D)]
    [InlineData(SerialInputBlock.TypeId, "Serial Input", "SerialIn", "stream", PortDataSchema.TimeSeries1D)]
    [InlineData(BleInputBlock.TypeId, "BLE Input", "BleIn", "data", PortDataSchema.TimeSeries1D)]
    public async Task LoadAsync_RenamesSourceDefaultsWithoutChangingCustomNamesOrOtherFlows(
        string typeId, string oldName, string newName, string outputPort, PortDataSchema schema)
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var otherFlowId = Guid.NewGuid();
        var flow = new FlowDocument(flowId, "Sources",
            [new NodeInstance("default", typeId, 0, 0, """{"example":"keep"}""", Name: oldName),
             new NodeInstance("custom", typeId, 0, 0, "{}", Name: "Custom source")],
            [new Connection("default", outputPort, "sink", "input", PortDataKind.FastStream, DataSchema: schema)]);
        var otherFlow = new FlowDocument(otherFlowId, "Other",
            [new NodeInstance("default", typeId, 0, 0, "{}", Name: "Other source")], []);
        var dashboard = new DashboardDocument(Guid.NewGuid(), "Sources",
            [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 3, 2,
                 flowId.ToString(), "default", JsonSerializer.Serialize(new { title = oldName, content = "keep" })),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 3, 0, 3, 2,
                 flowId.ToString(), "default", """{"title":"Custom widget"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 6, 0, 3, 2,
                 flowId.ToString(), "custom", JsonSerializer.Serialize(new { title = oldName })),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 9, 0, 3, 2,
                 otherFlowId.ToString(), "default", JsonSerializer.Serialize(new { title = oldName }))]);
        await service.SaveAsync(projectDirectory, "Sources", [flow, otherFlow], [dashboard], CancellationToken.None);
        var project = await service.LoadAsync(projectDirectory, CancellationToken.None);
        var migrated = project.Flows[0];
        Assert.Equal(newName, migrated.Nodes[0].Name);
        Assert.Equal("Custom source", migrated.Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, migrated.Nodes[0].SettingsJson);
        Assert.Equal(flow.Connections, migrated.Connections);
        var widgets = Assert.Single(project.Dashboards).Widgets;
        using (var settings = JsonDocument.Parse(widgets[0].SettingsJson))
        {
            Assert.Equal(newName, settings.RootElement.GetProperty("title").GetString());
            Assert.Equal("keep", settings.RootElement.GetProperty("content").GetString());
        }
        Assert.Equal(dashboard.Widgets.Skip(1), widgets.Skip(1));
        await service.SaveAsync(projectDirectory, "Sources", project.Flows, project.Dashboards, CancellationToken.None);
        var reloaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        Assert.Equal(migrated.Nodes, reloaded.Flows[0].Nodes);
        Assert.Equal(migrated.Connections, reloaded.Flows[0].Connections);
        Assert.Equal(widgets, Assert.Single(reloaded.Dashboards).Widgets);
    }

    [Fact]
    public async Task LoadAsync_RenamesImageDefaultAndWidgetAndDropsRemovedPayloadConnection()
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var otherFlowId = Guid.NewGuid();
        var flow = new FlowDocument(flowId, "Images",
            [new NodeInstance("default", ImageOutputBlock.TypeId, 0, 0,
                 """{"windowName":"My Window","windowMode":"Normal"}""", Name: "Image Output"),
             new NodeInstance("custom", ImageOutputBlock.TypeId, 0, 0, "{}", Name: "My image")],
            [new Connection("source", "out", "default", ImageOutputBlock.InputPortId, PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D),
             new Connection("control", "out", "default", ImageOutputBlock.LegacyPayloadInputPortId, PortDataKind.JsonMessage,
                DataSchema: PortDataSchema.JsonEnvelope)]);
        var otherFlow = new FlowDocument(otherFlowId, "Other",
            [new NodeInstance("default", ImageOutputBlock.TypeId, 0, 0, "{}", Name: "Other image")], []);
        var dashboard = new DashboardDocument(Guid.NewGuid(), "Images",
            [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 3, 2,
                 flowId.ToString(), "default", """{"title":"Image Output","content":"test"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 3, 0, 3, 2,
                 flowId.ToString(), "default", """{"title":"Custom widget"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 6, 0, 3, 2,
                 flowId.ToString(), "custom", """{"title":"Image Output"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 9, 0, 3, 2,
                 otherFlowId.ToString(), "default", """{"title":"Image Output"}""")]);
        await service.SaveAsync(projectDirectory, "Images", [flow, otherFlow], [dashboard], CancellationToken.None);
        var project = await service.LoadAsync(projectDirectory, CancellationToken.None);
        var migrated = project.Flows[0];
        Assert.Equal("ImageOut", migrated.Nodes[0].Name);
        Assert.Equal("My image", migrated.Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, migrated.Nodes[0].SettingsJson);
        Assert.Equal([flow.Connections[0]], migrated.Connections);
        var widgets = Assert.Single(project.Dashboards).Widgets;
        using (var settings = JsonDocument.Parse(widgets[0].SettingsJson))
        {
            Assert.Equal("ImageOut", settings.RootElement.GetProperty("title").GetString());
            Assert.Equal("test", settings.RootElement.GetProperty("content").GetString());
        }
        Assert.Equal(dashboard.Widgets.Skip(1), widgets.Skip(1));
        await service.SaveAsync(projectDirectory, "Images", project.Flows, project.Dashboards, CancellationToken.None);
        var reloaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        Assert.Equal(migrated.Nodes, reloaded.Flows[0].Nodes);
        Assert.Equal(migrated.Connections, reloaded.Flows[0].Connections);
        Assert.Equal(widgets, Assert.Single(reloaded.Dashboards).Widgets);
    }

    [Fact]
    public async Task LoadAsync_RenamesAudioDefaultAndWidgetWhilePreservingCustomNamesAndConnections()
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var flow = new FlowDocument(flowId, "Audio",
            [new NodeInstance("default", AudioOutFSBlock.TypeId, 0, 0,
                 """{"recordingFolder":"C:\\Audio","fileNamePrefix":"take"}""", Name: "AudioOutFS"),
             new NodeInstance("custom", AudioOutFSBlock.TypeId, 0, 0, "{}", Name: "My audio")],
            [new Connection("source", "out", "default", AudioOutFSBlock.InputPortId, PortDataKind.FastStream,
                DataSchema: PortDataSchema.FixedRateTimeSeries1D)]);
        var dashboard = new DashboardDocument(Guid.NewGuid(), "Audio",
            [new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 0, 0, 3, 2,
                 flowId.ToString(), "default", """{"title":"AudioOutFS","content":"test"}"""),
             new DashboardWidget(Guid.NewGuid(), "dataprocesses.dashboard.node-block", 3, 0, 3, 2,
                 flowId.ToString(), "custom", """{"title":"My audio"}""")]);
        await service.SaveAsync(projectDirectory, "Audio", [flow], [dashboard], CancellationToken.None);
        var project = await service.LoadAsync(projectDirectory, CancellationToken.None);
        var migrated = Assert.Single(project.Flows);
        Assert.Equal("AudioOut", migrated.Nodes[0].Name);
        Assert.Equal("My audio", migrated.Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, migrated.Nodes[0].SettingsJson);
        Assert.Equal(flow.Connections, migrated.Connections);
        var widgets = Assert.Single(project.Dashboards).Widgets;
        using (var settings = JsonDocument.Parse(widgets[0].SettingsJson))
        {
            Assert.Equal("AudioOut", settings.RootElement.GetProperty("title").GetString());
            Assert.Equal("test", settings.RootElement.GetProperty("content").GetString());
        }
        Assert.Equal(dashboard.Widgets[1], widgets[1]);
        await service.SaveAsync(projectDirectory, "Audio", [migrated], project.Dashboards, CancellationToken.None);
        var reloaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        Assert.Equal(migrated.Nodes, Assert.Single(reloaded.Flows).Nodes);
        Assert.Equal(migrated.Connections, Assert.Single(reloaded.Flows).Connections);
        Assert.Equal(widgets, Assert.Single(reloaded.Dashboards).Widgets);
    }

    [Fact]
    public async Task LoadAsync_RenamesDefaultHumansImageAndPreservesCustomNameAndConnections()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Faces",
            [new NodeInstance("default", HumansImageBlock.TypeId, 0, 0, "{\"minimumSkinRatio\":0.75}", Name: "HumansImage"),
             new NodeInstance("custom", HumansImageBlock.TypeId, 0, 0, "{}", Name: "My camera")],
            [new Connection("source", "out", "default", HumansImageBlock.InputPortId, PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D),
             new Connection("default", HumansImageBlock.OutputPortId, "sink", "in", PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        await service.SaveAsync(projectDirectory, "Faces", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("Image2FaceCount", migrated.Nodes[0].Name);
        Assert.Equal("My camera", migrated.Nodes[1].Name);
        Assert.Equal(flow.Nodes[0].TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal(flow.Nodes[0].SettingsJson, migrated.Nodes[0].SettingsJson);
        Assert.Equal(flow.Connections, migrated.Connections);
        await service.SaveAsync(projectDirectory, "Faces", [migrated], [], CancellationToken.None);
        var reloaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal(migrated.Nodes, reloaded.Nodes);
        Assert.Equal(migrated.Connections, reloaded.Connections);
    }

    [Fact]
    public async Task LoadAsync_MigratesWaveFiltersAndPreservesSchemasAfterResave()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Filters",
            [new NodeInstance("fs", WaveFrequencyFilterBlock.LegacyFixedRateTypeId, 0, 0,
                 """{"filterType":"notch","cutoffFrequencyHertz":50,"notchBandwidthHertz":4}""", Name: "FilterFS"),
             new NodeInstance("ts", WaveFrequencyFilterBlock.TypeId, 0, 0,
                 """{"filterType":"notch","lowerCutoff":2,"upperCutoff":8}""", Name: "FilterTS"),
             new NodeInstance("average", WaveMovingAverageBlock.TypeId, 0, 0, "{}", Name: "Moving Average")],
            [new Connection("source", "out", "fs", "input", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
             new Connection("fs", "output", "sink", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
             new Connection("source2", "out", "ts", "input", PortDataKind.FastStream),
             new Connection("ts", "output", "average", "input", PortDataKind.FastStream)]);
        await service.SaveAsync(projectDirectory, "Filters", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("WaveFrequencyFilter", migrated.Nodes[0].Name);
        Assert.Equal(WaveFrequencyFilterBlock.TypeId, migrated.Nodes[0].TypeId);
        Assert.Equal("WaveMovingAverage", migrated.Nodes[2].Name);
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, migrated.Connections[0].DataSchema);
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, migrated.Connections[1].DataSchema);
        using var settings = JsonDocument.Parse(migrated.Nodes[1].SettingsJson);
        Assert.Equal("bandStop", settings.RootElement.GetProperty("filterType").GetString());
        await service.SaveAsync(projectDirectory, "Filters", [migrated], [], CancellationToken.None);
        var reloaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal(migrated.Connections, reloaded.Connections);
        Assert.Equal(migrated.Nodes[0].SettingsJson, reloaded.Nodes[0].SettingsJson);
    }

    [Fact]
    public async Task LoadAsync_MigratesHeartRateNamesAndPreservesLegacyOutputAcrossResave()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Heart",
            [new NodeInstance("wave", HeartRateTSBlock.LegacyTypeId, 0, 0, "{}", Name: "HartRateTS"),
             new NodeInstance("image", HeartRateImageBlock.TypeId, 0, 0, "{\"regionScale\":0.7}", Name: "HeartRateImage"),
             new NodeInstance("custom", HeartRateTSBlock.TypeId, 0, 0, "{\"outputMode\":\"rate-json\"}", Name: "Custom")],
            [new Connection("wave", HeartRateTSBlock.OutputPortId, "sink", "in", PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        await service.SaveAsync(projectDirectory, "Heart", [flow], [], CancellationToken.None);
        var loaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("Wave2HeartRate", loaded.Nodes[0].Name);
        Assert.Equal("Image2HeartRate", loaded.Nodes[1].Name);
        Assert.Equal("Custom", loaded.Nodes[2].Name);
        Assert.Equal(HeartRateTSBlock.TypeId, loaded.Nodes[0].TypeId);
        Assert.Equal(HeartRateOutputMode.LegacyStream, HeartRateTSSettings.FromJson(loaded.Nodes[0].SettingsJson).OutputMode);
        var image = HeartRateImageSettings.FromJson(loaded.Nodes[1].SettingsJson);
        Assert.Equal(HeartRateOutputMode.LegacyStream, image.OutputMode);
        Assert.Equal(0.7, image.RegionScale);
        Assert.Equal(HeartRateOutputMode.RateJson, HeartRateTSSettings.FromJson(loaded.Nodes[2].SettingsJson).OutputMode);
        Assert.Equal(flow.Connections, loaded.Connections);
        await service.SaveAsync(projectDirectory, "Heart", [loaded], [], CancellationToken.None);
        var reloaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal(HeartRateOutputMode.LegacyStream, HeartRateTSSettings.FromJson(reloaded.Nodes[0].SettingsJson).OutputMode);
        Assert.Equal(HeartRateOutputMode.LegacyStream, HeartRateImageSettings.FromJson(reloaded.Nodes[1].SettingsJson).OutputMode);
        Assert.Equal(flow.Connections, reloaded.Connections);
    }

    [Fact]
    public async Task LoadAsync_MigratesFixedRateFftAndRetainsItAfterResave()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy FS",
            [new NodeInstance("default", FftFSBlock.TypeId, 0, 0, "{\"custom\":123}", Name: "FFT_FS"),
             new NodeInstance("custom", FftFSBlock.TypeId, 0, 0, "{}", Name: "My FFT")],
            [new Connection("source", "out", "default", FftFSBlock.InputPortId, PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D),
             new Connection("default", FftFSBlock.OutputPortId, "sink", "in", PortDataKind.FastStream,
                DataSchema: PortDataSchema.Spectrum1D)]);
        await service.SaveAsync(projectDirectory, "Legacy FS", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.All(migrated.Nodes, node =>
        {
            Assert.Equal(FftTSBlock.TypeId, node.TypeId);
            Assert.Equal("fs", FftTSSettings.FromJson(node.SettingsJson).InputMode);
        });
        Assert.Equal("FFT", migrated.Nodes[0].Name);
        Assert.Equal("My FFT", migrated.Nodes[1].Name);
        using var settings = JsonDocument.Parse(migrated.Nodes[0].SettingsJson);
        Assert.Equal(123, settings.RootElement.GetProperty("custom").GetInt32());
        Assert.Equal(FftTSBlock.InputPortId, migrated.Connections[0].TargetPortId);
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, migrated.Connections[0].DataSchema);
        Assert.Equal(FftTSBlock.SpectrumPortId, migrated.Connections[1].SourcePortId);
        await service.SaveAsync(projectDirectory, "Legacy FS", [migrated], [], CancellationToken.None);
        var reloaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("fs", FftTSSettings.FromJson(reloaded.Nodes[0].SettingsJson).InputMode);
        Assert.Equal(migrated.Connections, reloaded.Connections);
    }

    [Fact]
    public async Task LoadAsync_UnifiesLegacyFftTypesAndPorts()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("old", FftTSBlock.LegacySpectrumTypeId, 0, 0, "{}", Name: "FFT"),
             new NodeInstance("old-ts", FftTSBlock.TypeId, 0, 0, "{}", Name: "FFT_TS"),
             new NodeInstance("custom", FftTSBlock.TypeId, 0, 0, "{}", Name: "Custom FFT")],
            [new Connection("source", "out", "old", "input", PortDataKind.FastStream),
             new Connection("old", "spectrum", "sink", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.Spectrum1D),
             new Connection("old-ts", FftTSBlock.OutputPortId, "sink2", "in", PortDataKind.FastStream,
                 DataSchema: PortDataSchema.NumericVector1D)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var loaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.All(loaded.Nodes, node => Assert.Equal(FftTSBlock.TypeId, node.TypeId));
        Assert.Equal("FFT", loaded.Nodes[1].Name);
        Assert.Equal("Custom FFT", loaded.Nodes[2].Name);
        Assert.Equal(FftTSBlock.InputPortId, loaded.Connections[0].TargetPortId);
        Assert.Equal(PortDataSchema.TimeSeries1D, loaded.Connections[0].DataSchema);
        Assert.Equal(FftTSBlock.SpectrumPortId, loaded.Connections[1].SourcePortId);
        Assert.Equal(FftTSBlock.OutputPortId, loaded.Connections[2].SourcePortId);
    }

    [Fact]
    public async Task LoadAsync_RenamesOnlyDefaultBreathTSNameAndPreservesConnection()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("old", Wave2BreathBlock.TypeId, 0, 0, "{}", Name: "BreathTS"),
             new NodeInstance("custom", Wave2BreathBlock.TypeId, 0, 0, "{}", Name: "My sensor")],
            [new Connection("old", Wave2BreathBlock.RateOutputPortId, "sink", "in", PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var loaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("Wave2Breath", loaded.Nodes[0].Name);
        Assert.Equal("My sensor", loaded.Nodes[1].Name);
        Assert.Equal(Wave2BreathBlock.RateOutputPortId, Assert.Single(loaded.Connections).SourcePortId);
        Assert.Equal(Wave2BreathOutputMode.RateStream, Wave2BreathSettings.FromJson(loaded.Nodes[0].SettingsJson).OutputMode);
    }

    [Fact]
    public async Task LoadAsync_RenamesOnlyDefaultBreathImageName()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("old", Image2BreathBlock.TypeId, 0, 0, "{}", Name: "BreathImage"),
             new NodeInstance("custom", Image2BreathBlock.TypeId, 0, 0, "{}", Name: "My sensor")],
            [new Connection("old", Image2BreathBlock.OutputPortId, "sink", "in", PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var loaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal("Image2Breath", loaded.Nodes[0].Name);
        Assert.Equal("My sensor", loaded.Nodes[1].Name);
        Assert.Equal(Image2BreathBlock.OutputPortId, Assert.Single(loaded.Connections).SourcePortId);
        Assert.Equal(Image2BreathOutputMode.RateStream, Image2BreathSettings.FromJson(loaded.Nodes[0].SettingsJson).OutputMode);
    }

    [Theory]
    [InlineData(TestSignalOutputBlock.TypeId, "TS", PortDataSchema.TimeSeries1D)]
    [InlineData(TestSignalOutputBlock.LegacyFixedRateTypeId, "FS", PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(TestSignalOutputBlock.LegacyVectorTypeId, "Vector", PortDataSchema.NumericVector1D)]
    [InlineData(TestSignalOutputBlock.LegacyImageTypeId, "Image", PortDataSchema.Image2D)]
    public async Task LoadAsync_MigratesTestSignalFormats(string oldType, string format, PortDataSchema schema)
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("signal", oldType, 0, 0, "{\"frequency\":5}"),
                new NodeInstance("sink", "sink", 100, 0, "{}")],
            [new Connection("signal", "stream", "sink", "in", PortDataKind.FastStream,
                    DataSchema: oldType == TestSignalOutputBlock.TypeId ? PortDataSchema.Unspecified : PortDataSchema.TimeSeries1D),
                new Connection("signal", "payload-out", "sink", "control", PortDataKind.JsonMessage,
                    DataSchema: PortDataSchema.JsonEnvelope)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        var node = migrated.Nodes[0];
        Assert.Equal(TestSignalOutputBlock.TypeId, node.TypeId);
        Assert.Equal(schema, TestSignalOutputSettings.GetFormat(node.SettingsJson));
        using var settings = JsonDocument.Parse(node.SettingsJson);
        Assert.Equal(5, settings.RootElement.GetProperty("frequency").GetInt32());
        if (format != "TS")
        {
            Assert.Equal(format, settings.RootElement.GetProperty("outputFormat").GetString());
        }
        Assert.Equal(schema, migrated.Connections[0].DataSchema);
        Assert.Equal(PortDataSchema.JsonEnvelope, migrated.Connections[1].DataSchema);
        await service.SaveAsync(projectDirectory, "Legacy", [migrated], [], CancellationToken.None);
        var reloaded = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        Assert.Equal(schema, TestSignalOutputSettings.GetFormat(reloaded.Nodes[0].SettingsJson));
        Assert.Equal(schema, reloaded.Connections[0].DataSchema);
        Assert.Equal(PortDataSchema.JsonEnvelope, reloaded.Connections[1].DataSchema);
    }

    [Theory]
    [InlineData(SerialInputBlock.TypeId, "stream", PortDataSchema.TimeSeries1D, "TS")]
    [InlineData(SerialInputBlock.LegacyVectorTypeId, "vector", PortDataSchema.NumericVector1D, "Vector")]
    public async Task LoadAsync_MigratesSerialInputFormats(string oldType, string oldPort, PortDataSchema expected, string format)
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("serial", oldType, 0, 0, "{\"comPortName\":\"COM42\",\"baudRate\":9600}"),
                new NodeInstance("sink", "sink", 100, 0, "{}")],
            [new Connection("serial", oldPort, "sink", "in", PortDataKind.FastStream)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);
        var node = migrated.Nodes[0];
        var settings = SerialInputSettings.FromJson(node.SettingsJson);
        Assert.Equal(SerialInputBlock.TypeId, node.TypeId);
        Assert.Equal(format, settings.Format == PortDataSchema.TimeSeries1D ? "TS" : "Vector");
        Assert.Equal("COM42", settings.Serial.ComPortName);
        Assert.Equal(9600, settings.Serial.BaudRate);
        Assert.Equal(SerialInputBlock.DataPortId, Assert.Single(migrated.Connections).SourcePortId);
        Assert.Equal(expected, migrated.Connections[0].DataSchema);
    }

    [Fact]
    public async Task LoadAsync_MigratesFixedRateChartPortAndPreservesSettings()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("source", "source", 0, 0, "{}"),
             new NodeInstance("chart", ChartOutputBlock.LegacyFixedRateTypeId, 100, 0, "{\"timeSpanMillis\":1000}", Name: "StreamChartFS")],
            [new Connection("source", "out", "chart", "input", PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);
        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);

        Assert.Equal(ChartOutputBlock.TypeId, migrated.Nodes[1].TypeId);
        Assert.Equal("ChartOut", migrated.Nodes[1].Name);
        Assert.Equal("{\"timeSpanMillis\":1000}", migrated.Nodes[1].SettingsJson);
        var connection = Assert.Single(migrated.Connections);
        Assert.Equal(ChartOutputBlock.GetInputPortId(1), connection.TargetPortId);
        Assert.Equal(PortDataSchema.FixedRateTimeSeries1D, connection.DataSchema);
    }

    [Theory]
    [InlineData(StreamOutputFSBlock.TypeId, "StreamOutputFS", PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(StreamOutputVectorBlock.TypeId, "StreamOutputVector", PortDataSchema.NumericVector1D)]
    public async Task LoadAsync_MigratesStreamOutputAndKeepsConnectionSchema(string oldType, string oldName, PortDataSchema schema)
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(Guid.NewGuid(), "Legacy",
            [new NodeInstance("source", BleInputBlock.TypeId, 0, 0, "{}"), new NodeInstance("sink", oldType, 100, 0, "{}", Name: oldName)],
            [new Connection("source", BleInputBlock.DataPortId, "sink", "input", PortDataKind.FastStream, DataSchema: schema)]);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);

        var migrated = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);

        Assert.Equal(TextOutputBlock.TypeId, migrated.Nodes[1].TypeId);
        Assert.Equal("TextOut", migrated.Nodes[1].Name);
        Assert.Equal(schema, Assert.Single(migrated.Connections).DataSchema);
        Assert.Equal("input", migrated.Connections[0].TargetPortId);
    }

    [Fact]
    public async Task SaveAndLoadAsync_RoundTripsProjectAndFlows()
    {
        var service = new ProjectFileService();
        var flowId = Guid.NewGuid();
        var flow = new FlowDocument(
            flowId,
            "Acquisition",
            [
                new NodeInstance("source-1", "source", 10, 20, "{}"),
                new NodeInstance("sink-1", "sink", 200, 20, "{\"window\":512}"),
            ],
            [new Connection(
                "source-1",
                "out",
                "sink-1",
                "in",
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D)]);

        await service.SaveAsync(projectDirectory, "Project A", [flow], [], CancellationToken.None);

        var loaded = await service.LoadAsync(projectDirectory, CancellationToken.None);

        Assert.Equal("Project A", loaded.Project.Name);
        Assert.Equal(projectDirectory, loaded.ProjectDirectory);
        var loadedFlow = Assert.Single(loaded.Flows);
        Assert.Equal(flow.Id, loadedFlow.Id);
        Assert.Equal(flow.Name, loadedFlow.Name);
        Assert.Equal(flow.Nodes, loadedFlow.Nodes);
        Assert.Equal(flow.Connections, loadedFlow.Connections);
        Assert.Empty(loaded.Dashboards);
        Assert.True(File.Exists(Path.Combine(projectDirectory, "project.json")));
        Assert.True(Directory.EnumerateFiles(Path.Combine(projectDirectory, "flows"), "*.flow.json").Any());
    }

    [Fact]
    public async Task SaveAndLoadAsync_PreservesConnectionDataSchema()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(
            Guid.NewGuid(),
            "Schema flow",
            [
                new NodeInstance("source-1", "source", 10, 20, "{}"),
                new NodeInstance("sink-1", "sink", 200, 20, "{}"),
            ],
            [new Connection(
                "source-1",
                "out",
                "sink-1",
                "in",
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericVector1D)]);

        await service.SaveAsync(projectDirectory, "Project Schema", [flow], [], CancellationToken.None);

        var loaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
        var connection = Assert.Single(Assert.Single(loaded.Flows).Connections);

        Assert.Equal(PortDataSchema.NumericVector1D, connection.DataSchema);
    }

    [Fact]
    public async Task SaveAndLoadAsync_RoundTripsDashboards()
    {
        var service = new ProjectFileService();
        var dashboardId = Guid.NewGuid();
        var dashboard = new DashboardDocument(
            dashboardId,
            "Monitor",
            [
                new DashboardWidget(
                    Guid.NewGuid(),
                    "dataprocesses.output.stream",
                    3,
                    2,
                    4,
                    3,
                    SourceFlowId: "flow-1",
                    SourcePortId: "out"),
            ]);

        await service.SaveAsync(projectDirectory, "Project B", [], [dashboard], CancellationToken.None);

        var loaded = await service.LoadAsync(projectDirectory, CancellationToken.None);

        var loadedDashboard = Assert.Single(loaded.Dashboards);
        Assert.Equal(dashboard.Id, loadedDashboard.Id);
        Assert.Equal(dashboard.Name, loadedDashboard.Name);
        Assert.Equal(dashboard.Widgets, loadedDashboard.Widgets);
        Assert.True(Directory.EnumerateFiles(Path.Combine(projectDirectory, "dashboards"), "*.dashboard.json").Any());
    }

        [Fact]
        public async Task LoadAsync_ReadsLegacyFlowWithoutConnectionSchema()
        {
                var service = new ProjectFileService();
                var flowId = Guid.NewGuid();
                var projectId = Guid.NewGuid();
                var flowFileName = "legacy.flow.json";

                Directory.CreateDirectory(projectDirectory);
                Directory.CreateDirectory(Path.Combine(projectDirectory, "flows"));
                Directory.CreateDirectory(Path.Combine(projectDirectory, "dashboards"));

                var projectJson =
                        $$"""
                        {
                            "schemaVersion": 1,
                            "id": "{{projectId}}",
                            "name": "Legacy Project",
                            "flows": [
                                {
                                    "id": "{{flowId}}",
                                    "name": "Legacy Flow",
                                    "path": "flows/{{flowFileName}}"
                                }
                            ],
                            "dashboards": []
                        }
                        """;

                var flowJson =
                        $$"""
                        {
                            "id": "{{flowId}}",
                            "name": "Legacy Flow",
                            "nodes": [
                                {
                                    "id": "source-1",
                                    "typeId": "source",
                                    "x": 0,
                                    "y": 0,
                                    "settingsJson": "{}",
                                    "isEnabled": true
                                },
                                {
                                    "id": "sink-1",
                                    "typeId": "sink",
                                    "x": 100,
                                    "y": 0,
                                    "settingsJson": "{}",
                                    "isEnabled": true
                                }
                            ],
                            "connections": [
                                {
                                    "sourceNodeId": "source-1",
                                    "sourcePortId": "out",
                                    "targetNodeId": "sink-1",
                                    "targetPortId": "in",
                                    "dataKind": 0
                                }
                            ],
                            "schemaVersion": 1
                        }
                        """;

                await File.WriteAllTextAsync(Path.Combine(projectDirectory, "project.json"), projectJson, CancellationToken.None);
                await File.WriteAllTextAsync(Path.Combine(projectDirectory, "flows", flowFileName), flowJson, CancellationToken.None);

                var loaded = await service.LoadAsync(projectDirectory, CancellationToken.None);
                var loadedFlow = Assert.Single(loaded.Flows);
                var loadedConnection = Assert.Single(loadedFlow.Connections);

                Assert.Equal(PortDataKind.FastStream, loadedConnection.DataKind);
                Assert.Equal(PortDataSchema.Unspecified, loadedConnection.DataSchema);
        }

    [Fact]
    public async Task LoadAsync_MigratesMisspelledHeartRateTypeIds()
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(
            Guid.NewGuid(),
            "Legacy heart rate",
            [
                new NodeInstance("ts-1", "dataprocesses.analysis.hart-rate-st", 0, 0, "{}"),
                new NodeInstance("image-1", "dataprocesses.analysis.hart-rate-image", 100, 0, "{}"),
            ],
            []);
        await service.SaveAsync(projectDirectory, "Legacy", [flow], [], CancellationToken.None);

        var loadedFlow = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);

        Assert.Equal(
            ["dataprocesses.analysis.heart-rate-st", "dataprocesses.analysis.heart-rate-image"],
            loadedFlow.Nodes.Select(static node => node.TypeId));

        await service.SaveAsync(projectDirectory, "Legacy", [loadedFlow], [], CancellationToken.None);
        var savedJson = await File.ReadAllTextAsync(
            Directory.EnumerateFiles(Path.Combine(projectDirectory, "flows"), "*.flow.json").Single(),
            CancellationToken.None);
        Assert.DoesNotContain("hart-rate", savedJson, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(BleInputBlock.LegacyTimeSeriesTypeId, "stream", PortDataSchema.TimeSeries1D)]
    [InlineData(BleInputBlock.LegacyFixedRateTypeId, "stream", PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(BleInputBlock.LegacyVectorTypeId, "vector", PortDataSchema.NumericVector1D)]
    public async Task LoadAsync_MigratesLegacyBleTypesAndConnections(
        string legacyTypeId,
        string legacyPortId,
        PortDataSchema expectedSchema)
    {
        var service = new ProjectFileService();
        var flow = new FlowDocument(
            Guid.NewGuid(),
            "Legacy BLE",
            [
                new NodeInstance("ble-1", legacyTypeId, 0, 0, "{}"),
                new NodeInstance("receiver-1", "receiver", 200, 0, "{}"),
            ],
            [new Connection("ble-1", legacyPortId, "receiver-1", "input", PortDataKind.FastStream)]);
        await service.SaveAsync(projectDirectory, "Legacy BLE", [flow], [], CancellationToken.None);

        var loadedFlow = Assert.Single((await service.LoadAsync(projectDirectory, CancellationToken.None)).Flows);

        Assert.Equal(
            BleInputBlock.TypeId,
            Assert.Single(loadedFlow.Nodes, static node => node.Id == "ble-1").TypeId);
        var connection = Assert.Single(loadedFlow.Connections);
        Assert.Equal(BleInputBlock.DataPortId, connection.SourcePortId);
        Assert.Equal(PortDataKind.FastStream, connection.DataKind);
        Assert.Equal(expectedSchema, connection.DataSchema);

        await service.SaveAsync(projectDirectory, "Migrated BLE", [loadedFlow], [], CancellationToken.None);
        var savedJson = await File.ReadAllTextAsync(
            Directory.EnumerateFiles(Path.Combine(projectDirectory, "flows"), "*.flow.json").Single(),
            CancellationToken.None);
        Assert.DoesNotContain(legacyTypeId, savedJson, StringComparison.Ordinal);
        Assert.Contains(BleInputBlock.DataPortId, savedJson, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(projectDirectory))
        {
            Directory.Delete(projectDirectory, recursive: true);
        }
    }
}
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

using DataProcesses.Core;
using DataProcesses.Nodes.BuiltIn;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvInput;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.PythonOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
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
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.Services;

public sealed class ProjectFileService
{
    public const int CurrentSchemaVersion = 1;

    private const string ProjectFileName = "project.json";
    private const string FlowsDirectoryName = "flows";
    private const string DashboardsDirectoryName = "dashboards";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = true,
    };

    private static readonly IReadOnlyDictionary<string, (string Current, string[] Previous)> RenamedOutputs =
        new Dictionary<string, (string, string[])>(StringComparer.Ordinal)
        {
            [TextOutputBlock.TypeId] = ("TextOut", ["TextOutput", "StreamOutputTS", "StreamOutputFS", "StreamOutputVector"]),
            [ChartOutputBlock.TypeId] = ("ChartOut", ["ChartOutput", "StreamChartTS", "StreamChartFS"]),
            [ImageOutputBlock.TypeId] = ("ImageOut", ["ImageDisplay", "Image Output"]),
            [AudioOutFSBlock.TypeId] = ("AudioOut", ["Wave2Audio", "AudioOutFS"]),
            [TextFileOutputBlock.TypeId] = ("TextFileOut", ["TextFileOutput"]),
            [ImageFileOutputBlock.TypeId] = ("ImageFileOut", ["Image File Output", "ImageFileOutput"]),
            [MovieFileOutputBlock.TypeId] = ("MovieFileOut", ["Movie File Output", "MovieFileOutput"]),
            [CsvOutputBlock.TypeId] = ("CsvOut", ["CsvOutput", "CSV Output"]),
            [PythonOutputBlock.TypeId] = ("PythonOut", ["Python Output", "PythonOutput"]),
        };

    private readonly IReadOnlyDictionary<string, string> legacyTypeIdAliases;

    public ProjectFileService()
        : this(BuiltInNodePlugin.LegacyTypeIdAliases)
    {
    }

    public ProjectFileService(IReadOnlyDictionary<string, string> legacyTypeIdAliases)
    {
        this.legacyTypeIdAliases = legacyTypeIdAliases ?? throw new ArgumentNullException(nameof(legacyTypeIdAliases));
    }

    public async ValueTask SaveAsync(
        string projectDirectory,
        string projectName,
        IReadOnlyList<FlowDocument> flows,
        IReadOnlyList<DashboardDocument>? dashboards,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(projectName);
        ArgumentNullException.ThrowIfNull(flows);

        Directory.CreateDirectory(projectDirectory);

        var flowsDirectory = Path.Combine(projectDirectory, FlowsDirectoryName);
        Directory.CreateDirectory(flowsDirectory);
        var dashboardsDirectory = Path.Combine(projectDirectory, DashboardsDirectoryName);
        Directory.CreateDirectory(dashboardsDirectory);

        var flowReferences = new List<ProjectFlowReference>(flows.Count);
        var dashboardDocuments = dashboards ?? [];
        var dashboardReferences = new List<ProjectDashboardReference>(dashboardDocuments.Count);

        foreach (var flow in flows)
        {
            var fileName = CreateFlowFileName(flow);
            var relativePath = Path.Combine(FlowsDirectoryName, fileName).Replace(Path.DirectorySeparatorChar, '/');
            var flowPath = Path.Combine(projectDirectory, relativePath);

            await WriteJsonAsync(flowPath, flow, cancellationToken).ConfigureAwait(false);
            flowReferences.Add(new ProjectFlowReference(flow.Id, flow.Name, relativePath));
        }

        foreach (var dashboard in dashboardDocuments)
        {
            var fileName = CreateDashboardFileName(dashboard);
            var relativePath = Path.Combine(DashboardsDirectoryName, fileName).Replace(Path.DirectorySeparatorChar, '/');
            var dashboardPath = Path.Combine(projectDirectory, relativePath);

            await WriteJsonAsync(dashboardPath, dashboard, cancellationToken).ConfigureAwait(false);
            dashboardReferences.Add(new ProjectDashboardReference(dashboard.Id, dashboard.Name, relativePath));
        }

        var project = new ProjectDocument(
            CurrentSchemaVersion,
            flows.Count > 0 ? flows[0].Id : Guid.NewGuid(),
            projectName,
            flowReferences,
            dashboardReferences);

        await WriteJsonAsync(Path.Combine(projectDirectory, ProjectFileName), project, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<LoadedProject> LoadAsync(
        string projectDirectory,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectDirectory);

        var projectPath = Path.Combine(projectDirectory, ProjectFileName);
        var project = await ReadJsonAsync<ProjectDocument>(projectPath, cancellationToken).ConfigureAwait(false);

        if (project.SchemaVersion != CurrentSchemaVersion)
        {
            throw new InvalidOperationException($"Unsupported project schema version '{project.SchemaVersion}'.");
        }

        var flowReferences = project.Flows ?? [];
        var dashboardReferences = project.Dashboards ?? [];
        var flows = new List<FlowDocument>(flowReferences.Count);
        var dashboards = new List<DashboardDocument>(dashboardReferences.Count);

        foreach (var flowReference in flowReferences)
        {
            var flowPath = Path.Combine(projectDirectory, flowReference.Path);
            var flow = await ReadJsonAsync<FlowDocument>(flowPath, cancellationToken).ConfigureAwait(false);
            var migratedBleFlow = MigrateLegacyBleInputs(MigrateLegacyFft(MigrateHeartRateNodes(flow)));
            var migratedChartFlow = MigrateLegacyCharts(MigrateLegacyTestSignals(MigrateLegacySerialInputs(migratedBleFlow)));
            var migratedNames = migratedChartFlow with
            {
                Nodes = migratedChartFlow.Nodes.Select(node =>
                    node.TypeId == Image2BreathBlock.TypeId && node.Name == "BreathImage"
                        ? node with { Name = "Image2Breath" }
                        : node.TypeId == Wave2BreathBlock.TypeId && node.Name == "BreathTS"
                            ? node with { Name = "Wave2Breath" }
                            : node.TypeId == HumansImageBlock.TypeId && node.Name == "HumansImage"
                                ? node with { Name = "Image2FaceCount" }
                                : node.TypeId == CameraInputImageBlock.TypeId && node.Name is "CameraInputImage" or "Camera2Image"
                                    ? node with { Name = "CameraIn" }
                                    : node.TypeId == MicInputFSBlock.TypeId && node.Name is "MicInputFS" or "Mic2Wave"
                                        ? node with { Name = "MicIn" }
                                        : node.TypeId == MovieInputImageBlock.TypeId && node.Name is "MovieInputImage" or "MovieFile2Image"
                                            ? node with { Name = "MovieIn" }
                                            : node.TypeId == UVCameraInputImageBlock.TypeId && node.Name is "UVCameraInputImage" or "UVCamera2Image"
                                                ? node with { Name = "UVCameraIn" }
                                                : node.TypeId == CsvInputBlock.TypeId && node.Name is "CsvInput" or "CSV Input"
                                                    ? node with { Name = "CsvIn" }
                                                    : node.TypeId == TestSignalOutputBlock.TypeId && node.Name == "TestSignal Output"
                                                        ? node with { Name = "TestSignal" }
                                                        : node.TypeId == SerialInputBlock.TypeId && node.Name == "Serial Input"
                                                            ? node with { Name = "SerialIn" }
                                                            : node.TypeId == MqttInBlock.TypeId && node.Name == "MQTT_In"
                                                                ? node with { Name = "MqttIn" }
                                                                : node.TypeId == MqttOutBlock.TypeId && node.Name == "MQTT_Out"
                                                                    ? node with { Name = "MqttOut" }
                                                                    : node.TypeId == BleInputBlock.TypeId && node.Name == "BLE Input"
                                                                        ? node with { Name = "BleIn" } : node).ToArray(),
            };
            var migratedTypes = FlowDocumentMigration.MigrateNodeTypeIds(MigrateWaveFilters(migratedNames), legacyTypeIdAliases);
            flows.Add(migratedTypes with
            {
                Nodes = migratedTypes.Nodes.Select(node =>
                    RenamedOutputs.TryGetValue(node.TypeId, out var names)
                    && names.Previous.Contains(node.Name, StringComparer.Ordinal)
                        ? node with { Name = names.Current }
                        : node).ToArray(),
                Connections = RemoveImageOutputPayloadConnections(migratedTypes),
            });
        }

        foreach (var dashboardReference in dashboardReferences)
        {
            var dashboardPath = Path.Combine(projectDirectory, dashboardReference.Path);
            var dashboard = await ReadJsonAsync<DashboardDocument>(dashboardPath, cancellationToken).ConfigureAwait(false);
            dashboards.Add(MigrateRenamedWidgetNames(dashboard, flows));
        }

        return new LoadedProject(project, flows, dashboards, projectDirectory);
    }

    // ImageOut no longer opens an OpenCV window, so its window-configuration Payload input was removed.
    private static IReadOnlyList<Connection> RemoveImageOutputPayloadConnections(FlowDocument flow)
    {
        var imageOutputNodeIds = flow.Nodes
            .Where(static node => node.TypeId == ImageOutputBlock.TypeId)
            .Select(static node => node.Id)
            .ToHashSet(StringComparer.Ordinal);
        return imageOutputNodeIds.Count == 0
            ? flow.Connections
            : flow.Connections.Where(connection =>
                !(connection.TargetPortId == ImageOutputBlock.LegacyPayloadInputPortId
                    && imageOutputNodeIds.Contains(connection.TargetNodeId))).ToArray();
    }

    private static DashboardDocument MigrateRenamedWidgetNames(DashboardDocument dashboard, IReadOnlyList<FlowDocument> flows)
    {
        return dashboard with
        {
            Widgets = dashboard.Widgets.Select(widget =>
            {
                if (widget.WidgetType != "dataprocesses.dashboard.node-block"
                    || !Guid.TryParse(widget.SourceFlowId, out var flowId)
                    || widget.SourcePortId is null
                    || string.IsNullOrWhiteSpace(widget.SettingsJson))
                {
                    return widget;
                }

                var node = flows.FirstOrDefault(flow => flow.Id == flowId)?.Nodes
                    .FirstOrDefault(candidate => candidate.Id == widget.SourcePortId);
                string[] oldTitles = node is not null
                    && RenamedOutputs.TryGetValue(node.TypeId, out var names)
                    && node.Name == names.Current
                    ? names.Previous
                    : node switch
                {
                    { TypeId: CameraInputImageBlock.TypeId, Name: "CameraIn" } => ["CameraInputImage", "Camera2Image"],
                    { TypeId: MicInputFSBlock.TypeId, Name: "MicIn" } => ["MicInputFS", "Mic2Wave"],
                    { TypeId: MovieInputImageBlock.TypeId, Name: "MovieIn" } => ["MovieInputImage", "MovieFile2Image"],
                    { TypeId: UVCameraInputImageBlock.TypeId, Name: "UVCameraIn" } => ["UVCameraInputImage", "UVCamera2Image"],
                    { TypeId: CsvInputBlock.TypeId, Name: "CsvIn" } => ["CsvInput", "CSV Input"],
                    { TypeId: TestSignalOutputBlock.TypeId, Name: "TestSignal" } => ["TestSignal Output"],
                    { TypeId: SerialInputBlock.TypeId, Name: "SerialIn" } => ["Serial Input"],
                    { TypeId: MqttInBlock.TypeId, Name: "MqttIn" } => ["MQTT_In"],
                    { TypeId: MqttOutBlock.TypeId, Name: "MqttOut" } => ["MQTT_Out"],
                    { TypeId: BleInputBlock.TypeId, Name: "BleIn" } => ["BLE Input"],
                    _ => [],
                };
                if (oldTitles.Length == 0)
                {
                    return widget;
                }

                var settings = JsonNode.Parse(widget.SettingsJson) as JsonObject
                    ?? throw new InvalidOperationException("Dashboard widget settings must be a JSON object.");
                if (settings["title"] is not JsonValue title || !title.TryGetValue<string>(out var text) || !oldTitles.Contains(text, StringComparer.Ordinal))
                {
                    return widget;
                }

                settings["title"] = node!.Name;
                return widget with { SettingsJson = settings.ToJsonString() };
            }).ToArray(),
        };
    }

    private static FlowDocument MigrateWaveFilters(FlowDocument flow)
    {
        var schemas = new Dictionary<string, PortDataSchema>(StringComparer.Ordinal);
        var nodes = flow.Nodes.Select(node =>
        {
            if (node.TypeId == WaveFrequencyFilterBlock.LegacyFixedRateTypeId
                || node.TypeId == WaveFrequencyFilterBlock.TypeId)
            {
                var legacyFs = node.TypeId == WaveFrequencyFilterBlock.LegacyFixedRateTypeId;
                var settings = (string.IsNullOrWhiteSpace(node.SettingsJson)
                    ? new JsonObject() : JsonNode.Parse(node.SettingsJson) as JsonObject)
                    ?? throw new InvalidOperationException("WaveFrequencyFilter settings must be a JSON object.");
                if (!settings.ContainsKey("waveFrequencyFilterVersion"))
                {
                    schemas[node.Id] = legacyFs ? PortDataSchema.FixedRateTimeSeries1D : PortDataSchema.TimeSeries1D;
                    if (!legacyFs)
                    {
                        foreach (var key in new[] { "filterType", "type", "kind" })
                        {
                            if (settings[key] is JsonValue value && value.TryGetValue<string>(out var text)
                                && string.Equals(text.Trim(), "notch", StringComparison.OrdinalIgnoreCase))
                            {
                                settings[key] = "bandStop";
                                break;
                            }
                        }
                    }

                    settings["waveFrequencyFilterVersion"] = 1;
                }

                var name = node.Name is "FilterTS" or "FilterFS" ? "WaveFrequencyFilter" : node.Name;
                return node with { TypeId = WaveFrequencyFilterBlock.TypeId, Name = name, SettingsJson = settings.ToJsonString() };
            }

            if (node.TypeId == WaveMovingAverageBlock.TypeId)
            {
                return node with { Name = node.Name == "Moving Average" ? "WaveMovingAverage" : node.Name };
            }

            return node;
        }).ToArray();

        return flow with
        {
            Nodes = nodes,
            Connections = flow.Connections.Select(connection =>
            {
                if (schemas.TryGetValue(connection.SourceNodeId, out var sourceSchema))
                {
                    return connection with { DataSchema = sourceSchema };
                }
                if (schemas.TryGetValue(connection.TargetNodeId, out var targetSchema))
                {
                    return connection with { DataSchema = targetSchema };
                }
                if (connection.DataSchema == PortDataSchema.Unspecified
                    && nodes.Any(node => node.TypeId == WaveMovingAverageBlock.TypeId
                        && (node.Id == connection.SourceNodeId || node.Id == connection.TargetNodeId)))
                {
                    return connection with { DataSchema = PortDataSchema.TimeSeries1D };
                }
                return connection;
            }).ToArray(),
        };
    }

    private static FlowDocument MigrateHeartRateNodes(FlowDocument flow)
    {
        return flow with
        {
            Nodes = flow.Nodes.Select(node =>
            {
                var wave = node.TypeId is HeartRateTSBlock.TypeId or HeartRateTSBlock.LegacyTypeId;
                var image = node.TypeId is HeartRateImageBlock.TypeId or HeartRateImageBlock.LegacyTypeId;
                if (!wave && !image)
                {
                    return node;
                }

                var settings = (string.IsNullOrWhiteSpace(node.SettingsJson)
                    ? new JsonObject() : JsonNode.Parse(node.SettingsJson) as JsonObject)
                    ?? throw new InvalidOperationException("Heart rate settings must be a JSON object.");
                if (!settings.ContainsKey("outputMode"))
                {
                    settings["outputMode"] = "legacy-stream";
                }

                var name = wave && node.Name is "HeartRateTS" or "HartRateTS" ? "Wave2HeartRate"
                    : image && node.Name is "HeartRateImage" or "HartRateImage" ? "Image2HeartRate" : node.Name;
                return node with { Name = name, SettingsJson = settings.ToJsonString() };
            }).ToArray(),
        };
    }

    private static FlowDocument MigrateLegacyFft(FlowDocument flow)
    {
        var oldIds = flow.Nodes.Where(node => node.TypeId == FftTSBlock.LegacySpectrumTypeId)
            .Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var oldFsIds = flow.Nodes.Where(node => node.TypeId == FftFSBlock.TypeId)
            .Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        return flow with
        {
            Nodes = flow.Nodes.Select(node =>
            {
                if (oldFsIds.Contains(node.Id))
                {
                    var settings = (string.IsNullOrWhiteSpace(node.SettingsJson)
                        ? new JsonObject() : JsonNode.Parse(node.SettingsJson) as JsonObject)
                        ?? throw new InvalidOperationException("Legacy FFT_FS settings must be a JSON object.");
                    settings["inputMode"] = "fs";
                    return node with { TypeId = FftTSBlock.TypeId, Name = node.Name == "FFT_FS" ? "FFT" : node.Name,
                        SettingsJson = settings.ToJsonString() };
                }

                return (node.TypeId == FftTSBlock.TypeId && node.Name == "FFT_TS")
                    ? node with { Name = "FFT" }
                    : node;
            }).ToArray(),
            Connections = flow.Connections.Select(connection =>
                oldIds.Contains(connection.TargetNodeId) && connection.TargetPortId == "input"
                    ? connection with { TargetPortId = FftTSBlock.InputPortId, DataSchema = PortDataSchema.TimeSeries1D }
                    : oldFsIds.Contains(connection.TargetNodeId) && connection.TargetPortId == FftFSBlock.InputPortId
                        ? connection with { TargetPortId = FftTSBlock.InputPortId, DataSchema = PortDataSchema.FixedRateTimeSeries1D }
                    : connection).ToArray(),
        };
    }

    private static FlowDocument MigrateLegacyTestSignals(FlowDocument flow)
    {
        var oldFormats = new Dictionary<string, (string Format, PortDataSchema Schema)>(StringComparer.Ordinal)
        {
            [TestSignalOutputBlock.LegacyFixedRateTypeId] = ("FS", PortDataSchema.FixedRateTimeSeries1D),
            [TestSignalOutputBlock.LegacyVectorTypeId] = ("Vector", PortDataSchema.NumericVector1D),
            [TestSignalOutputBlock.LegacyImageTypeId] = ("Image", PortDataSchema.Image2D),
        };
        var migratedSchemas = new Dictionary<string, PortDataSchema>(StringComparer.Ordinal);
        var legacyNodeIds = new HashSet<string>(StringComparer.Ordinal);
        var nodes = flow.Nodes.Select(node =>
        {
            if (!oldFormats.TryGetValue(node.TypeId, out var oldFormat))
            {
                if (node.TypeId == TestSignalOutputBlock.TypeId)
                {
                    migratedSchemas.TryAdd(node.Id, TestSignalOutputSettings.GetFormat(node.SettingsJson));
                }

                return node;
            }

            var settings = (string.IsNullOrWhiteSpace(node.SettingsJson)
                ? new JsonObject() : JsonNode.Parse(node.SettingsJson) as JsonObject)
                ?? throw new InvalidOperationException("Legacy TestSignal settings must be a JSON object.");
            settings["outputFormat"] = oldFormat.Format;
            legacyNodeIds.Add(node.Id);
            migratedSchemas.TryAdd(node.Id, oldFormat.Schema);
            return node with { TypeId = TestSignalOutputBlock.TypeId, SettingsJson = settings.ToJsonString() };
        }).ToArray();

        return flow with
        {
            Nodes = nodes,
            Connections = flow.Connections.Select(connection =>
                connection.SourcePortId == TestSignalOutputBlock.StreamPortId
                && migratedSchemas.TryGetValue(connection.SourceNodeId, out var schema)
                && (legacyNodeIds.Contains(connection.SourceNodeId) || connection.DataSchema == PortDataSchema.Unspecified
                    || schema == PortDataSchema.FixedRateTimeSeries1D && connection.DataSchema == PortDataSchema.TimeSeries1D)
                    ? connection with { DataSchema = schema }
                    : connection).ToArray(),
        };
    }

    private static FlowDocument MigrateLegacySerialInputs(FlowDocument flow)
    {
        var oldIds = flow.Nodes.Where(node => node.TypeId == SerialInputBlock.LegacyVectorTypeId)
            .Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var serialSettings = flow.Nodes.Where(node => node.TypeId == SerialInputBlock.TypeId)
            .GroupBy(node => node.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().SettingsJson, StringComparer.Ordinal);

        return flow with
        {
            Nodes = flow.Nodes.Select(node =>
            {
                if (!oldIds.Contains(node.Id))
                {
                    return node;
                }

                var settings = (string.IsNullOrWhiteSpace(node.SettingsJson)
                    ? new JsonObject() : JsonNode.Parse(node.SettingsJson) as JsonObject)
                    ?? throw new InvalidOperationException("Legacy Serial Input settings must be a JSON object.");
                settings["outputFormat"] = "Vector";
                return node with { TypeId = SerialInputBlock.TypeId, SettingsJson = settings.ToJsonString() };
            }).ToArray(),
            Connections = flow.Connections.Select(connection => oldIds.Contains(connection.SourceNodeId)
                && connection.SourcePortId == "vector"
                    ? connection with
                    {
                        SourcePortId = SerialInputBlock.DataPortId,
                        DataSchema = PortDataSchema.NumericVector1D,
                    }
                    : serialSettings.TryGetValue(connection.SourceNodeId, out var settings) && connection.SourcePortId == SerialInputBlock.DataPortId
                        && connection.DataSchema == PortDataSchema.Unspecified
                            ? connection with { DataSchema = SerialInputSettings.FromJson(settings).Format }
                            : connection).ToArray(),
        };
    }

    private static FlowDocument MigrateLegacyBleInputs(FlowDocument flow)
    {
        Dictionary<string, PortDataSchema>? schemaByNodeId = null;
        NodeInstance[]? migratedNodes = null;

        for (var index = 0; index < flow.Nodes.Count; index++)
        {
            var node = flow.Nodes[index];
            if (!BleInputBlock.LegacyTypeSchemas.TryGetValue(node.TypeId, out var schema))
            {
                continue;
            }

            schemaByNodeId ??= new Dictionary<string, PortDataSchema>(StringComparer.Ordinal);
            schemaByNodeId.TryAdd(node.Id, schema);
            migratedNodes ??= [.. flow.Nodes];
            migratedNodes[index] = node with { TypeId = BleInputBlock.TypeId };
        }

        if (schemaByNodeId is null || migratedNodes is null)
        {
            return flow;
        }

        var migratedConnections = flow.Connections
            .Select(connection => schemaByNodeId.TryGetValue(connection.SourceNodeId, out var schema)
                ? connection with
                {
                    SourcePortId = BleInputBlock.DataPortId,
                    DataKind = PortDataKind.FastStream,
                    DataSchema = schema,
                }
                : connection)
            .ToArray();

        return flow with
        {
            Nodes = migratedNodes,
            Connections = migratedConnections,
        };
    }

    private static FlowDocument MigrateLegacyCharts(FlowDocument flow)
    {
        var oldFixedRateIds = flow.Nodes
            .Where(node => node.TypeId == DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput.ChartOutputBlock.LegacyFixedRateTypeId)
            .Select(node => node.Id)
            .ToHashSet(StringComparer.Ordinal);
        if (oldFixedRateIds.Count == 0)
        {
            return flow;
        }

        return flow with
        {
            Connections = flow.Connections.Select(connection =>
                oldFixedRateIds.Contains(connection.TargetNodeId) && connection.TargetPortId == "input"
                    ? connection with
                    {
                        TargetPortId = "stream-1",
                        DataSchema = PortDataSchema.FixedRateTimeSeries1D,
                    }
                    : connection).ToArray(),
        };
    }

    private static string CreateDashboardFileName(DashboardDocument dashboard)
    {
        var safeName = string.Join(
            '-',
            dashboard.Name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "dashboard";
        }

        return $"{safeName}-{dashboard.Id:N}.dashboard.json";
    }

    private static string CreateFlowFileName(FlowDocument flow)
    {
        var safeName = string.Join(
            '-',
            flow.Name.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "flow";
        }

        return $"{safeName}-{flow.Id:N}.flow.json";
    }

    private static async ValueTask WriteJsonAsync<T>(
        string path,
        T value,
        CancellationToken cancellationToken)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, value, JsonOptions, cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<T> ReadJsonAsync<T>(
        string path,
        CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var value = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);

        return value ?? throw new InvalidOperationException($"Could not read JSON document '{path}'.");
    }
}
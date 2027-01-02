using System.ComponentModel;
using System.Globalization;
using System.Collections.ObjectModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using CommunityToolkit.Mvvm.Input;

using DataProcesses.Core;
using DataProcesses.Desktop.Services;
using DataProcesses.Desktop.Resources;
using DataProcesses.Engine;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;
using DataProcesses.Nodes.BuiltIn.Blocks.FilterTS;
using DataProcesses.Nodes.BuiltIn.Blocks.MovingAverage;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputTS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartVector;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartFS;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.StreamOutputVector;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalImg;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalTS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalVec;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

public sealed class FlowEditorViewModel : ViewModelBase
{
    private const string NodeDashboardWidgetType = "dataprocesses.dashboard.node-block";
    private const string TriggerNodeTypeId = "dataprocesses.trigger";
    private const string CameraInputImageNodeTypeId = "dataprocesses.input.camera-image";
    private const string TriggerButtonContentKind = "button-trigger";
    private const string ImageContentKind = "image";
    private const string ValueContentKind = "value";
    private const string AudioOutputContentKind = "audio-output";
    private const string PayloadOutputNodeTypeId = "dataprocesses.output.payload";
    private const string CsvOutputNodeTypeId = "dataprocesses.output.csv";
    private const string CsvOutputInputPortId = "input";
    private const int MaximumPayloadDashboardLogLines = 500;
    private const int MaximumStreamDashboardSamples = 500;
    private const int FftEqualizerWidth = 160;
    private const int FftEqualizerHeight = 80;
    private const int RunLoopDelayMilliseconds = 100;
    private const double CanvasNodeWidth = 180;
    private const double CanvasPortPanelMargin = 8;
    private const double CanvasPortGlyphSize = 18;
    private const double CanvasNodeHeaderHeight = 34;
    private const double CanvasPortRowHeight = 22;
    private const double CanvasPortCenterOffset = 17;

    private sealed record FlowWorkspaceState(
        FlowDocument Document,
        IReadOnlyList<ValidationIssueViewModel> ValidationIssues,
        IReadOnlyList<ExecutionLogEntryViewModel> ExecutionLogs,
        FlowExecutionState ExecutionState,
        bool IsDirty);

    private readonly IReadOnlyDictionary<string, INodeFactory> factoriesByTypeId;
    private readonly FlowRunner runner;
    private readonly ProjectFileService projectFileService;
    private readonly Func<IReadOnlyList<DashboardDocument>> getDashboardDocuments;
    private readonly Action<IReadOnlyList<DashboardDocument>> loadDashboardDocuments;
    private readonly Action markDashboardsClean;
    private readonly List<FlowDocument> additionalFlows = [];
    private readonly Dictionary<Guid, FlowWorkspaceState> flowWorkspaceById = [];
    private readonly Dictionary<string, StreamChartVectorHistory> streamChartVectorHistoryByNodeId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StreamChartTSHistory> streamChartStHistoryByNodeId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, StreamChartTSHistory> streamChartFSHistoryByNodeId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> textOutputDashboardRevisions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ChartOutputSessionState> chartOutputStates = new(StringComparer.Ordinal);
    private Guid flowId = Guid.NewGuid();
    private FlowListItemViewModel? selectedFlow;
    private bool isLoadingFlows;
    private bool isSaving;
    private bool isApplyingFlowState;
    private bool isCanvasEditingEnabled = true;
    private bool isDebugExecution;
    private long triggerExecutionSessionId;
    private long runtimeExecutionStep;
    private long? runStartedUnixNanoseconds;
    private DateTimeOffset? runStartedVectorTimestamp;
    private CanvasNodeViewModel? selectedNode;
    private PaletteNodeViewModel? selectedPaletteNode;
    private CanvasPortViewModel? pendingConnectionSource;
    private CanvasPortViewModel? pendingConnectionTarget;
    private double previewConnectionEndX;
    private double previewConnectionEndY;
    private bool isConnectionAnimationActive;
    private bool showPreviewConnection;
    private string connectionHintText = "Click an output port to start connecting.";
    private CancellationTokenSource? runCancellationTokenSource;
    private readonly Func<int> getDashboardFramesPerSecond;
    private readonly TimeProvider dashboardTimeProvider;
    private readonly Func<string, ImageFrame, bool>? publishDashboardImage;
    private readonly Dictionary<string, (CanvasNodeViewModel Node, ImageFrame Frame)> liveDashboardImages = new(StringComparer.Ordinal);
    // Scheduled time of the current Dashboard refresh slot, not the time the last refresh ran.
    private long? lastDashboardUpdateTimestamp;
    private string flowName = "Untitled flow";
    private string projectName = "Untitled project";
    private string projectDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "DataProcesses",
        "UntitledProject");
    private string interactionStatus = "Drag a Block from the Node Library onto the canvas.";
    private FlowExecutionState executionState = FlowExecutionState.Stopped;
    private double nextNodeX = 80;
    private double nextNodeY = 80;
    private double zoom = 1;

    public FlowEditorViewModel(
        IEnumerable<INodeFactory> factories,
        FlowRunner runner,
        ProjectFileService projectFileService,
        Func<IReadOnlyList<DashboardDocument>>? getDashboardDocuments = null,
        Action<IReadOnlyList<DashboardDocument>>? loadDashboardDocuments = null,
        Action? markDashboardsClean = null,
        Func<int>? getDashboardFramesPerSecond = null,
        TimeProvider? dashboardTimeProvider = null,
        Func<string, ImageFrame, bool>? publishDashboardImage = null)
    {
        ArgumentNullException.ThrowIfNull(factories);
        ArgumentNullException.ThrowIfNull(runner);
        ArgumentNullException.ThrowIfNull(projectFileService);

        var factoryList = factories.ToArray();
        factoriesByTypeId = factoryList.ToDictionary(static factory => factory.Definition.TypeId, StringComparer.Ordinal);
        this.runner = runner;
        this.projectFileService = projectFileService;
        this.getDashboardDocuments = getDashboardDocuments ?? (() => Array.Empty<DashboardDocument>());
        this.loadDashboardDocuments = loadDashboardDocuments ?? (_ => { });
        this.markDashboardsClean = markDashboardsClean ?? (() => { });
        this.getDashboardFramesPerSecond = getDashboardFramesPerSecond
            ?? (() => DashboardViewModel.DefaultDashboardFramesPerSecond);
        this.dashboardTimeProvider = dashboardTimeProvider ?? TimeProvider.System;
        this.publishDashboardImage = publishDashboardImage;
        Palette = new NodePaletteViewModel(factoryList);
        Inspector = new InspectorViewModel();

        AddNodeCommand = new RelayCommand<PaletteNodeViewModel>(AddNode);
        SelectPaletteNodeCommand = new RelayCommand<PaletteNodeViewModel>(SelectPaletteNode);
        PortClickCommand = new RelayCommand<CanvasPortViewModel>(_ => { });
        SelectNodeCommand = new RelayCommand<CanvasNodeViewModel>(SelectNode);
        TriggerNodeCommand = new RelayCommand<CanvasNodeViewModel>(TriggerNode);
        DeleteSelectedCommand = new RelayCommand(DeleteSelected, () => SelectedNode is not null);
        DeleteNodeCommand = new RelayCommand<CanvasNodeViewModel>(DeleteNode);
        DeleteConnectionCommand = new RelayCommand<CanvasConnectionViewModel>(DeleteConnection);
        ValidateCommand = new RelayCommand(Validate);
        RunCommand = new AsyncRelayCommand(RunAsync);
        StopCommand = new RelayCommand(StopRun, () => ExecutionState is FlowExecutionState.Running or FlowExecutionState.Starting);
        ClearExecutionLogsCommand = new RelayCommand(ClearExecutionLogs);
        SaveCommand = new AsyncRelayCommand(SaveAsync);
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        NewFlowCommand = new RelayCommand(NewFlow);
        AddFlowCommand = new RelayCommand(AddFlow);
        RemoveFlowCommand = new RelayCommand(RemoveSelectedFlow);
        ZoomInCommand = new RelayCommand(() => Zoom = Math.Min(2, Zoom + 0.1));
        ZoomOutCommand = new RelayCommand(() => Zoom = Math.Max(0.4, Zoom - 0.1));

        var initialFlow = new FlowListItemViewModel(flowId, FlowName);
        Flows.Add(initialFlow);
        SelectedFlow = initialFlow;
    }

    public NodePaletteViewModel Palette { get; }

    public InspectorViewModel Inspector { get; }

    public ObservableCollection<CanvasNodeViewModel> Nodes { get; } = [];

    public ObservableCollection<CanvasConnectionViewModel> Connections { get; } = [];

    public ObservableCollection<ValidationIssueViewModel> ValidationIssues { get; } = [];

    public ObservableCollection<ExecutionLogEntryViewModel> ExecutionLogs { get; } = [];

    public ObservableCollection<FlowListItemViewModel> Flows { get; } = [];

    public IRelayCommand<PaletteNodeViewModel> AddNodeCommand { get; }

    public IRelayCommand<PaletteNodeViewModel> SelectPaletteNodeCommand { get; }

    public IRelayCommand<CanvasPortViewModel> PortClickCommand { get; }

    public IRelayCommand<CanvasNodeViewModel> SelectNodeCommand { get; }

    public IRelayCommand<CanvasNodeViewModel> TriggerNodeCommand { get; }

    public IRelayCommand DeleteSelectedCommand { get; }

    public IRelayCommand<CanvasNodeViewModel> DeleteNodeCommand { get; }

    public IRelayCommand<CanvasConnectionViewModel> DeleteConnectionCommand { get; }

    public IRelayCommand ValidateCommand { get; }

    public IAsyncRelayCommand RunCommand { get; }

    public IRelayCommand StopCommand { get; }

    public IRelayCommand ClearExecutionLogsCommand { get; }

    public IAsyncRelayCommand SaveCommand { get; }

    public IAsyncRelayCommand LoadCommand { get; }

    public IRelayCommand NewFlowCommand { get; }

    public IRelayCommand AddFlowCommand { get; }

    public IRelayCommand RemoveFlowCommand { get; }

    public IRelayCommand ZoomInCommand { get; }

    public IRelayCommand ZoomOutCommand { get; }

    public CanvasNodeViewModel? SelectedNode
    {
        get => selectedNode;
        set
        {
            if (ReferenceEquals(selectedNode, value))
            {
                return;
            }

            // Inspector ComboBoxes push empty selections back while they rebind; those must not reach the settings
            // of either the previously selected node or the next one.
            var previous = selectedNode;
            SetInspectorBinding(previous, value, isBinding: true);
            try
            {
                SetProperty(ref selectedNode, value);
                foreach (var node in Nodes)
                {
                    node.IsSelected = ReferenceEquals(node, selectedNode);
                }

                Inspector.SelectedNode = selectedNode;
                OnPropertyChanged(nameof(HasSelectedNode));
                DeleteSelectedCommand.NotifyCanExecuteChanged();
            }
            finally
            {
                SetInspectorBinding(previous, value, isBinding: false);
            }
        }
    }

    private static void SetInspectorBinding(CanvasNodeViewModel? previous, CanvasNodeViewModel? next, bool isBinding)
    {
        if (previous is not null)
        {
            previous.IsInspectorBinding = isBinding;
        }

        if (next is not null)
        {
            next.IsInspectorBinding = isBinding;
        }
    }

    public bool HasSelectedNode => SelectedNode is not null;

    public PaletteNodeViewModel? SelectedPaletteNode
    {
        get => selectedPaletteNode;
        private set
        {
            if (SetProperty(ref selectedPaletteNode, value))
            {
                OnPropertyChanged(nameof(CanvasPlacementHint));
            }
        }
    }

    public string CanvasPlacementHint => SelectedPaletteNode is null
        ? "Drag a Block from the Node Library onto the canvas."
        : $"Drag {SelectedPaletteNode.DisplayName} onto the canvas to place it.";

    public string InteractionStatus
    {
        get => interactionStatus;
        set => SetProperty(ref interactionStatus, value);
    }

    public string GetExecutionLogsClipboardText()
    {
        if (ExecutionLogs.Count == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        foreach (var log in ExecutionLogs)
        {
            builder.AppendLine(log.ClipboardText);
        }

        return builder.ToString();
    }

    public string FlowName
    {
        get => flowName;
        set
        {
            if (SetProperty(ref flowName, value) && SelectedFlow is not null)
            {
                SelectedFlow.Name = value;
                if (!isLoadingFlows && !isApplyingFlowState)
                {
                    MarkCurrentFlowDirty();
                }
            }
        }
    }

    public FlowListItemViewModel? SelectedFlow
    {
        get => selectedFlow;
        set
        {
            if (ReferenceEquals(selectedFlow, value))
            {
                return;
            }

            if (!isLoadingFlows)
            {
                PersistCurrentFlow();
            }

            if (SetProperty(ref selectedFlow, value) && value is not null)
            {
                LoadFlowById(value.Id);
            }
        }
    }

    public string ProjectName
    {
        get => projectName;
        set => SetProperty(ref projectName, value);
    }

    public string ProjectDirectory
    {
        get => projectDirectory;
        set => SetProperty(ref projectDirectory, value);
    }

    public FlowExecutionState ExecutionState
    {
        get => executionState;
        private set
        {
            if (SetProperty(ref executionState, value))
            {
                StopCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public double Zoom
    {
        get => zoom;
        set => SetProperty(ref zoom, value);
    }

    public string PendingConnectionLabel => pendingConnectionSource is null
        ? "No pending connection"
        : $"Connecting from {pendingConnectionSource.Node.DisplayName}.{pendingConnectionSource.DisplayName}";

    public bool ShowPreviewConnection
    {
        get => showPreviewConnection;
        private set => SetProperty(ref showPreviewConnection, value);
    }

    public CanvasPortViewModel? PendingConnectionTarget
    {
        get => pendingConnectionTarget;
        private set => SetProperty(ref pendingConnectionTarget, value);
    }

    public bool IsConnectionAnimationActive
    {
        get => isConnectionAnimationActive;
        private set => SetProperty(ref isConnectionAnimationActive, value);
    }

    public string ConnectionHintText
    {
        get => connectionHintText;
        private set => SetProperty(ref connectionHintText, value);
    }

    public double PreviewConnectionStartX => pendingConnectionSource is null
        ? 0
        : GetPortCenterX(pendingConnectionSource);

    public double PreviewConnectionStartY => pendingConnectionSource is null
        ? 0
        : GetPortCenterY(pendingConnectionSource);

    public double PreviewConnectionEndX
    {
        get => previewConnectionEndX;
        set
        {
            if (SetProperty(ref previewConnectionEndX, value))
            {
                OnPropertyChanged(nameof(PreviewConnectionPath));
            }
        }
    }

    public double PreviewConnectionEndY
    {
        get => previewConnectionEndY;
        set
        {
            if (SetProperty(ref previewConnectionEndY, value))
            {
                OnPropertyChanged(nameof(PreviewConnectionPath));
            }
        }
    }

    public string PreviewConnectionPath =>
        FormattableString.Invariant($"M {PreviewConnectionStartX} {PreviewConnectionStartY} C {PreviewConnectionStartX + 70} {PreviewConnectionStartY - 20}, {PreviewConnectionEndX - 70} {PreviewConnectionEndY + 20}, {PreviewConnectionEndX} {PreviewConnectionEndY}");

    public bool IsCanvasEditingEnabled
    {
        get => isCanvasEditingEnabled;
        private set => SetProperty(ref isCanvasEditingEnabled, value);
    }

    public void StartPendingConnection(CanvasPortViewModel port)
    {
        if (!IsCanvasEditingEnabled || port is null)
        {
            return;
        }

        pendingConnectionSource = port.IsOutput ? port : null;
        pendingConnectionTarget = null;
        ShowPreviewConnection = port.IsOutput;
        IsConnectionAnimationActive = port.IsOutput;
        ConnectionHintText = port.IsOutput
            ? $"Connecting from {port.Node.DisplayName}.{port.DisplayName}. Hold and release on another port to finish."
            : "Click an output port to start connecting.";
        InteractionStatus = ConnectionHintText;
        OnPropertyChanged(nameof(PendingConnectionLabel));
        OnPropertyChanged(nameof(PreviewConnectionStartX));
        OnPropertyChanged(nameof(PreviewConnectionStartY));
        OnPropertyChanged(nameof(PreviewConnectionPath));
        PreviewConnectionEndX = PreviewConnectionStartX;
        PreviewConnectionEndY = PreviewConnectionStartY;
    }

    public void UpdatePendingConnectionTarget(CanvasPortViewModel? port)
    {
        if (pendingConnectionSource is null)
        {
            return;
        }

        pendingConnectionTarget = port;

        if (port is null)
        {
            return;
        }

        PreviewConnectionEndX = GetPortCenterX(port);
        PreviewConnectionEndY = GetPortCenterY(port);
    }

    private static double GetPortCenterX(CanvasPortViewModel port)
    {
        return port.IsOutput
            ? port.Node.X + CanvasNodeWidth - CanvasPortPanelMargin - (CanvasPortGlyphSize / 2)
            : port.Node.X + CanvasPortPanelMargin + (CanvasPortGlyphSize / 2);
    }

    private static double GetPortCenterY(CanvasPortViewModel port)
    {
        var ports = port.IsOutput ? port.Node.Outputs : port.Node.Inputs;
        var index = 0;
        foreach (var candidate in ports)
        {
            if (string.Equals(candidate.Id, port.Id, StringComparison.Ordinal))
            {
                break;
            }

            index++;
        }

        return port.Node.Y + CanvasNodeHeaderHeight + index * CanvasPortRowHeight + CanvasPortCenterOffset;
    }

    public void HandlePortConnection(CanvasPortViewModel? sourcePort, CanvasPortViewModel? targetPort)
    {
        if (sourcePort is null || targetPort is null || !IsCanvasEditingEnabled)
        {
            CancelPendingConnection();
            return;
        }

        if (sourcePort.IsOutput && targetPort.IsInput)
        {
            if (!ConnectionValidator.CanConnect(sourcePort.Definition, targetPort.Definition))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.IncompatiblePorts,
                    $"Cannot connect {sourcePort.DisplayName} to {targetPort.DisplayName}.",
                    targetPort.Node.Id)));
                ConnectionHintText = $"Incompatible connection: {sourcePort.DisplayName} → {targetPort.DisplayName}.";
                InteractionStatus = ConnectionHintText;
                CancelPendingConnection();
                return;
            }

            var connection = new Connection(
                sourcePort.Node.Id,
                sourcePort.Id,
                targetPort.Node.Id,
                targetPort.Id,
                sourcePort.DataKind,
                DataSchema: ResolveConnectionDataSchema(sourcePort.Definition, targetPort.Definition, sourcePort.Node, targetPort.Node));
            var connections = Connections.Select(static connectionViewModel => connectionViewModel.Connection).Append(connection).ToArray();
            RebuildConnections(connections);
            Validate();
            MarkCurrentFlowDirty();
            ConnectionHintText = $"Connected {sourcePort.Node.DisplayName}.{sourcePort.DisplayName} → {targetPort.Node.DisplayName}.{targetPort.DisplayName}.";
            InteractionStatus = ConnectionHintText;
        }
        else
        {
            CancelPendingConnection();
            return;
        }

        pendingConnectionSource = null;
        pendingConnectionTarget = null;
        ShowPreviewConnection = false;
        IsConnectionAnimationActive = false;
        OnPropertyChanged(nameof(PendingConnectionLabel));
        OnPropertyChanged(nameof(PreviewConnectionPath));
    }

    public void CancelPendingConnection()
    {
        pendingConnectionSource = null;
        pendingConnectionTarget = null;
        ShowPreviewConnection = false;
        IsConnectionAnimationActive = false;
        ConnectionHintText = "Click an output port to start connecting.";
        InteractionStatus = ConnectionHintText;
        OnPropertyChanged(nameof(PendingConnectionLabel));
        OnPropertyChanged(nameof(PreviewConnectionPath));
    }

    public void ApplyWorkspaceMode(WorkspaceRunMode mode)
    {
        IsCanvasEditingEnabled = mode == WorkspaceRunMode.Edit;

        if (mode == WorkspaceRunMode.Edit)
        {
            isDebugExecution = false;
            InteractionStatus = "Edit mode: drag a Block from the Node Library onto the canvas.";
        }
        else
        {
            InteractionStatus = mode == WorkspaceRunMode.RunDebug
                ? "Debug run mode: editing is locked while execution runs."
                : "Run mode: editing is locked while execution runs.";
        }
    }

    public async Task StartExecutionAsync(bool debugMode)
    {
        if (ExecutionState is FlowExecutionState.Starting or FlowExecutionState.Running)
        {
            return;
        }

        isDebugExecution = debugMode;
        ResetAudioOutputRuntimeControls();
        await RunAsync().ConfigureAwait(true);
    }

    public void StopExecution()
    {
        if (ExecutionState is FlowExecutionState.Starting or FlowExecutionState.Running)
        {
            StopRun();
        }

        isDebugExecution = false;
    }

    public void MoveNode(CanvasNodeViewModel node, double deltaX, double deltaY)
    {
        if (!IsCanvasEditingEnabled)
        {
            return;
        }

        ArgumentNullException.ThrowIfNull(node);

        node.X += deltaX / Zoom;
        node.Y += deltaY / Zoom;
        RefreshConnections();
        MarkCurrentFlowDirty();
    }

    public CanvasNodeViewModel PlacePaletteNode(PaletteNodeViewModel paletteNode, double canvasX, double canvasY)
    {
        ArgumentNullException.ThrowIfNull(paletteNode);

        var node = AddNodeAt(paletteNode, canvasX, canvasY);
        InteractionStatus = $"Placed {paletteNode.DisplayName} at {canvasX:0}, {canvasY:0}.";
        return node;
    }

    private void AddNode(PaletteNodeViewModel? paletteNode)
    {
        if (!IsCanvasEditingEnabled)
        {
            return;
        }

        if (paletteNode is null)
        {
            return;
        }

        if (!paletteNode.IsAvailable)
        {
            InteractionStatus = paletteNode.InfoText;
            return;
        }

        AddNodeAt(paletteNode, nextNodeX, nextNodeY);
        nextNodeX += 48;
        nextNodeY += 36;
    }

    private CanvasNodeViewModel AddNodeAt(PaletteNodeViewModel paletteNode, double x, double y)
    {
        if (!paletteNode.IsAvailable)
        {
            throw new InvalidOperationException(paletteNode.InfoText);
        }

        var initialSettingsJson = CreateInitialSettingsJson(paletteNode.TypeId);
        var node = new CanvasNodeViewModel(
            new NodeInstance(GetNextNodeId(), paletteNode.TypeId, Math.Max(0, x), Math.Max(0, y), initialSettingsJson, Name: paletteNode.Title),
            paletteNode.Definition);

        AddCanvasNode(node);
        SelectNode(node);
        RefreshConnections();
        SynchronizeDashboardWidgetForNode(node);
        MarkCurrentFlowDirty();
        return node;
    }

    private static string CreateInitialSettingsJson(string nodeTypeId)
    {
        if (nodeTypeId is BleInputBlock.TypeId or BleNotifyBlock.TypeId)
        {
            var settings = BleInputSettings.Default;
            return JsonSerializer.Serialize(new
            {
                deviceId = settings.DeviceId,
                deviceName = settings.DeviceName,
                autoConnect = settings.AutoConnect,
                serviceUuid = settings.ServiceUuid,
                notifyCharacteristicUuid = settings.NotifyCharacteristicUuid,
                channelCount = settings.ChannelCount,
                timeoutMilliseconds = settings.TimeoutMilliseconds,
                sampleRateHertz = settings.SampleRateHertz,
                format = settings.Format.ToString(),
                numericType = settings.NumericType.ToString(),
                byteOrder = settings.ByteOrder.ToString(),
            });
        }

        if (string.Equals(nodeTypeId, TestSignalVecBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                waveType = "oneShot",
                frequency = 10.0,
                amplitude = 1.0,
                length = 16,
                samplePeriodMillis = 1.0,
                isEnabled = true,
                payloadThrough = true,
            });
        }

        if (string.Equals(nodeTypeId, TestSignalImgBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                type = "number",
                kind = "mono",
                frequency = 1.0,
                width = 100,
                height = 100,
                isEnabled = true,
                payloadThrough = true,
            });
        }

        if (string.Equals(nodeTypeId, CameraInputImageBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                mode = "Camera",
                deviceIndex = 0,
                width = 1920,
                height = 1080,
                continuousCapture = false,
                isPlay = false,
                fps = 10.0,
                autoGain = true,
                isWhiteBalanceAuto = true,
                whiteBalanceTemperature = 4500,
                moviePath = string.Empty,
                movieWidth = 640,
                movieHeight = 480,
            });
        }

        if (string.Equals(nodeTypeId, "dataprocesses.input.uv-camera-image", StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                deviceIndex = 0,
                width = 1920,
                height = 1080,
                fps = 10.0,
                isPlay = true,
                isWhiteBalanceAuto = true,
                whiteBalanceTemperature = 4500,
            });
        }

        if (string.Equals(nodeTypeId, MovieInputImageBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                moviePath = string.Empty,
                fps = 10.0,
                width = 640,
                height = 480,
                isPlay = true,
            });
        }

        if (nodeTypeId is HeartRateTSBlock.TypeId or HeartRateImageBlock.TypeId)
        {
            return JsonSerializer.Serialize(new { outputMode = "rate-stream" });
        }

        if (string.Equals(nodeTypeId, Wave2BreathBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                method = "breathBelt",
                emitAnomalyEvents = true,
                peakThresholdFraction = 0.55,
                coughSpikeThresholdFraction = 0.75,
                minimumBreathIntervalMilliseconds = 1500.0,
                maximumBreathIntervalMilliseconds = 10000.0,
                coughRefractoryMilliseconds = 1000.0,
            });
        }

        if (string.Equals(nodeTypeId, MovingAverageBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                windowMode = "samples",
                windowSize = MovingAverageSettings.Default.WindowSize,
                windowDurationMilliseconds = MovingAverageSettings.Default.WindowDurationMilliseconds,
            });
        }

        if (string.Equals(nodeTypeId, FilterTSBlock.TypeId, StringComparison.Ordinal))
        {
            return JsonSerializer.Serialize(new
            {
                filterType = "lowPass",
                waveFrequencyFilterVersion = 1,
                cutoffFrequencyHertz = FilterTSSettings.Default.CutoffFrequencyHertz,
                lowerCutoffFrequencyHertz = FilterTSSettings.Default.LowerCutoffFrequencyHertz,
                upperCutoffFrequencyHertz = FilterTSSettings.Default.UpperCutoffFrequencyHertz,
                order = FilterTSSettings.Default.Order,
            });
        }

        return "{}";
    }

    private int GetRunLoopDelayMilliseconds(FlowRunResult? result = null, TimeSpan? elapsedPassTime = null)
    {
        if (Nodes.Any(static node => node.IsEnabled && node.IsMicInputFSNode))
        {
            return 1;
        }

        var imageSourceFramesPerSecond = Nodes
            .Where(static node => node.IsEnabled
                && (node.IsMovieInputImageNode
                    || node.IsUVCameraInputImageNode
                    || node.IsCameraInputImageNode))
            .Select(static node => node.IsMovieInputImageNode
                ? node.MovieInputImageFramesPerSecond
                : node.CameraInputImageFramesPerSecond)
            .DefaultIfEmpty(double.NaN)
            .Max();
        var configuredFramesPerSecond = double.IsNaN(imageSourceFramesPerSecond)
            ? 1000.0 / RunLoopDelayMilliseconds
            : imageSourceFramesPerSecond;
        var runLoopDelayMilliseconds = Math.Max(1, (int)Math.Floor(1000.0 / configuredFramesPerSecond));
        if (result is null)
        {
            return runLoopDelayMilliseconds;
        }

        foreach (var output in result.OutputPackets)
        {
            if (output.Packet is not FastStreamFrame frame || frame.SampleCount == 0 || !frame.HasValidTiming)
            {
                continue;
            }

            var feedsAudioOutput = Connections.Any(connection =>
                string.Equals(connection.Connection.SourceNodeId, output.NodeId, StringComparison.Ordinal)
                && string.Equals(connection.Connection.SourcePortId, output.OutputPortId, StringComparison.Ordinal)
                && Nodes.Any(node => node.IsAudioOutFSNode
                    && string.Equals(node.Id, connection.Connection.TargetNodeId, StringComparison.Ordinal)));
            if (!feedsAudioOutput)
            {
                continue;
            }

            var frameDurationMilliseconds = Math.Max(
                1,
                (int)Math.Ceiling(frame.SampleCount * 1000.0 / frame.GetSampleRateHertz()));
            runLoopDelayMilliseconds = Math.Min(runLoopDelayMilliseconds, frameDurationMilliseconds);
        }

        // Image sources set a frame period between pass starts; waiting the full period after a pass
        // (capture, processing and dashboard work) would lower the achieved frame rate.
        if (!double.IsNaN(imageSourceFramesPerSecond) && elapsedPassTime is { } elapsed
            && runLoopDelayMilliseconds == (int)Math.Floor(1000.0 / imageSourceFramesPerSecond))
        {
            return Math.Max(1, (int)Math.Ceiling(1000.0 / imageSourceFramesPerSecond - elapsed.TotalMilliseconds));
        }

        return runLoopDelayMilliseconds;
    }

    private bool ShouldUpdateDashboard()
    {
        var framesPerSecond = Math.Clamp(getDashboardFramesPerSecond(), 1, 60);
        var currentTimestamp = dashboardTimeProvider.GetTimestamp();
        if (lastDashboardUpdateTimestamp is not long scheduledTimestamp)
        {
            lastDashboardUpdateTimestamp = currentTimestamp;
            return true;
        }

        // A pass that arrives slightly early must not drop a whole refresh when the flow runs near the
        // Dashboard rate. Advancing the slot by exactly one period keeps the average at the configured rate.
        var period = TimeSpan.FromSeconds(1.0 / framesPerSecond);
        var elapsed = dashboardTimeProvider.GetElapsedTime(scheduledTimestamp, currentTimestamp);
        if (elapsed < period * 0.75)
        {
            return false;
        }

        lastDashboardUpdateTimestamp = elapsed >= period * 2
            ? currentTimestamp
            : scheduledTimestamp + (long)Math.Round(period.TotalSeconds * dashboardTimeProvider.TimestampFrequency);
        return true;
    }

    private void SelectPaletteNode(PaletteNodeViewModel? paletteNode)
    {
        SelectedPaletteNode = paletteNode;
        InteractionStatus = paletteNode is null
            ? "Drag a Block from the Node Library onto the canvas."
            : !paletteNode.IsAvailable ? paletteNode.InfoText
            : $"Drag {paletteNode.DisplayName} onto the canvas, then release it.";
    }

    private void SelectNode(CanvasNodeViewModel? node)
    {
        SelectedNode = node;
    }

    private void DeleteSelected()
    {
        if (!IsCanvasEditingEnabled)
        {
            return;
        }

        if (SelectedNode is null)
        {
            return;
        }

        DeleteNode(SelectedNode);
    }

    private void DeleteNode(CanvasNodeViewModel? node)
    {
        if (!IsCanvasEditingEnabled || node is null)
        {
            return;
        }

        SelectedNode = null;
        node.PropertyChanged -= CanvasNodePropertyChanged;
        Nodes.Remove(node);
        RebuildConnections(GetDocument().Connections.Where(connection =>
            !string.Equals(connection.SourceNodeId, node.Id, StringComparison.Ordinal)
            && !string.Equals(connection.TargetNodeId, node.Id, StringComparison.Ordinal)).ToArray());
        RemoveDashboardWidgetForNode(node);
        MarkCurrentFlowDirty();
    }

    private void DeleteConnection(CanvasConnectionViewModel? connectionViewModel)
    {
        if (!IsCanvasEditingEnabled || connectionViewModel is null)
        {
            return;
        }

        var remainingConnections = Connections
            .Select(static connection => connection.Connection)
            .Where(connection => !IsSameConnection(connection, connectionViewModel.Connection))
            .ToArray();

        if (remainingConnections.Length == Connections.Count)
        {
            return;
        }

        RebuildConnections(remainingConnections);
        Validate();
        MarkCurrentFlowDirty();
        InteractionStatus = "Connection deleted.";
    }

    public void UpdateConnectionTag(CanvasConnectionViewModel? connectionViewModel, string? tag)
    {
        if (!IsCanvasEditingEnabled || connectionViewModel is null)
        {
            return;
        }

        var normalizedTag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim();
        var changed = false;
        var updatedConnections = Connections
            .Select(static connection => connection.Connection)
            .Select(connection =>
            {
                if (!IsSameConnection(connection, connectionViewModel.Connection))
                {
                    return connection;
                }

                if (string.Equals(connection.Tag, normalizedTag, StringComparison.Ordinal))
                {
                    return connection;
                }

                changed = true;
                return connection with { Tag = normalizedTag };
            })
            .ToArray();

        if (!changed)
        {
            return;
        }

        RebuildConnections(updatedConnections);
        MarkCurrentFlowDirty();
        InteractionStatus = string.IsNullOrWhiteSpace(normalizedTag)
            ? "Connection tag cleared."
            : $"Connection tag set to '{normalizedTag}'.";
    }

    private static bool IsSameConnection(Connection left, Connection right)
    {
        return string.Equals(left.SourceNodeId, right.SourceNodeId, StringComparison.Ordinal)
            && string.Equals(left.SourcePortId, right.SourcePortId, StringComparison.Ordinal)
            && string.Equals(left.TargetNodeId, right.TargetNodeId, StringComparison.Ordinal)
            && string.Equals(left.TargetPortId, right.TargetPortId, StringComparison.Ordinal)
            && left.DataKind == right.DataKind
            && left.DataSchema == right.DataSchema;
    }

    private void HandlePortClick(CanvasPortViewModel? port)
    {
        if (!IsCanvasEditingEnabled)
        {
            return;
        }

        if (port is null)
        {
            return;
        }

        SelectNode(port.Node);

        if (port.IsOutput)
        {
            pendingConnectionSource = port;
            ShowPreviewConnection = true;
            IsConnectionAnimationActive = true;
            ConnectionHintText = $"Connecting from {port.Node.DisplayName}.{port.DisplayName}. Click an input port to finish.";
            InteractionStatus = $"Connecting {port.Node.DisplayName}.{port.DisplayName}.";
            OnPropertyChanged(nameof(PendingConnectionLabel));
            OnPropertyChanged(nameof(PreviewConnectionStartX));
            OnPropertyChanged(nameof(PreviewConnectionStartY));
            PreviewConnectionEndX = port.Node.X + 220;
            PreviewConnectionEndY = port.Node.Y + 60;
            return;
        }

        if (pendingConnectionSource is null)
        {
            ConnectionHintText = "Click an output port to start connecting.";
            InteractionStatus = "Click an output port to start connecting.";
            return;
        }

        var source = pendingConnectionSource;
        pendingConnectionSource = null;
        ShowPreviewConnection = false;
        IsConnectionAnimationActive = false;
        ConnectionHintText = $"Connected {source.Node.DisplayName}.{source.DisplayName} → {port.Node.DisplayName}.{port.DisplayName}.";
        InteractionStatus = $"Connected {source.Node.DisplayName}.{source.DisplayName} → {port.Node.DisplayName}.{port.DisplayName}.";
        OnPropertyChanged(nameof(PendingConnectionLabel));

        if (!ConnectionValidator.CanConnect(source.Definition, port.Definition))
        {
            ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                FlowValidationSeverity.Error,
                FlowValidationIssueCode.IncompatiblePorts,
                $"Cannot connect {source.DisplayName} to {port.DisplayName}.",
                port.Node.Id)));
            ConnectionHintText = $"Incompatible connection: {source.DisplayName} → {port.DisplayName}.";
            InteractionStatus = ConnectionHintText;
            return;
        }

        var connection = new Connection(
            source.Node.Id,
            source.Id,
            port.Node.Id,
            port.Id,
            source.DataKind,
            DataSchema: ResolveConnectionDataSchema(source.Definition, port.Definition, source.Node, port.Node));
        var connections = Connections.Select(static connectionViewModel => connectionViewModel.Connection).Append(connection).ToArray();
        RebuildConnections(connections);
        Validate();
        MarkCurrentFlowDirty();
    }

    private PortDataSchema ResolveConnectionDataSchema(PortDefinition source, PortDefinition target, CanvasNodeViewModel sourceNode, CanvasNodeViewModel targetNode)
    {
        if (sourceNode.IsUnifiedTestSignal && source.Id == TestSignalOutputBlock.StreamPortId)
        {
            return sourceNode.SelectedTestSignalOutputSchema;
        }

        if (sourceNode.IsSerialInputNode)
        {
            return sourceNode.SelectedSerialInputSchema;
        }

        if (source.SupportedDataSchemas is { Count: > 0 } supportedSchemas)
        {
            if (source.MatchingInputPortId is { Length: > 0 } inputId)
            {
                var incoming = Connections.FirstOrDefault(item =>
                    item.Connection.TargetNodeId == sourceNode.Id && item.Connection.TargetPortId == inputId);
                if (incoming is not null && supportedSchemas.Contains(incoming.Connection.DataSchema))
                {
                    return incoming.Connection.DataSchema;
                }
            }

            var linkedOutput = targetNode.Outputs.FirstOrDefault(port =>
                port.Definition.MatchingInputPortId == target.Id);
            if (linkedOutput is not null)
            {
                var outgoing = Connections.FirstOrDefault(item =>
                    item.Connection.SourceNodeId == targetNode.Id && item.Connection.SourcePortId == linkedOutput.Id);
                if (outgoing is not null && supportedSchemas.Contains(outgoing.Connection.DataSchema))
                {
                    return outgoing.Connection.DataSchema;
                }
            }

            if (target.SupportedDataSchemas is { Count: > 0 } && targetNode.IsChartOutputNode)
            {
                return targetNode.SelectedChartInputSchema;
            }

            if (target.SupportedDataSchemas is { Count: > 0 } && targetNode.IsTextOutputSettingsNode)
            {
                return targetNode.SelectedTextOutputSchema;
            }

            if (target.SupportedDataSchemas is { Count: > 0 } && targetNode.IsLineOutputNode)
            {
                return targetNode.SelectedSerialOutSchema;
            }

            if (target.SupportedDataSchemas is { Count: > 0 } && targetNode.IsFftOrWaveletNode)
            {
                return targetNode.SelectedFftInputSchema;
            }

            return target.DataSchema != PortDataSchema.Unspecified
                ? target.DataSchema
                : supportedSchemas[0];
        }

        return source.DataSchema;
    }

    private void Validate()
    {
        ValidationIssues.Clear();
        var result = FlowValidator.Validate(GetDocument(), factoriesByTypeId.Values.Select(static factory => factory.Definition));

        foreach (var issue in result.Issues)
        {
            ValidationIssues.Add(new ValidationIssueViewModel(issue));
        }

        foreach (var connection in Connections)
        {
            var source = connection.SourceNode;
            var inputSchema = connection.Connection.DataSchema == PortDataSchema.Unspecified
                ? connection.SourcePort.Definition.DataSchema : connection.Connection.DataSchema;
            if ((connection.TargetNode.IsFftNode
                    && inputSchema != PortDataSchema.Unspecified
                    && inputSchema != connection.TargetNode.SelectedFftInputSchema)
                || (source.IsFftNode
                    && ((source.FftInputModeIndex == 2 && connection.SourcePort.Id != FftTSBlock.MatrixPortId)
                        || (source.FftInputModeIndex != 2 && connection.SourcePort.Id == FftTSBlock.MatrixPortId)
                        || (source.FftInputModeIndex == 1 && connection.SourcePort.Id == FftTSBlock.SpectrumPortId))))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    FftStrings.Mismatch, source.Id, connection.Connection)));
            }

            if ((connection.TargetNode.IsWaveletNode
                    && inputSchema != PortDataSchema.Unspecified
                    && inputSchema != connection.TargetNode.SelectedFftInputSchema)
                || (source.IsWaveletNode
                    && ((source.FftInputModeIndex == 2 && connection.SourcePort.Id != WaveletBlock.MatrixPortId)
                        || (source.FftInputModeIndex != 2 && connection.SourcePort.Id == WaveletBlock.MatrixPortId))))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    WaveletStrings.Mismatch, source.Id, connection.Connection)));
            }

            if (source.IsImage2BreathNode
                && ((source.Image2BreathOutputModeIndex == 0 && connection.SourcePort.Id == Image2BreathBlock.OutputPortId)
                    || (source.Image2BreathOutputModeIndex != 0 && connection.SourcePort.Id == Image2BreathBlock.JsonOutputPortId)))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    Image2BreathStrings.InactiveOutput, source.Id, connection.Connection)));
            }

            if (source.IsHeartRateNode
                && ((source.HeartRateOutputModeIndex == 0 && connection.SourcePort.Id == HeartRateTSBlock.OutputPortId)
                    || (source.HeartRateOutputModeIndex != 0 && connection.SourcePort.Id == HeartRateTSBlock.JsonOutputPortId)))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    HeartRateStrings.InactiveOutput, source.Id, connection.Connection)));
            }

            if (source.IsWave2BreathNode
                && ((source.Wave2BreathOutputModeIndex == 0 && connection.SourcePort.Id == Wave2BreathBlock.RateOutputPortId)
                    || (source.Wave2BreathOutputModeIndex != 0 && connection.SourcePort.Id == Wave2BreathBlock.JsonRateOutputPortId)))
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    Wave2BreathStrings.InactiveOutput, source.Id, connection.Connection)));
            }

            if (source.IsSerialInputNode && connection.Connection.DataSchema != source.SelectedSerialInputSchema)
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    SerialInputStrings.FormatMismatch, source.Id, connection.Connection)));
            }

            if (source.IsUnifiedTestSignal && connection.SourcePort.Id == TestSignalOutputBlock.StreamPortId
                && connection.Connection.DataSchema != source.SelectedTestSignalOutputSchema)
            {
                ValidationIssues.Add(new ValidationIssueViewModel(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    TestSignalOutputStrings.FormatMismatch, source.Id, connection.Connection)));
            }
        }
    }

    private async Task RunAsync()
    {
        triggerExecutionSessionId++;
        ExecutionLogs.Clear();
        // Each run has a fresh camera state, so an earlier Capture click would otherwise take a picture again.
        foreach (var camera in Nodes.Where(static node => node.IsCameraInputImageNode))
        {
            camera.DiscardPendingTrigger();
        }

        runCancellationTokenSource?.Dispose();
        runCancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = runCancellationTokenSource.Token;
        InteractionStatus = isDebugExecution
            ? "Running flow in debug mode."
            : "Running flow.";
        ExecutionState = FlowExecutionState.Starting;
        runtimeExecutionStep = 0;
        lastDashboardUpdateTimestamp = null;
        runStartedUnixNanoseconds = null;
        runStartedVectorTimestamp = null;
        streamChartVectorHistoryByNodeId.Clear();
        streamChartStHistoryByNodeId.Clear();
        streamChartFSHistoryByNodeId.Clear();
        textOutputDashboardRevisions.Clear();
        chartOutputStates.Clear();
        liveDashboardImages.Clear();
        var session = new FlowExecutionSession();
        // Intended start of the current pass; measuring from it lets the next wait absorb timer overshoot.
        var passScheduledTimestamp = dashboardTimeProvider.GetTimestamp();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var runTask = runner.RunAsync(GetRuntimeDocument(), session, cancellationToken).AsTask();
                while (!runTask.IsCompleted && Nodes.Any(static node => node.IsChartOutputNode))
                {
                    var framesPerSecond = Math.Clamp(getDashboardFramesPerSecond(), 1, 60);
                    await Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(1.0 / framesPerSecond))).ConfigureAwait(true);
                    if (!runTask.IsCompleted)
                    {
                        CaptureChartStates(session);
                        if (chartOutputStates.Count > 0
                            && Nodes.Any(static node => node.IsChartOutputNode && node.ShowOnDashboard)
                            && ShouldUpdateDashboard())
                        {
                            foreach (var chart in Nodes.Where(static node => node.IsChartOutputNode && node.ShowOnDashboard))
                            {
                                UpdateChartOutputWidget(chart);
                            }
                        }
                    }
                }

                var result = await runTask.ConfigureAwait(true);
                ApplyRunResult(result, session);

                if (result.State == FlowExecutionState.Faulted)
                {
                    ExecutionState = result.State;
                    InteractionStatus = "Flow run faulted.";
                    return;
                }

                ExecutionState = FlowExecutionState.Running;
                runtimeExecutionStep++;
                var delayMilliseconds = GetRunLoopDelayMilliseconds(
                    result,
                    dashboardTimeProvider.GetElapsedTime(passScheduledTimestamp));
                passScheduledTimestamp = dashboardTimeProvider.GetTimestamp()
                    + delayMilliseconds * dashboardTimeProvider.TimestampFrequency / 1000;
                await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(true);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            PersistLiveDashboardImages();

            if (cancellationToken.IsCancellationRequested)
            {
                ExecutionState = FlowExecutionState.Stopped;
                InteractionStatus = "Flow stopped.";
                runtimeExecutionStep = 0;
                runStartedUnixNanoseconds = null;
                runStartedVectorTimestamp = null;
                streamChartVectorHistoryByNodeId.Clear();
                streamChartStHistoryByNodeId.Clear();
                streamChartFSHistoryByNodeId.Clear();
            }

            ReleaseSession(session);
        }
    }

    private void ReleaseSession(FlowExecutionSession session)
    {
        try
        {
            session.Dispose();
        }
        catch (AggregateException exception)
        {
            // Nothing awaits the Run command, so an escaping cleanup error would terminate the application.
            var message = $"Failed to release flow resources: {string.Join("; ", exception.InnerExceptions.Select(static inner => inner.Message))}";
            InteractionStatus = message;
            ExecutionLogs.Add(new ExecutionLogEntryViewModel(
                new FlowExecutionLogEntry(DateTimeOffset.UtcNow, FlowExecutionLogLevel.Error, message)));
        }
    }

    private void ApplyRunResult(FlowRunResult result, FlowExecutionSession session)
    {
        ValidationIssues.Clear();
        foreach (var issue in result.ValidationIssues)
        {
            ValidationIssues.Add(new ValidationIssueViewModel(issue));
        }

        foreach (var log in result.Logs)
        {
            ExecutionLogs.Add(new ExecutionLogEntryViewModel(log));
        }

        CaptureChartStates(session);
        UpdateDashboardWidgetsFromRunResult(result, session);
    }

    private void CaptureChartStates(FlowExecutionSession session)
    {
        foreach (var chart in Nodes.Where(static node => node.IsChartOutputNode))
        {
            if (session.TryGetState<ChartOutputSessionState>(chart.Id, out var state) && state is not null)
            {
                chartOutputStates[chart.Id] = state;
                var names = state.GetSeriesNames();
                for (var index = 0; index < names.Count; index++)
                {
                    if (names[index] is { } name)
                    {
                        var existing = chart.ChartSeries[index];
                        chart.UpdateChartSeries(index + 1, existing.IsAvailable ? existing.Name : name, true);
                    }
                }
            }
        }
    }

    private void StopRun()
    {
        ResetAudioOutputRuntimeControls();
        runCancellationTokenSource?.Cancel();
        ExecutionState = FlowExecutionState.Stopping;
    }

    private void ResetAudioOutputRuntimeControls()
    {
        foreach (var node in Nodes.Where(static candidate => candidate.IsAudioOutFSNode))
        {
            if (!node.AudioOutFSIsMuted && !node.AudioOutFSIsRecording)
            {
                continue;
            }

            var settings = ReadSettingsObject(node.SettingsJson);
            settings["isMuted"] = false;
            settings["isRecording"] = false;
            node.SettingsJson = settings.ToJsonString();
        }
    }

    private void ClearExecutionLogs()
    {
        ExecutionLogs.Clear();
        PersistWorkspaceState(GetDocument());
    }

    private async Task SaveAsync()
    {
        PersistCurrentFlow();
        isSaving = true;

        try
        {
            await projectFileService.SaveAsync(
                ProjectDirectory,
                ProjectName,
                [..additionalFlows],
                getDashboardDocuments(),
                CancellationToken.None).ConfigureAwait(true);

            MarkAllFlowsClean();
            markDashboardsClean();
        }
        finally
        {
            isSaving = false;
        }
    }

    private async Task LoadAsync()
    {
        var loadedProject = await projectFileService.LoadAsync(ProjectDirectory, CancellationToken.None).ConfigureAwait(true);
        ProjectName = loadedProject.Project.Name;
        loadDashboardDocuments(loadedProject.Dashboards);

        isLoadingFlows = true;
        try
        {
            Flows.Clear();
            additionalFlows.Clear();
            flowWorkspaceById.Clear();

            if (loadedProject.Flows.Count == 0)
            {
                InitializeSingleNewFlow();
                return;
            }

            additionalFlows.AddRange(loadedProject.Flows);
            foreach (var flow in loadedProject.Flows)
            {
                flowWorkspaceById[flow.Id] = new FlowWorkspaceState(
                    flow,
                    [],
                    [],
                    FlowExecutionState.Stopped,
                    false);
            }

            foreach (var flow in loadedProject.Flows)
            {
                Flows.Add(new FlowListItemViewModel(flow.Id, flow.Name));
            }

            SelectedFlow = Flows[0];
        }
        finally
        {
            isLoadingFlows = false;
        }
    }

    private void NewFlow()
    {
        ResetCurrentFlowState();
    }

    private void AddFlow()
    {
        PersistCurrentFlow();

        var newFlowId = Guid.NewGuid();
        var newFlowName = $"Flow {Flows.Count + 1}";

        isLoadingFlows = true;
        try
        {
            var item = new FlowListItemViewModel(newFlowId, newFlowName);
            Flows.Add(item);
            SelectedFlow = item;
        }
        finally
        {
            isLoadingFlows = false;
        }

        flowId = newFlowId;
        FlowName = newFlowName;
        ResetCurrentFlowState();
        MarkCurrentFlowClean();
    }

    private void RemoveSelectedFlow()
    {
        if (Flows.Count <= 1 || SelectedFlow is null)
        {
            return;
        }

        var removedFlowId = SelectedFlow.Id;
        var removeIndex = Flows.IndexOf(SelectedFlow);

        isLoadingFlows = true;
        try
        {
            Flows.RemoveAt(removeIndex);
            additionalFlows.RemoveAll(flow => flow.Id == removedFlowId);
            flowWorkspaceById.Remove(removedFlowId);

            var nextIndex = Math.Max(0, removeIndex - 1);
            SelectedFlow = Flows[nextIndex];
        }
        finally
        {
            isLoadingFlows = false;
        }
    }

    private void InitializeSingleNewFlow()
    {
        flowId = Guid.NewGuid();
        FlowName = "Untitled flow";
        var item = new FlowListItemViewModel(flowId, FlowName);
        Flows.Add(item);
        SelectedFlow = item;
        ResetCurrentFlowState();
        PersistCurrentFlow();
    }

    private void ResetCurrentFlowState()
    {
        UnsubscribeCanvasNodes();
        Nodes.Clear();
        Connections.Clear();
        ValidationIssues.Clear();
        ExecutionLogs.Clear();
        SelectedNode = null;
        pendingConnectionSource = null;
        ShowPreviewConnection = false;
        IsConnectionAnimationActive = false;
        ConnectionHintText = "Click an output port to start connecting.";
        SelectedPaletteNode = null;
        nextNodeX = 80;
        nextNodeY = 80;
        ExecutionState = FlowExecutionState.Stopped;
        OnPropertyChanged(nameof(PendingConnectionLabel));
    }

    private FlowDocument GetDocument()
    {
        return new FlowDocument(
            flowId,
            FlowName,
            Nodes.Select(static node => node.ToNodeInstance()).ToArray(),
            Connections.Select(static connection => connection.Connection).ToArray());
    }

    private FlowDocument GetRuntimeDocument()
    {
        return new FlowDocument(
            flowId,
            FlowName,
            Nodes.Select(node => new NodeInstance(
                node.Id,
                node.TypeId,
                node.X,
                node.Y,
                BuildRuntimeSettingsJsonForNode(node),
                node.Name,
                node.Description,
                node.IsEnabled,
                node.ShowOnDashboard,
                node.DashboardGridWidth,
                node.DashboardGridHeight)).ToArray(),
            Connections.Select(static connection => connection.Connection).ToArray());
    }

    private string BuildRuntimeSettingsJsonForNode(CanvasNodeViewModel node)
    {
        var runtimeSettingsJson = node.BuildRuntimeSettingsJson(triggerExecutionSessionId);
        var settings = ReadSettingsObject(runtimeSettingsJson);

        if (node.IsStartStopNode)
        {
            settings["executionStep"] = runtimeExecutionStep;
        }

        if (!string.Equals(node.TypeId, CsvOutputNodeTypeId, StringComparison.Ordinal))
        {
            return settings.ToJsonString();
        }

        settings["executionSessionId"] = triggerExecutionSessionId;

        var bindings = new JsonArray();
        foreach (var connection in Connections.Select(static connection => connection.Connection)
                     .Where(connection =>
                         string.Equals(connection.TargetNodeId, node.Id, StringComparison.Ordinal)
                         && string.Equals(connection.TargetPortId, CsvOutputInputPortId, StringComparison.Ordinal)
                         && connection.DataKind == PortDataKind.FastStream))
        {
            bindings.Add(new JsonObject
            {
                ["sourceNodeId"] = connection.SourceNodeId,
                ["sourcePortId"] = connection.SourcePortId,
                ["tag"] = connection.Tag ?? string.Empty,
            });
        }

        settings["inputBindings"] = bindings;
        return settings.ToJsonString();
    }

    private static JsonObject ReadSettingsObject(string settingsJson)
    {
        try
        {
            return JsonNode.Parse(settingsJson) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }

    public void TriggerNodeById(string nodeId)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return;
        }

        var node = Nodes.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, nodeId, StringComparison.Ordinal)
            && candidate.IsDashboardActionNode);

        if (node is null)
        {
            return;
        }

        TriggerNode(node);
    }

    public void ToggleAudioOutputMuteByNodeId(string nodeId)
    {
        ToggleAudioOutputSetting(nodeId, static node => node.ToggleAudioOutFSMute());
    }

    public void ToggleAudioOutputRecordingByNodeId(string nodeId)
    {
        ToggleAudioOutputSetting(nodeId, static node => node.ToggleAudioOutFSRecording());
    }

    private void ToggleAudioOutputSetting(string nodeId, Action<CanvasNodeViewModel> toggle)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            return;
        }

        var node = Nodes.FirstOrDefault(candidate =>
            candidate.IsAudioOutFSNode
            && string.Equals(candidate.Id, nodeId, StringComparison.Ordinal));
        if (node is null)
        {
            return;
        }

        toggle(node);
    }

    private void LoadFlow(FlowDocument flow)
    {
        chartOutputStates.Clear();
        isApplyingFlowState = true;

        try
        {
            flowId = flow.Id;
            FlowName = flow.Name;
            UnsubscribeCanvasNodes();
            Nodes.Clear();

            foreach (var node in flow.Nodes)
            {
                if (factoriesByTypeId.TryGetValue(node.TypeId, out var factory))
                {
                    AddCanvasNode(new CanvasNodeViewModel(node, factory.Definition));
                }
            }

            RebuildConnections(flow.Connections);
            SelectedNode = Nodes.FirstOrDefault();

            if (flowWorkspaceById.TryGetValue(flow.Id, out var workspace))
            {
                ValidationIssues.Clear();
                foreach (var issue in workspace.ValidationIssues)
                {
                    ValidationIssues.Add(issue);
                }

                ExecutionLogs.Clear();
                foreach (var log in workspace.ExecutionLogs)
                {
                    ExecutionLogs.Add(log);
                }

                ExecutionState = workspace.ExecutionState;
                if (SelectedFlow is not null)
                {
                    SelectedFlow.IsDirty = workspace.IsDirty;
                }
            }
            else
            {
                Validate();
                MarkCurrentFlowClean();
            }
        }
        finally
        {
            isApplyingFlowState = false;
        }
    }

    private void PersistCurrentFlow()
    {
        var current = GetDocument();
        var index = additionalFlows.FindIndex(flow => flow.Id == current.Id);

        if (index >= 0)
        {
            additionalFlows[index] = current;
        }
        else
        {
            additionalFlows.Add(current);
        }

        PersistWorkspaceState(current);
    }

    private void LoadFlowById(Guid flowIdToLoad)
    {
        var flow = additionalFlows.FirstOrDefault(candidate => candidate.Id == flowIdToLoad);
        if (flow is null)
        {
            return;
        }

        LoadFlow(flow);
    }

    private void PersistWorkspaceState(FlowDocument document)
    {
        flowWorkspaceById[document.Id] = new FlowWorkspaceState(
            document,
            [..ValidationIssues],
            [..ExecutionLogs],
            ExecutionState,
            SelectedFlow?.IsDirty ?? false);
    }

    private void MarkCurrentFlowDirty()
    {
        if (isLoadingFlows || isSaving || SelectedFlow is null)
        {
            return;
        }

        SelectedFlow.IsDirty = true;
        PersistWorkspaceState(GetDocument());
    }

    private void MarkCurrentFlowClean()
    {
        if (SelectedFlow is null)
        {
            return;
        }

        SelectedFlow.IsDirty = false;
        PersistWorkspaceState(GetDocument());
    }

    private void MarkAllFlowsClean()
    {
        foreach (var flow in Flows)
        {
            flow.IsDirty = false;
        }

        foreach (var flowDocument in additionalFlows)
        {
            if (flowWorkspaceById.TryGetValue(flowDocument.Id, out var workspace))
            {
                flowWorkspaceById[flowDocument.Id] = workspace with { IsDirty = false };
            }
        }
    }

    private void RebuildConnections(IEnumerable<Connection> connections)
    {
        var resolvedConnections = connections.ToArray();
        for (var pass = 0; pass < Nodes.Count; pass++)
        {
            var changed = false;
            foreach (var node in Nodes)
            {
                foreach (var output in node.Outputs)
                {
                    if (output.Definition.MatchingInputPortId is not { Length: > 0 } inputId)
                    {
                        continue;
                    }

                    var incoming = resolvedConnections.Where(connection =>
                        connection.TargetNodeId == node.Id && connection.TargetPortId == inputId).Take(2).ToArray();
                    if (incoming.Length != 1 || incoming[0].DataSchema == PortDataSchema.Unspecified
                        || output.Definition.SupportedDataSchemas is not { Count: > 0 } supported
                        || !supported.Contains(incoming[0].DataSchema))
                    {
                        continue;
                    }

                    for (var index = 0; index < resolvedConnections.Length; index++)
                    {
                        var connection = resolvedConnections[index];
                        if (connection.SourceNodeId == node.Id && connection.SourcePortId == output.Id
                            && connection.DataSchema != incoming[0].DataSchema)
                        {
                            resolvedConnections[index] = connection with { DataSchema = incoming[0].DataSchema };
                            changed = true;
                        }
                    }
                }
            }

            if (!changed)
            {
                break;
            }
        }

        Connections.Clear();
        foreach (var chart in Nodes.Where(static node => node.IsChartOutputNode))
        {
            chart.SetResolvedChartInputSchema(PortDataSchema.TimeSeries1D);
            foreach (var series in chart.ChartSeries)
            {
                chart.UpdateChartSeries(series.Index, null, false);
            }
        }

        foreach (var node in Nodes.Where(static node => node.IsBleInputNode))
        {
            node.SetBleInputOutputSchema(PortDataSchema.TimeSeries1D);
        }

        foreach (var connection in resolvedConnections)
        {
            var sourceNode = Nodes.FirstOrDefault(node => string.Equals(node.Id, connection.SourceNodeId, StringComparison.Ordinal));
            var targetNode = Nodes.FirstOrDefault(node => string.Equals(node.Id, connection.TargetNodeId, StringComparison.Ordinal));
            var sourcePort = sourceNode?.Outputs.FirstOrDefault(port => string.Equals(port.Id, connection.SourcePortId, StringComparison.Ordinal));
            var targetPort = targetNode?.Inputs.FirstOrDefault(port => string.Equals(port.Id, connection.TargetPortId, StringComparison.Ordinal));

            if (sourceNode is not null && targetNode is not null && sourcePort is not null && targetPort is not null)
            {
                var normalizedConnection = connection.DataSchema == PortDataSchema.TimeSeries1D
                    && sourcePort.Definition.DataSchema == PortDataSchema.FixedRateTimeSeries1D
                        ? connection with { DataSchema = PortDataSchema.FixedRateTimeSeries1D }
                        : connection;
                Connections.Add(new CanvasConnectionViewModel(normalizedConnection, sourceNode, sourcePort, targetNode, targetPort));
                if (targetNode.IsChartOutputNode && ChartOutputBlock.TryGetInputIndex(targetPort.Id, out var chartIndex))
                {
                    targetNode.UpdateChartSeries(chartIndex, $"{sourceNode.DisplayName} / {sourcePort.DisplayName}", true);
                    if (chartIndex == 1)
                    {
                        var isFixed = sourcePort.Definition.SupportedDataSchemas is not { Count: > 0 };
                        var schema = isFixed ? sourcePort.Definition.DataSchema : normalizedConnection.DataSchema;
                        targetNode.SetResolvedChartInputSchema(schema, isFixed);
                    }
                }
                if (targetNode.IsTextOutputSettingsNode
                    && sourcePort.Definition.SupportedDataSchemas is { Count: > 0 })
                {
                    targetNode.SetResolvedTextOutputSchema(normalizedConnection.DataSchema);
                }

                if (sourceNode.IsBleInputNode
                    && (normalizedConnection.DataSchema is PortDataSchema.TimeSeries1D
                        or PortDataSchema.FixedRateTimeSeries1D
                        or PortDataSchema.NumericVector1D))
                {
                    sourceNode.SetBleInputOutputSchema(normalizedConnection.DataSchema);
                }
            }
        }
    }

    private void RefreshConnections()
    {
        foreach (var connection in Connections)
        {
            connection.Refresh();
        }
    }

    private void AddCanvasNode(CanvasNodeViewModel node)
    {
        node.PropertyChanged += CanvasNodePropertyChanged;
        Nodes.Add(node);
    }

    private void UnsubscribeCanvasNodes()
    {
        foreach (var node in Nodes)
        {
            node.PropertyChanged -= CanvasNodePropertyChanged;
        }
    }

    private void CanvasNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not CanvasNodeViewModel node || isApplyingFlowState)
        {
            return;
        }

        if (e.PropertyName is nameof(CanvasNodeViewModel.Name)
            or nameof(CanvasNodeViewModel.IsEnabled)
            or nameof(CanvasNodeViewModel.ShowOnDashboard)
            or nameof(CanvasNodeViewModel.DashboardGridWidth)
            or nameof(CanvasNodeViewModel.DashboardGridHeight)
            or nameof(CanvasNodeViewModel.DashboardTextWrapEnabled))
        {
            SynchronizeDashboardWidgetForNode(node);
            if (node.IsChartOutputNode)
            {
                UpdateChartOutputWidget(node);
            }
            MarkCurrentFlowDirty();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.Image2BreathOutputModeIndex) && node.IsImage2BreathNode)
        {
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.HeartRateOutputModeIndex) && node.IsHeartRateNode)
        {
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.Wave2BreathOutputModeIndex) && node.IsWave2BreathNode)
        {
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedTestSignalOutputSchema) && node.IsUnifiedTestSignal)
        {
            var updated = Connections.Select(item =>
                item.Connection.SourceNodeId == node.Id && item.Connection.SourcePortId == TestSignalOutputBlock.StreamPortId
                    ? item.Connection with { DataSchema = node.SelectedTestSignalOutputSchema }
                    : item.Connection).ToArray();
            RebuildConnections(updated);
            SynchronizeDashboardWidgetForNode(node);
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedSerialInputSchema) && node.IsSerialInputNode)
        {
            var updated = Connections.Select(item => item.Connection.SourceNodeId == node.Id
                ? item.Connection with { DataSchema = node.SelectedSerialInputSchema }
                : item.Connection).ToArray();
            RebuildConnections(updated);
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedChartInputSchema) && node.IsChartOutputNode)
        {
            var updated = Connections.Select(static item => item.Connection).Select(connection =>
            {
                if (connection.TargetNodeId != node.Id || connection.TargetPortId != ChartOutputBlock.GetInputPortId(1))
                {
                    return connection;
                }
                var source = Nodes.FirstOrDefault(candidate => candidate.Id == connection.SourceNodeId);
                var output = source?.Outputs.FirstOrDefault(port => port.Id == connection.SourcePortId);
                return output?.Definition.SupportedDataSchemas is { Count: > 0 }
                    ? connection with { DataSchema = node.SelectedChartInputSchema } : connection;
            }).ToArray();
            RebuildConnections(updated);
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedFftInputSchema) && node.IsFftOrWaveletNode)
        {
            var updated = Connections.Select(static item => item.Connection).Select(connection =>
            {
                if (connection.TargetNodeId != node.Id || connection.TargetPortId != (node.IsFftNode ? FftTSBlock.InputPortId : WaveletBlock.InputPortId))
                {
                    return connection;
                }

                var source = Nodes.FirstOrDefault(candidate => candidate.Id == connection.SourceNodeId);
                var output = source?.Outputs.FirstOrDefault(port => port.Id == connection.SourcePortId);
                return source is not null && !source.IsUnifiedTestSignal && !source.IsSerialInputNode
                    && output?.Definition.SupportedDataSchemas is { Count: > 0 }
                    ? connection with { DataSchema = node.SelectedFftInputSchema } : connection;
            }).ToArray();
            RebuildConnections(updated);
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedSerialOutSchema) && node.IsLineOutputNode)
        {
            var updated = Connections.Select(static item => item.Connection).Select(connection =>
            {
                if (connection.TargetNodeId != node.Id || connection.TargetPortId != SerialOutBlock.DataPortId)
                {
                    return connection;
                }

                var source = Nodes.FirstOrDefault(candidate => candidate.Id == connection.SourceNodeId);
                var output = source?.Outputs.FirstOrDefault(port => port.Id == connection.SourcePortId);
                return source is not null && !source.IsUnifiedTestSignal && !source.IsSerialInputNode
                    && output?.Definition.SupportedDataSchemas is { Count: > 0 }
                    ? connection with { DataSchema = node.SelectedSerialOutSchema } : connection;
            }).ToArray();
            RebuildConnections(updated);
            Validate();
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.TextOutputDebugMode) && node.IsTextOutputNode && node.ShowOnDashboard)
        {
            var kind = node.TextOutputDebugMode ? "text" : ValueContentKind;
            if (!string.Equals(GetDashboardWidgetContentKindForNode(node.Id), kind, StringComparison.Ordinal))
            {
                SynchronizeDashboardWidgetForNode(node, string.Empty, kind);
            }
        }
        else if (e.PropertyName == nameof(CanvasNodeViewModel.SelectedTextOutputSchema) && node.IsTextOutputSettingsNode)
        {
            var updatedConnections = Connections.Select(static item => item.Connection)
                .Select(connection =>
                {
                    if (!string.Equals(connection.TargetNodeId, node.Id, StringComparison.Ordinal)
                        || !string.Equals(connection.TargetPortId, TextOutputBlock.InputPortId, StringComparison.Ordinal))
                    {
                        return connection;
                    }

                    var source = Nodes.FirstOrDefault(candidate => candidate.Id == connection.SourceNodeId);
                    var output = source?.Outputs.FirstOrDefault(port => port.Id == connection.SourcePortId);
                    return output?.Definition.SupportedDataSchemas is { Count: > 0 }
                        ? connection with { DataSchema = node.SelectedTextOutputSchema }
                        : connection;
                }).ToArray();
            RebuildConnections(updatedConnections);
            Validate();
        }
        else if (e.PropertyName is nameof(CanvasNodeViewModel.SettingsJson)
            or nameof(CanvasNodeViewModel.CsvInputOutputCount))
        {
            if (node.IsCsvInputNode)
            {
                node.RefreshDynamicPortsFromSettings();
                var currentConnections = Connections.Select(static connection => connection.Connection).ToArray();
                RebuildConnections(currentConnections);
                Validate();
            }

            if (node.IsDashboardActionNode)
            {
                SynchronizeDashboardWidgetForNode(node);
            }

            if (node.IsChartOutputNode)
            {
                UpdateChartOutputWidget(node);
            }

            MarkCurrentFlowDirty();
        }
    }

    private void TriggerNode(CanvasNodeViewModel? node)
    {
        if (node is null)
        {
            return;
        }

        if (node.IsManualTriggerNode)
        {
            node.RequestTriggerNow();
            InteractionStatus = $"Capture requested for {node.DisplayName}.";
            return;
        }

        if (node.IsDashboardToggleNode)
        {
            node.ToggleStartStop();
            InteractionStatus = $"Toggled {node.DisplayName}.";
        }
    }

    private void SynchronizeDashboardWidgetForNode(
        CanvasNodeViewModel node,
        string? contentOverride = null,
        string? contentKindOverride = null,
        JsonElement? displayDataOverride = null)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node.IsAudioOutFSNode)
        {
            contentOverride ??= GetAudioOutputStatusText(node);
            contentKindOverride ??= AudioOutputContentKind;
            displayDataOverride ??= BuildAudioOutputDisplayData(node);
        }

        var dashboards = getDashboardDocuments().ToList();
        if (dashboards.Count == 0 && node.ShowOnDashboard)
        {
            dashboards.Add(new DashboardDocument(Guid.NewGuid(), "Default dashboard", []));
        }

        var updatedDashboards = new List<DashboardDocument>(dashboards.Count);

        for (var dashboardIndex = 0; dashboardIndex < dashboards.Count; dashboardIndex++)
        {
            var dashboard = dashboards[dashboardIndex];
            var widgets = dashboard.Widgets
                .Where(widget => !IsDashboardWidgetForNode(widget, node.Id))
                .ToList();

            if (node.ShowOnDashboard && dashboardIndex == 0)
            {
                var existing = dashboard.Widgets.FirstOrDefault(widget => IsDashboardWidgetForNode(widget, node.Id));
                var existingContent = ReadDashboardWidgetContent(existing?.SettingsJson);
                var existingContentKind = ReadDashboardWidgetContentKind(existing?.SettingsJson);
                var existingDisplayData = ReadDashboardWidgetDisplayData(existing?.SettingsJson);
                var isAutoScrollEnabled = ReadDashboardWidgetAutoScrollEnabled(existing?.SettingsJson);
                var shouldFreezeStreamContent = contentOverride is not null
                    && !isAutoScrollEnabled
                    && IsAutoScrollCapableOutputNode(node.TypeId);
                var content = shouldFreezeStreamContent
                    ? existingContent
                    : contentOverride ?? existingContent;
                var contentKind = shouldFreezeStreamContent
                    ? existingContentKind
                    : contentKindOverride ?? existingContentKind;
                var displayData = shouldFreezeStreamContent
                    ? existingDisplayData
                    : displayDataOverride ?? (contentOverride is null ? existingDisplayData : null);

                if (shouldFreezeStreamContent)
                {
                    Console.WriteLine($"[FlowEditor] Stream dashboard update skipped because Pause is ON: {node.DisplayName} ({node.Id})");
                }

                var widget = existing is null
                    ? CreateDashboardWidgetForNode(node, widgets, content, isAutoScrollEnabled, contentKind, displayData)
                    : existing with
                    {
                        SettingsJson = CreateDashboardWidgetSettingsJson(node, content, isAutoScrollEnabled, contentKind, displayData),
                    };

                widgets.Add(widget);
            }

            updatedDashboards.Add(dashboard with { Widgets = widgets });
        }

        loadDashboardDocuments(updatedDashboards);
    }

    private void RemoveDashboardWidgetForNode(CanvasNodeViewModel node)
    {
        var dashboards = getDashboardDocuments();
        if (dashboards.Count == 0)
        {
            return;
        }

        loadDashboardDocuments(dashboards
            .Select(dashboard => dashboard with
            {
                Widgets = dashboard.Widgets.Where(widget => !IsDashboardWidgetForNode(widget, node.Id)).ToArray(),
            })
            .ToArray());
    }

    private void UpdateDashboardWidgetsFromRunResult(FlowRunResult result, FlowExecutionSession session)
    {
        if (!ShouldUpdateDashboard())
        {
            return;
        }

        foreach (var chart in Nodes.Where(static node => node.IsChartOutputNode && node.ShowOnDashboard))
        {
            UpdateChartOutputWidget(chart);
        }

        foreach (var node in Nodes.Where(static node => node.IsTextOutputSettingsNode && !node.IsTextFileOutputNode && node.ShowOnDashboard))
        {
            if (!IsDashboardWidgetAutoScrollEnabled(node.Id)
                || !session.TryGetState<TextOutputSessionState>(node.Id, out var state)
                || state is null)
            {
                continue;
            }

            var previousRevision = textOutputDashboardRevisions.GetValueOrDefault(node.Id);
            var snapshots = state.GetSnapshotsAfter(previousRevision);
            if (snapshots.Count == 0)
            {
                continue;
            }

            if (!node.TextOutputDebugMode)
            {
                textOutputDashboardRevisions[node.Id] = snapshots[^1].Revision;
                if (FormatTextOutputCurrentValue(snapshots[^1]) is { } currentValue)
                {
                    SynchronizeDashboardWidgetForNode(node, currentValue, ValueContentKind);
                }

                continue;
            }

            var content = previousRevision == 0
                || !string.Equals(GetDashboardWidgetContentKindForNode(node.Id), "text", StringComparison.Ordinal)
                ? string.Empty
                : GetNodeDashboardWidgetContentByNodeId().GetValueOrDefault(node.Id, string.Empty);
            var missing = snapshots[0].Revision - previousRevision - 1;
            if (missing > 0)
            {
                content = AppendLogEntry(content, string.Format(CultureInfo.CurrentUICulture, TextOutputStrings.DroppedFrames, missing));
            }

            foreach (var snapshot in snapshots)
            {
                var connection = Connections.Select(static item => item.Connection).FirstOrDefault(candidate =>
                    candidate.SourceNodeId == snapshot.SourceNodeId
                    && candidate.SourcePortId == snapshot.SourcePortId
                    && candidate.TargetNodeId == node.Id
                    && candidate.TargetPortId == TextOutputBlock.InputPortId);
                var source = Nodes.FirstOrDefault(candidate => candidate.Id == snapshot.SourceNodeId);
                var sourcePort = source?.Outputs.FirstOrDefault(port => port.Id == snapshot.SourcePortId);
                var schema = connection?.DataSchema is { } recordedSchema && recordedSchema != PortDataSchema.Unspecified
                    ? recordedSchema
                    : sourcePort?.DataSchema ?? PortDataSchema.Unspecified;
                content = snapshot.Packet switch
                {
                    FastStreamFrame frame when schema == PortDataSchema.FixedRateTimeSeries1D =>
                        AppendLogEntry(content, FormatFastStreamFSFrame(frame, getDashboardFramesPerSecond())),
                    FastStreamFrame frame => AppendLogEntry(content, FormatTextOutputTSFrame(frame, GetRunStartedUnixNanoseconds(frame))),
                    NumericVectorFrame vector => AppendVectorLogEntry(
                        content, FormatNumericVectorFrameRow(vector, runtimeExecutionStep), vector.Length),
                    _ => throw new InvalidOperationException("TextOutput produced an unsupported dashboard snapshot."),
                };
                if (snapshot.IsTruncated)
                {
                    content = AppendLogEntry(content, TextOutputStrings.TruncatedFrame);
                }

                textOutputDashboardRevisions[node.Id] = snapshot.Revision;
            }

            SynchronizeDashboardWidgetForNode(node, content, "text");
        }

        var latestFastStreamByNode = result.OutputPackets
            .Where(static output => output.Packet is FastStreamFrame)
            .GroupBy(static output => output.NodeId, StringComparer.Ordinal)
            .Select(static group => group.Last())
            .ToArray();

        var nodesById = Nodes.ToDictionary(static node => node.Id, StringComparer.Ordinal);

        foreach (var output in latestFastStreamByNode)
        {
            if (!nodesById.TryGetValue(output.NodeId, out var sourceNode)
                || output.Packet is not FastStreamFrame frame)
            {
                continue;
            }

            var content = FormatFastStreamFrame(frame, GetRunStartedUnixNanoseconds(frame));

            if (sourceNode.ShowOnDashboard && !sourceNode.IsDashboardActionNode)
            {
                SynchronizeDashboardWidgetForNode(sourceNode, content);
            }

            var targetStreamOutputNodeIds = Connections
                .Select(static connection => connection.Connection)
                .Where(connection =>
                    string.Equals(connection.SourceNodeId, sourceNode.Id, StringComparison.Ordinal)
                    && string.Equals(connection.SourcePortId, output.OutputPortId, StringComparison.Ordinal)
                    && connection.DataKind == PortDataKind.FastStream)
                .Select(static connection => connection.TargetNodeId)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            foreach (var targetNodeId in targetStreamOutputNodeIds)
            {
                if (!nodesById.TryGetValue(targetNodeId, out var targetNode)
                    || !targetNode.ShowOnDashboard)
                {
                    continue;
                }

                if (!targetNode.IsChartOutputNode && string.Equals(targetNode.TypeId, StreamChartTSBlock.TypeId, StringComparison.Ordinal))
                {
                    UpdateStreamChartTSWidget(targetNode, output.OutputPortId, frame);
                    continue;
                }

                if (string.Equals(targetNode.TypeId, StreamChartFSBlock.TypeId, StringComparison.Ordinal))
                {
                    UpdateStreamChartFSWidget(targetNode, frame);
                    continue;
                }

                if (string.Equals(targetNode.TypeId, StreamOutputFSBlock.TypeId, StringComparison.Ordinal))
                {
                    SynchronizeDashboardWidgetForNode(
                        targetNode,
                        FormatFastStreamFSFrame(frame, getDashboardFramesPerSecond()));
                    continue;
                }

                if (targetNode.IsTextOutputSettingsNode
                    && targetNode.Definition.Ports.Any(static port => port.Id == TextOutputBlock.PayloadInputPortId))
                {
                    continue;
                }

                if (!string.Equals(targetNode.TypeId, StreamOutputTSBlock.TypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                SynchronizeDashboardWidgetForNode(targetNode, content);
            }
        }

        var dashboardContentByNodeId = new Lazy<Dictionary<string, string>>(GetNodeDashboardWidgetContentByNodeId);
        var vectorLogByNodeId = new Dictionary<string, string>(StringComparer.Ordinal);

        var latestNumericVectorByNode = result.OutputPackets
            .Where(static output => output.Packet is NumericVectorFrame)
            .GroupBy(static output => output.NodeId, StringComparer.Ordinal)
            .Select(static group => group.Last())
            .ToArray();

        foreach (var output in latestNumericVectorByNode)
        {
            if (!nodesById.TryGetValue(output.NodeId, out var sourceNode)
                || output.Packet is not NumericVectorFrame vector)
            {
                continue;
            }

            var contentLine = FormatNumericVectorFrameRow(
                vector,
                runtimeExecutionStep);

            if (sourceNode.ShowOnDashboard && !sourceNode.IsDashboardActionNode)
            {
                if (string.Equals(sourceNode.TypeId, FftTSBlock.TypeId, StringComparison.Ordinal))
                {
                    var summary = FormatFftEqualizerSummary(vector);
                    SynchronizeDashboardWidgetForNode(sourceNode, summary, ImageContentKind, BuildFftEqualizerDisplayData(vector, summary));
                }
                else
                {
                    var currentContent = vectorLogByNodeId.TryGetValue(sourceNode.Id, out var stagedSourceContent)
                        ? stagedSourceContent
                        : dashboardContentByNodeId.Value.GetValueOrDefault(sourceNode.Id, string.Empty);
                    vectorLogByNodeId[sourceNode.Id] = AppendVectorLogEntry(currentContent, contentLine, vector.Length);
                }
            }

            var targetVectorOutputNodeIds = Connections
                .Select(static connection => connection.Connection)
                .Where(connection =>
                    string.Equals(connection.SourceNodeId, sourceNode.Id, StringComparison.Ordinal)
                    && string.Equals(connection.SourcePortId, output.OutputPortId, StringComparison.Ordinal)
                    && connection.DataKind == PortDataKind.FastStream)
                .Select(static connection => connection.TargetNodeId)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            foreach (var targetNodeId in targetVectorOutputNodeIds)
            {
                if (!nodesById.TryGetValue(targetNodeId, out var targetNode)
                    || !targetNode.ShowOnDashboard)
                {
                    continue;
                }

                if (string.Equals(targetNode.TypeId, StreamChartVectorBlock.TypeId, StringComparison.Ordinal))
                {
                    UpdateStreamChartVectorWidget(targetNode, vector);
                    continue;
                }

                if (!string.Equals(targetNode.TypeId, StreamOutputVectorBlock.TypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                var currentContent = vectorLogByNodeId.TryGetValue(targetNode.Id, out var stagedTargetContent)
                    ? stagedTargetContent
                    : dashboardContentByNodeId.Value.GetValueOrDefault(targetNode.Id, string.Empty);
                vectorLogByNodeId[targetNode.Id] = AppendVectorLogEntry(currentContent, contentLine, vector.Length);
            }
        }

        foreach (var vectorLog in vectorLogByNodeId)
        {
            if (nodesById.TryGetValue(vectorLog.Key, out var node))
            {
                SynchronizeDashboardWidgetForNode(node, vectorLog.Value);
            }
        }

        var latestImageByNode = result.OutputPackets
            .Where(static output => output.Packet is ImageFrame)
            .GroupBy(static output => output.NodeId, StringComparer.Ordinal)
            .Select(static group => group.Last())
            .ToArray();

        foreach (var output in latestImageByNode)
        {
            if (!nodesById.TryGetValue(output.NodeId, out var sourceNode)
                || output.Packet is not ImageFrame image)
            {
                continue;
            }

            var content = FormatImageFrameSummary(image);
            JsonElement? imageDisplayData = null;

            if (sourceNode.ShowOnDashboard && !sourceNode.IsDashboardActionNode
                && !string.Equals(sourceNode.TypeId, HeatmapOutputBlock.TypeId, StringComparison.Ordinal))
            {
                ShowImageOnDashboard(sourceNode);
            }

            var targetImageOutputNodeIds = Connections
                .Select(static connection => connection.Connection)
                .Where(connection =>
                    string.Equals(connection.SourceNodeId, sourceNode.Id, StringComparison.Ordinal)
                    && string.Equals(connection.SourcePortId, output.OutputPortId, StringComparison.Ordinal)
                    && connection.DataKind == PortDataKind.FastStream)
                .Select(static connection => connection.TargetNodeId)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            foreach (var targetNodeId in targetImageOutputNodeIds)
            {
                if (!nodesById.TryGetValue(targetNodeId, out var targetNode)
                    || !targetNode.ShowOnDashboard
                    || !string.Equals(targetNode.TypeId, ImageOutputBlock.TypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                ShowImageOnDashboard(targetNode);
            }

            void ShowImageOnDashboard(CanvasNodeViewModel node)
            {
                if (publishDashboardImage is null)
                {
                    imageDisplayData ??= BuildImageDisplayData(image);
                    SynchronizeDashboardWidgetForNode(node, content, ImageContentKind, imageDisplayData);
                    return;
                }

                // Live frames bypass the Dashboard JSON: base64-encoding and re-parsing every frame
                // costs tens of milliseconds on the UI thread. Pixels are persisted when the run ends.
                var hasSameShape = liveDashboardImages.TryGetValue(node.Id, out var previous)
                    && previous.Frame.Width == image.Width
                    && previous.Frame.Height == image.Height
                    && previous.Frame.PixelFormat == image.PixelFormat;
                liveDashboardImages[node.Id] = (node, image);
                if (hasSameShape && publishDashboardImage(node.Id, image))
                {
                    return;
                }

                SynchronizeDashboardWidgetForNode(node, content, ImageContentKind, BuildLiveImageDisplayData(image));
                publishDashboardImage(node.Id, image);
            }
        }

        var payloadLogByNodeId = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var output in result.OutputPackets)
        {
            if (output.Packet is not JsonMessage message)
            {
                continue;
            }

            var targetNodeIds = Connections
                .Select(static connection => connection.Connection)
                .Where(connection =>
                    string.Equals(connection.SourceNodeId, output.NodeId, StringComparison.Ordinal)
                    && string.Equals(connection.SourcePortId, output.OutputPortId, StringComparison.Ordinal)
                    && connection.DataKind == PortDataKind.JsonMessage)
                .Select(static connection => connection.TargetNodeId)
                .ToArray();

            foreach (var targetNodeId in targetNodeIds)
            {
                if (!nodesById.TryGetValue(targetNodeId, out var node)
                    || !node.ShowOnDashboard
                    || !string.Equals(node.TypeId, PayloadOutputNodeTypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                var entry = FormatPayloadMessage(message);
                var currentContent = payloadLogByNodeId.TryGetValue(node.Id, out var stagedContent)
                    ? stagedContent
                    : dashboardContentByNodeId.Value.GetValueOrDefault(node.Id, string.Empty);
                payloadLogByNodeId[node.Id] = AppendLogEntry(currentContent, entry);
            }
        }

        foreach (var payloadLog in payloadLogByNodeId)
        {
            if (nodesById.TryGetValue(payloadLog.Key, out var node))
            {
                SynchronizeDashboardWidgetForNode(node, payloadLog.Value);
            }
        }
    }

    private Dictionary<string, string> GetNodeDashboardWidgetContentByNodeId()
    {
        return getDashboardDocuments()
            .SelectMany(static dashboard => dashboard.Widgets)
            .Where(widget =>
                string.Equals(widget.WidgetType, NodeDashboardWidgetType, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(widget.SourcePortId))
            .GroupBy(static widget => widget.SourcePortId!, StringComparer.Ordinal)
            .ToDictionary(
                static group => group.Key,
                static group => ReadDashboardWidgetContent(group.Last().SettingsJson),
                StringComparer.Ordinal);
    }

    private long GetRunStartedUnixNanoseconds(FastStreamFrame frame)
    {
        return GetRunStartedUnixNanoseconds(frame.StartTimeUnixNanoseconds);
    }

    private void UpdateStreamChartVectorWidget(CanvasNodeViewModel node, NumericVectorFrame vector)
    {
        var settings = ReadStreamChartVectorSettings(node.SettingsJson);

        if (!streamChartVectorHistoryByNodeId.TryGetValue(node.Id, out var history))
        {
            history = new StreamChartVectorHistory();
            streamChartVectorHistoryByNodeId[node.Id] = history;
        }

        history.Append(ResolveStreamChartVectorMilliseconds(vector), vector.Values.Span, settings.TimeSpanMilliseconds);

        if (!IsDashboardWidgetAutoScrollEnabled(node.Id))
        {
            return;
        }

        var image = history.Render(settings);
        var summary = FormattableString.Invariant(
            $"{vector.Name} rows={image.Height} span={settings.TimeSpanMilliseconds:0}ms range=[{image.MinimumValue:0.0###}, {image.MaximumValue:0.0###}]");

        SynchronizeDashboardWidgetForNode(node, summary, ImageContentKind, BuildStreamChartVectorDisplayData(image, summary));
    }

    public void SetChartSeriesFromDashboard(string nodeId, int index, bool selected)
    {
        var node = Nodes.FirstOrDefault(candidate => candidate.Id == nodeId && candidate.IsChartOutputNode);
        if (node is not null && node.ChartDashboardSelectionEnabled)
        {
            node.SetChartSeriesSelected(index, selected);
        }
    }

    private void UpdateChartOutputWidget(CanvasNodeViewModel node)
    {
        if (!node.ShowOnDashboard || !chartOutputStates.TryGetValue(node.Id, out var state))
        {
            return;
        }

        var settings = StreamChartTSSettings.FromJson(node.SettingsJson);
        var snapshot = state.Render(settings, node.GetChartSeriesVisibility());
        var image = snapshot.Image;
        var summary = "ChartOutput";
        var data = JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = image.Width,
                height = image.Height,
                pixelFormat = nameof(ImagePixelFormat.Rgb24),
                pixelsBase64 = Convert.ToBase64String(image.PixelsRgb24.Span),
            },
            summary,
            minimumValue = image.MinimumValue,
            maximumValue = image.MaximumValue,
            chartSelectionEnabled = node.ChartDashboardSelectionEnabled,
            chartSeries = node.ChartSeries.Where(static series => series.IsAvailable)
                .Select(static series => new { index = series.Index, name = series.Name, selected = series.IsSelected }),
        });
        SynchronizeDashboardWidgetForNode(node, summary, ImageContentKind, data);
    }

    private void UpdateStreamChartTSWidget(CanvasNodeViewModel node, string sourcePortId, FastStreamFrame frame)
    {
        var settings = ReadStreamChartTSSettings(node.SettingsJson);
        if (!StreamChartTSBlock.TryGetChannelIndex(sourcePortId, out var channelIndex))
        {
            channelIndex = 1;
        }

        if (!streamChartStHistoryByNodeId.TryGetValue(node.Id, out var history))
        {
            history = new StreamChartTSHistory();
            streamChartStHistoryByNodeId[node.Id] = history;
        }

        history.Append(
            channelIndex,
            frame.StartTimeUnixNanoseconds,
            frame.SamplePeriodNanoseconds,
            frame.Samples[0].Span,
            settings,
            frame.SampleRateHertz);
        var image = history.Render(settings);
        var summary = FormattableString.Invariant($"StreamChartTS channels={StreamChartTSBlock.MaxStreamInputs} span={settings.TimeSpanMilliseconds:0}ms");
        SynchronizeDashboardWidgetForNode(node, summary, ImageContentKind, BuildStreamChartTSDisplayData(image, summary));
    }

    private void UpdateStreamChartFSWidget(CanvasNodeViewModel node, FastStreamFrame frame)
    {
        if (!streamChartFSHistoryByNodeId.TryGetValue(node.Id, out var history))
        {
            history = new StreamChartTSHistory();
            streamChartFSHistoryByNodeId[node.Id] = history;
        }

        var settings = StreamChartTSSettings.Default;
        for (var channelIndex = 0; channelIndex < frame.ChannelCount; channelIndex++)
        {
            history.Append(
                channelIndex + 1,
                frame.StartTimeUnixNanoseconds,
                frame.SamplePeriodNanoseconds,
                frame.Samples[channelIndex].Span,
                settings,
                frame.SampleRateHertz);
        }

        if (!IsDashboardWidgetAutoScrollEnabled(node.Id))
        {
            return;
        }

        var image = history.Render(settings);
        var summary = FormattableString.Invariant(
            $"StreamChartFS channels={frame.ChannelCount} rate={frame.GetSampleRateHertz():0.###}Hz span={settings.TimeSpanMilliseconds:0}ms");
        SynchronizeDashboardWidgetForNode(node, summary, ImageContentKind, BuildStreamChartTSDisplayData(image, summary));
    }

    private static StreamChartTSSettings ReadStreamChartTSSettings(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return StreamChartTSSettings.Default;
        }

        try
        {
            return StreamChartTSSettings.FromJson(settingsJson);
        }
        catch (ArgumentException)
        {
            return StreamChartTSSettings.Default;
        }
    }

    private static JsonElement BuildStreamChartTSDisplayData(StreamChartTSImage image, string summary)
    {
        return JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = image.Width,
                height = image.Height,
                pixelFormat = nameof(ImagePixelFormat.Rgb24),
                pixelsBase64 = Convert.ToBase64String(image.PixelsRgb24.Span),
            },
            summary,
        });
    }

    private static string GetAudioOutputStatusText(CanvasNodeViewModel node)
    {
        var outputState = node.AudioOutFSIsMuted ? "Muted" : "Output active";
        var recordingState = node.AudioOutFSIsRecording ? "Recording" : "Not recording";
        return $"{outputState} · {recordingState}";
    }

    private static JsonElement BuildAudioOutputDisplayData(CanvasNodeViewModel node)
    {
        return JsonSerializer.SerializeToElement(new
        {
            text = GetAudioOutputStatusText(node),
            isMuted = node.AudioOutFSIsMuted,
            isRecording = node.AudioOutFSIsRecording,
        });
    }

    private static StreamChartVectorSettings ReadStreamChartVectorSettings(string? settingsJson)
    {
        try
        {
            return StreamChartVectorSettings.FromJson(settingsJson);
        }
        catch (ArgumentException)
        {
            return StreamChartVectorSettings.Default;
        }
    }

    private double ResolveStreamChartVectorMilliseconds(NumericVectorFrame vector)
    {
        if (vector.Timestamp is not { } timestamp)
        {
            return Math.Max(0, runtimeExecutionStep) * (double)RunLoopDelayMilliseconds;
        }

        runStartedVectorTimestamp ??= timestamp;
        return Math.Max(0, (timestamp - runStartedVectorTimestamp.Value).TotalMilliseconds);
    }

    private bool IsDashboardWidgetAutoScrollEnabled(string nodeId)
    {
        var widget = getDashboardDocuments()
            .SelectMany(static dashboard => dashboard.Widgets)
            .FirstOrDefault(candidate => IsDashboardWidgetForNode(candidate, nodeId));

        return widget is null || ReadDashboardWidgetAutoScrollEnabled(widget.SettingsJson);
    }

    private static JsonElement BuildStreamChartVectorDisplayData(StreamChartVectorImage image, string summary)
    {
        return JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = image.Width,
                height = image.Height,
                pixelFormat = nameof(ImagePixelFormat.Rgb24),
                pixelsBase64 = Convert.ToBase64String(image.PixelsRgb24.Span),
            },
            summary,
        });
    }

    private long GetRunStartedUnixNanoseconds(long frameStartUnixNanoseconds)
    {
        runStartedUnixNanoseconds ??= frameStartUnixNanoseconds;
        return runStartedUnixNanoseconds.Value;
    }

    private DashboardWidget CreateDashboardWidgetForNode(
        CanvasNodeViewModel node,
        IReadOnlyList<DashboardWidget> existingWidgets,
        string content,
        bool isAutoScrollEnabled,
        string? contentKindOverride,
        JsonElement? displayDataOverride)
    {
        var (gridX, gridY) = FindDashboardPlacement(existingWidgets, node.DashboardGridWidth, node.DashboardGridHeight);
        return new DashboardWidget(
            Guid.NewGuid(),
            NodeDashboardWidgetType,
            gridX,
            gridY,
            node.DashboardGridWidth,
            node.DashboardGridHeight,
            flowId.ToString("D", CultureInfo.InvariantCulture),
            node.Id,
            CreateDashboardWidgetSettingsJson(node, content, isAutoScrollEnabled, contentKindOverride, displayDataOverride));
    }

    private static (int GridX, int GridY) FindDashboardPlacement(
        IReadOnlyList<DashboardWidget> existingWidgets,
        int gridWidth,
        int gridHeight)
    {
        var maxColumns = DashboardViewModel.CanvasWidthPixels / DashboardViewModel.GridSizePixels;
        var maxRows = DashboardViewModel.CanvasHeightPixels / DashboardViewModel.GridSizePixels;

        for (var y = 0; y <= maxRows - gridHeight; y++)
        {
            for (var x = 0; x <= maxColumns - gridWidth; x++)
            {
                if (!existingWidgets.Any(widget => Overlaps(x, y, gridWidth, gridHeight, widget)))
                {
                    return (x, y);
                }
            }
        }

        return (0, Math.Max(0, maxRows - gridHeight));
    }

    private static bool Overlaps(int x, int y, int width, int height, DashboardWidget widget)
    {
        return x < widget.GridX + widget.GridWidth
            && x + width > widget.GridX
            && y < widget.GridY + widget.GridHeight
            && y + height > widget.GridY;
    }

    private static bool IsDashboardWidgetForNode(DashboardWidget widget, string nodeId)
    {
        return string.Equals(widget.WidgetType, NodeDashboardWidgetType, StringComparison.Ordinal)
            && string.Equals(widget.SourcePortId, nodeId, StringComparison.Ordinal);
    }

    private static string CreateDashboardWidgetSettingsJson(
        CanvasNodeViewModel node,
        string content,
        bool isAutoScrollEnabled,
        string? contentKindOverride,
        JsonElement? displayDataOverride)
    {
        var isTriggerNode = string.Equals(node.TypeId, TriggerNodeTypeId, StringComparison.Ordinal);
        var isCameraInputImageNode = string.Equals(node.TypeId, CameraInputImageNodeTypeId, StringComparison.Ordinal);
        var isAudioOutputNode = node.IsAudioOutFSNode;
        var isToggleNode = node.IsDashboardToggleNode;
        var supportsAutoScroll = IsAutoScrollCapableOutputNode(node.TypeId);
        var contentKind = isAudioOutputNode
            ? AudioOutputContentKind
            : isTriggerNode || isCameraInputImageNode || isToggleNode
            ? TriggerButtonContentKind
            : string.Equals(node.TypeId, ImageOutputBlock.TypeId, StringComparison.Ordinal)
                ? ImageContentKind
                : node.IsTextOutputNode && !node.TextOutputDebugMode
                ? ValueContentKind
                : "text";
        var textContent = content;

        if (isTriggerNode)
        {
            textContent = "Trigger";
        }
        else if (isCameraInputImageNode)
        {
            textContent = "Capture";
        }
        else if (isToggleNode)
        {
            var isEnabled = node.TestSignalIsEnabled;
            textContent = isEnabled ? "ON" : "OFF";
        }
        else if (isAudioOutputNode)
        {
            textContent = GetAudioOutputStatusText(node);
        }

        contentKind = string.IsNullOrWhiteSpace(contentKindOverride)
            ? contentKind
            : contentKindOverride;

        var displayData = displayDataOverride
            ?? (isAudioOutputNode
                ? BuildAudioOutputDisplayData(node)
                : JsonSerializer.SerializeToElement(new { text = textContent }));

        return JsonSerializer.Serialize(new
        {
            title = node.DisplayName,
            contentKind,
            content = textContent,
            displayData,
            isTextWrapEnabled = node.DashboardTextWrapEnabled,
            isSourceNodeEnabled = node.IsEnabled,
            supportsAutoScroll,
            isAutoScrollEnabled = supportsAutoScroll && isAutoScrollEnabled,
        });
    }

    private static string? ReadDashboardWidgetContentKind(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(settingsJson);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("contentKind", out var contentKind)
            && contentKind.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(contentKind.GetString())
            ? contentKind.GetString()!
            : null;
    }

    private static JsonElement? ReadDashboardWidgetDisplayData(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(settingsJson);
        if (document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("displayData", out var displayData)
            && displayData.ValueKind != JsonValueKind.Undefined)
        {
            return displayData.Clone();
        }

        return null;
    }

    private static string ReadDashboardWidgetContent(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return string.Empty;
        }

        using var document = JsonDocument.Parse(settingsJson);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("content", out var content)
            && content.ValueKind == JsonValueKind.String
            ? content.GetString() ?? string.Empty
            : string.Empty;
    }

    private static bool ReadDashboardWidgetAutoScrollEnabled(string? settingsJson)
    {
        if (string.IsNullOrWhiteSpace(settingsJson))
        {
            return true;
        }

        using var document = JsonDocument.Parse(settingsJson);
        if (document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("isAutoScrollEnabled", out var autoScrollEnabled)
            && autoScrollEnabled.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            return autoScrollEnabled.GetBoolean();
        }

        return true;
    }

    private static string FormatFastStreamFrame(FastStreamFrame frame, long runStartedUnixNanoseconds)
    {
        if (frame.ChannelCount == 0 || frame.SampleCount == 0)
        {
            return "millis,value";
        }

        var samples = frame.Samples[0].Span;
        var sampleCount = Math.Min(samples.Length, MaximumStreamDashboardSamples);
        var firstSourceIndex = samples.Length - sampleCount;
        var lines = new List<string>(sampleCount + 1)
        {
            "millis,value",
        };

        for (var index = 0; index < sampleCount; index++)
        {
            var sourceIndex = firstSourceIndex + index;
            var millis = Math.Max(0L, frame.GetSampleTimestampUnixNanoseconds(sourceIndex) - runStartedUnixNanoseconds) / 1_000_000.0;
            lines.Add(FormattableString.Invariant($"{millis:0.###},{samples[sourceIndex]:0.####}"));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string? FormatTextOutputCurrentValue(TextOutputDashboardSnapshot snapshot)
    {
        if (snapshot.Packet is NumericVectorFrame vector)
        {
            if (vector.Length == 0)
            {
                return null;
            }

            var values = vector.Values.Span;
            var count = Math.Min(values.Length, MaximumStreamDashboardSamples);
            var builder = new StringBuilder();
            if (count < values.Length || snapshot.IsTruncated)
            {
                builder.Append("…, ");
            }

            for (var index = values.Length - count; index < values.Length; index++)
            {
                builder.Append(values[index].ToString("0.####", CultureInfo.InvariantCulture));
                if (index < values.Length - 1)
                {
                    builder.Append(", ");
                }
            }

            return builder.ToString();
        }

        if (snapshot.Packet is not FastStreamFrame frame)
        {
            throw new InvalidOperationException("TextOutput produced an unsupported dashboard snapshot.");
        }

        var lines = new List<(string Name, string Value)>(frame.ChannelCount);
        for (var channel = 0; channel < frame.ChannelCount; channel++)
        {
            var name = channel < frame.ChannelNames.Count && !string.IsNullOrWhiteSpace(frame.ChannelNames[channel])
                ? frame.ChannelNames[channel]
                : $"Channel {channel + 1}";
            if (string.Equals(name, "millis", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var samples = frame.Samples[channel].Span;
            var latest = channel < snapshot.LatestSamples.Count
                ? snapshot.LatestSamples[channel]
                : samples.Length > 0 ? samples[^1] : double.NaN;
            if (!double.IsNaN(latest))
            {
                lines.Add((name, latest.ToString("0.####", CultureInfo.InvariantCulture)));
            }
        }

        // Channel names only disambiguate multiple values; a single value is shown bare.
        return lines.Count switch
        {
            0 => null,
            1 => lines[0].Value,
            _ => string.Join(Environment.NewLine, lines.Select(static line => $"{line.Name}: {line.Value}")),
        };
    }

    private string? GetDashboardWidgetContentKindForNode(string nodeId)
    {
        var widget = getDashboardDocuments()
            .SelectMany(static dashboard => dashboard.Widgets)
            .FirstOrDefault(candidate => IsDashboardWidgetForNode(candidate, nodeId));
        return ReadDashboardWidgetContentKind(widget?.SettingsJson);
    }

    private static string FormatTextOutputTSFrame(FastStreamFrame frame, long runStartedUnixNanoseconds)
    {
        if (frame.ChannelCount <= 1)
        {
            return FormatFastStreamFrame(frame, runStartedUnixNanoseconds);
        }

        var hasMillis = frame.ChannelNames.Count > 0
            && string.Equals(frame.ChannelNames[0], "millis", StringComparison.OrdinalIgnoreCase);
        var names = new List<string>(frame.ChannelCount + 1);
        if (!hasMillis)
        {
            names.Add("millis");
        }

        var sampleCount = MaximumStreamDashboardSamples;
        for (var channel = 0; channel < frame.ChannelCount; channel++)
        {
            names.Add(channel < frame.ChannelNames.Count && !string.IsNullOrWhiteSpace(frame.ChannelNames[channel])
                ? frame.ChannelNames[channel] : $"Channel {channel + 1}");
            sampleCount = Math.Min(sampleCount, frame.Samples[channel].Length);
        }

        var lines = new List<string>(sampleCount + 1) { string.Join(",", names) };
        for (var index = 0; index < sampleCount; index++)
        {
            var values = new List<string>(frame.ChannelCount + 1);
            if (!hasMillis)
            {
                var elapsed = Math.Max(0L, frame.GetSampleTimestampUnixNanoseconds(index) - runStartedUnixNanoseconds) / 1_000_000.0;
                values.Add(elapsed.ToString("0.###", CultureInfo.InvariantCulture));
            }

            for (var channel = 0; channel < frame.ChannelCount; channel++)
            {
                values.Add(frame.Samples[channel].Span[index].ToString("0.####", CultureInfo.InvariantCulture));
            }

            lines.Add(string.Join(",", values));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string FormatFastStreamFSFrame(FastStreamFrame frame, double dashboardFramesPerSecond)
    {
        var content = new StringBuilder();
        if (!frame.HasValidTiming)
        {
            return "Frequency: unavailable";
        }

        var sampleRateHertz = frame.GetSampleRateHertz();
        content.Append("Frequency: ")
            .Append(sampleRateHertz.ToString("0.###", CultureInfo.InvariantCulture))
            .AppendLine(" Hz");

        for (var channelIndex = 0; channelIndex < frame.ChannelCount; channelIndex++)
        {
            var samples = frame.Samples[channelIndex].Span;
            var pointCount = samples.Length == 0
                ? 0
                : (int)Math.Clamp(
                    Math.Ceiling(samples.Length * dashboardFramesPerSecond / sampleRateHertz),
                    1.0,
                    Math.Min(samples.Length, MaximumStreamDashboardSamples));
            var channelName = channelIndex < frame.ChannelNames.Count
                && !string.IsNullOrWhiteSpace(frame.ChannelNames[channelIndex])
                    ? frame.ChannelNames[channelIndex]
                    : $"Channel {channelIndex + 1}";
            content.Append(channelName).Append(": ");

            for (var pointIndex = 0; pointIndex < pointCount; pointIndex++)
            {
                if (pointIndex > 0)
                {
                    content.Append(", ");
                }

                var sampleIndex = pointCount == 1
                    ? samples.Length - 1
                    : pointIndex * (samples.Length - 1) / (pointCount - 1);
                content.Append(samples[sampleIndex].ToString("0.####", CultureInfo.InvariantCulture));
            }

            content.AppendLine();
        }

        return content.ToString().TrimEnd();
    }

    private static string FormatNumericVectorFrameRow(NumericVectorFrame frame, long executionStep)
    {
        var elapsedMillis = Math.Max(0, executionStep) * RunLoopDelayMilliseconds;

        if (frame.Length == 0)
        {
            return FormattableString.Invariant($"{elapsedMillis}");
        }

        var samples = frame.Values.Span;
        var sampleCount = Math.Min(samples.Length, MaximumStreamDashboardSamples);
        var firstSourceIndex = samples.Length - sampleCount;
        var values = new List<string>(sampleCount + 1)
        {
            FormattableString.Invariant($"{elapsedMillis}"),
        };

        for (var index = 0; index < sampleCount; index++)
        {
            var sourceIndex = firstSourceIndex + index;
            values.Add(FormattableString.Invariant($"{samples[sourceIndex]:0.0###}"));
        }

        return string.Join(",", values);
    }

    private static string AppendVectorLogEntry(string currentContent, string entry, int vectorLength)
    {
        var header = CreateVectorHeader(vectorLength);

        if (string.IsNullOrWhiteSpace(currentContent))
        {
            return string.Join(Environment.NewLine, header, entry);
        }

        var body = currentContent;
        if (currentContent.StartsWith("index,value", StringComparison.Ordinal)
            || currentContent.StartsWith("millis", StringComparison.Ordinal))
        {
            var lineBreakIndex = currentContent.IndexOf(Environment.NewLine, StringComparison.Ordinal);
            body = lineBreakIndex >= 0
                ? currentContent[(lineBreakIndex + Environment.NewLine.Length)..]
                : string.Empty;
        }

        var updatedBody = AppendLogEntry(body, entry);
        return string.IsNullOrWhiteSpace(updatedBody)
            ? header
            : string.Join(Environment.NewLine, header, updatedBody);
    }

    private static string CreateVectorHeader(int vectorLength)
    {
        if (vectorLength <= 0)
        {
            return "millis";
        }

        var columns = new List<string>(vectorLength + 1)
        {
            "millis",
        };

        for (var index = 0; index < vectorLength; index++)
        {
            columns.Add(FormattableString.Invariant($"v{index}"));
        }

        return string.Join(",", columns);
    }

    private static string FormatFftEqualizerSummary(NumericVectorFrame frame)
    {
        return FormattableString.Invariant($"{frame.Name} bins={frame.Length} seq={frame.SequenceNumber}");
    }

    private static JsonElement BuildFftEqualizerDisplayData(NumericVectorFrame frame, string summary)
    {
        var pixels = RenderFftEqualizer(frame.Values.Span, FftEqualizerWidth, FftEqualizerHeight);

        return JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = FftEqualizerWidth,
                height = FftEqualizerHeight,
                pixelFormat = nameof(ImagePixelFormat.Rgb24),
                pixelsBase64 = Convert.ToBase64String(pixels),
            },
            summary,
        });
    }

    private static byte[] RenderFftEqualizer(ReadOnlySpan<double> values, int width, int height)
    {
        var pixels = new byte[width * height * 3];
        Fill(pixels, 15, 23, 42);

        if (values.IsEmpty)
        {
            return pixels;
        }

        var maximum = 0.0;
        for (var index = 0; index < values.Length; index++)
        {
            var value = values[index];
            if (double.IsFinite(value) && value > maximum)
            {
                maximum = value;
            }
        }

        if (maximum <= 0)
        {
            return pixels;
        }

        for (var x = 0; x < width; x++)
        {
            var sourceStart = x * values.Length / width;
            var sourceEnd = Math.Max(sourceStart + 1, (x + 1) * values.Length / width);
            var value = 0.0;
            for (var sourceIndex = sourceStart; sourceIndex < sourceEnd; sourceIndex++)
            {
                var sample = values[sourceIndex];
                if (double.IsFinite(sample))
                {
                    value = Math.Max(value, sample);
                }
            }

            var barHeight = (int)Math.Round(Math.Clamp(value / maximum, 0.0, 1.0) * (height - 1));
            for (var y = height - 1; y >= height - barHeight; y--)
            {
                var intensity = 1.0 - (double)y / Math.Max(1, height - 1);
                var offset = ((y * width) + x) * 3;
                pixels[offset] = (byte)Math.Round(56 + (199 * intensity));
                pixels[offset + 1] = (byte)Math.Round(189 + (36 * intensity));
                pixels[offset + 2] = (byte)Math.Round(248 - (136 * intensity));
            }
        }

        return pixels;
    }

    private static void Fill(byte[] pixels, byte red, byte green, byte blue)
    {
        for (var offset = 0; offset < pixels.Length; offset += 3)
        {
            pixels[offset] = red;
            pixels[offset + 1] = green;
            pixels[offset + 2] = blue;
        }
    }

    private static bool IsAutoScrollCapableOutputNode(string nodeTypeId)
    {
        return string.Equals(nodeTypeId, StreamChartFSBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, StreamOutputFSBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, StreamOutputTSBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, FftTSBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, StreamOutputVectorBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, StreamChartVectorBlock.TypeId, StringComparison.Ordinal)
            || string.Equals(nodeTypeId, ImageOutputBlock.TypeId, StringComparison.Ordinal);
    }

    private static string FormatImageFrameSummary(ImageFrame frame)
    {
        return FormattableString.Invariant(
            $"{frame.Width}x{frame.Height} {frame.PixelFormat} seq={frame.SequenceNumber}");
    }

    private static JsonElement BuildLiveImageDisplayData(ImageFrame frame)
    {
        return JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = frame.Width,
                height = frame.Height,
                pixelFormat = frame.PixelFormat.ToString(),
            },
            summary = FormatImageFrameSummary(frame),
        });
    }

    private void PersistLiveDashboardImages()
    {
        var liveImages = liveDashboardImages.Values.ToArray();
        liveDashboardImages.Clear();
        foreach (var (node, frame) in liveImages)
        {
            if (node.ShowOnDashboard && Nodes.Contains(node))
            {
                SynchronizeDashboardWidgetForNode(node, FormatImageFrameSummary(frame), ImageContentKind, BuildImageDisplayData(frame));
            }
        }
    }

    private static JsonElement BuildImageDisplayData(ImageFrame frame)
    {
        return JsonSerializer.SerializeToElement(new
        {
            image = new
            {
                width = frame.Width,
                height = frame.Height,
                pixelFormat = frame.PixelFormat.ToString(),
                pixelsBase64 = Convert.ToBase64String(frame.PixelsInterleaved.Span),
            },
            summary = FormatImageFrameSummary(frame),
        });
    }

    private static string FormatPayloadMessage(JsonMessage message)
    {
        var payload = JsonSerializer.Serialize(message.Payload);
        var correlationId = string.IsNullOrWhiteSpace(message.CorrelationId)
            ? "-"
            : message.CorrelationId;

        return FormattableString.Invariant(
            $"[{DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm:ss.fff zzz}] topic={message.Topic} correlationId={correlationId} payload={payload}");
    }

    private static string AppendLogEntry(string currentContent, string entry)
    {
        if (string.IsNullOrEmpty(currentContent))
        {
            return entry;
        }

        var merged = string.Join(Environment.NewLine, currentContent, entry);
        var lines = merged.Split(Environment.NewLine, StringSplitOptions.None);
        if (lines.Length <= MaximumPayloadDashboardLogLines)
        {
            return merged;
        }

        var keepFrom = lines.Length - MaximumPayloadDashboardLogLines;
        return string.Join(Environment.NewLine, lines[keepFrom..]);
    }

    private string GetNextNodeId()
    {
        var index = Nodes.Count + 1;

        while (Nodes.Any(node => string.Equals(node.Id, $"node-{index}", StringComparison.Ordinal)))
        {
            index++;
        }

        return $"node-{index}";
    }
}
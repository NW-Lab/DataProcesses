using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.Input;

using DataProcesses.Desktop.Resources;
using DataProcesses.Nodes.BuiltIn.Blocks.BleInput;
using DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;
using DataProcesses.Nodes.BuiltIn.Blocks.BleOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttIn;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;
using DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;
using DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;
using DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvInput;
using DataProcesses.Nodes.BuiltIn.Blocks.CsvOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.AudioOutFS;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;
using DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;
using DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;
using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.PythonOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;
using DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;
using DataProcesses.Nodes.BuiltIn.Blocks.Trigger;
using DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

public sealed class NodePaletteViewModel : ViewModelBase
{
    private const string BleOutPlaceholder = "palette.unimplemented.ble-out";
    private static readonly IReadOnlyList<NodeType> NodeTypeOrder =
    [
        NodeType.Debug,
        NodeType.Input,
        NodeType.Output,
        NodeType.BasicProcess,
    ];

    private readonly IReadOnlyList<PaletteNodeViewModel> allNodes;
    private readonly Dictionary<PaletteGroupKey, bool> expandedStates = [];
    private string searchText = string.Empty;
    private bool isCompact = true;

    public NodePaletteViewModel(IEnumerable<INodeFactory> factories)
    {
        ArgumentNullException.ThrowIfNull(factories);

        var nodes = factories.Select(static factory => new PaletteNodeViewModel(factory)).ToList();
        AddPlaceholderIfNeeded(nodes, BleInputBlock.TypeId, BleOutPlaceholder, "BleOut", "BLE");
        allNodes = nodes
            .OrderBy(static node => GetNodeTypeSortIndex(node.NodeType))
            .ThenBy(static node => node.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        ExpandAllCommand = new RelayCommand(() => SetAllExpanded(true));
        CollapseAllCommand = new RelayCommand(() => SetAllExpanded(false));

        RefreshFilteredNodes();
    }

    public ObservableCollection<PaletteNodeViewModel> FilteredNodes { get; } = [];

    public ObservableCollection<PaletteNodeGroupViewModel> Groups { get; } = [];

    public IRelayCommand ExpandAllCommand { get; }

    public IRelayCommand CollapseAllCommand { get; }

    /// <summary>
    /// Gets or sets whether Blocks are shown as compact entries instead of detailed cards.
    /// </summary>
    public bool IsCompact
    {
        get => isCompact;
        set => SetProperty(ref isCompact, value);
    }

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value))
            {
                RefreshFilteredNodes();
            }
        }
    }

    private void RefreshFilteredNodes()
    {
        FilteredNodes.Clear();
        Groups.Clear();

        foreach (var node in allNodes)
        {
            if (MatchesSearch(node))
            {
                FilteredNodes.Add(node);
            }
        }

        var isSearchActive = !string.IsNullOrWhiteSpace(SearchText);
        foreach (var group in FilteredNodes
            .GroupBy(GetGroupKey)
            .OrderBy(static group => GetGroupSortIndex(group.Key)))
        {
            // Filtering always reveals matches; user expansion choices apply only to the unfiltered library.
            var isExpanded = isSearchActive || expandedStates.GetValueOrDefault(group.Key, true);
            Groups.Add(new PaletteNodeGroupViewModel(
                group.Key.NodeType,
                GetGroupDisplayName(group.Key),
                group.OrderBy(node => GetSpecialNodeOrder(group.Key.SpecialGroup, node))
                    .ThenBy(static node => node.DisplayName, StringComparer.OrdinalIgnoreCase),
                isExpanded,
                isSearchActive ? null : expanded => expandedStates[group.Key] = expanded,
                isFlat: group.Key.SpecialGroup != SpecialGroup.None));
        }
    }

    private void SetAllExpanded(bool isExpanded)
    {
        foreach (var group in Groups)
        {
            group.IsExpanded = isExpanded;
        }
    }

    private bool MatchesSearch(PaletteNodeViewModel node)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return true;
        }

        return node.DisplayName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || node.Subtitle.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || (GetSpecialGroup(node) == SpecialGroup.None && node.NodeTypeDisplayName.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            || (GetSpecialGroup(node) != SpecialGroup.Biological && node.Category.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            || (GetCommunicationCategory(node)?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (GetInputCategory(node)?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || (GetOutputCategory(node)?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || GetGroupDisplayName(GetGroupKey(node)).Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || node.TypeId.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
    }

    private static PaletteGroupKey GetGroupKey(PaletteNodeViewModel node) =>
        GetSpecialGroup(node) is var specialGroup and not SpecialGroup.None
            ? new PaletteGroupKey(null, specialGroup)
            : GetCommunicationCategory(node) is not null
            ? new PaletteGroupKey(null)
            : new PaletteGroupKey(node.NodeType);

    private static SpecialGroup GetSpecialGroup(PaletteNodeViewModel node) => node.TypeId switch
    {
        HumansImageBlock.TypeId or FpsMeasurementBlock.TypeId => SpecialGroup.ImageAnalysis,
        Image2BreathBlock.TypeId or Wave2BreathBlock.TypeId or HeartRateImageBlock.TypeId or HeartRateTSBlock.TypeId
            => SpecialGroup.Biological,
        _ => SpecialGroup.None,
    };

    private static int GetSpecialNodeOrder(SpecialGroup group, PaletteNodeViewModel node) => group switch
    {
        SpecialGroup.None => 0,
        SpecialGroup.ImageAnalysis => node.TypeId switch
        {
            HumansImageBlock.TypeId => 0,
            FpsMeasurementBlock.TypeId => 1,
            _ => throw new InvalidOperationException($"Unknown image analysis node type '{node.TypeId}'."),
        },
        _ => node.TypeId switch
        {
            Image2BreathBlock.TypeId => 0,
            Wave2BreathBlock.TypeId => 1,
            HeartRateImageBlock.TypeId => 2,
            HeartRateTSBlock.TypeId => 3,
            _ => throw new InvalidOperationException($"Unknown biological node type '{node.TypeId}'."),
        },
    };

    internal static string? GetCommunicationCategory(PaletteNodeViewModel node) => node.TypeId switch
    {
        SerialInputBlock.TypeId or SerialOutBlock.TypeId => "Serial",
        BleInputBlock.TypeId or BleNotifyBlock.TypeId or BleOutBlock.TypeId or BleOutPlaceholder => "BLE",
        MqttInBlock.TypeId or MqttOutBlock.TypeId or MqttBrokerBlock.TypeId => "MQTT",
        _ when node.NodeType == NodeType.Output && node.DisplayName == "BleOut" => "BLE",
        _ => null,
    };

    internal static string? GetInputCategory(PaletteNodeViewModel node) => node.TypeId switch
    {
        TriggerBlock.TypeId or TestSignalOutputBlock.TypeId => NodeLibraryStrings.BasicInput,
        MicInputFSBlock.TypeId => NodeLibraryStrings.AudioInput,
        CameraInputImageBlock.TypeId or UVCameraInputImageBlock.TypeId => NodeLibraryStrings.VisualInput,
        CsvInputBlock.TypeId or MovieInputImageBlock.TypeId => NodeLibraryStrings.FileInput,
        _ => null,
    };

    internal static int GetInputCategoryOrder(string category) =>
        category == NodeLibraryStrings.BasicInput ? 0
        : category == NodeLibraryStrings.AudioInput ? 1
        : category == NodeLibraryStrings.VisualInput ? 2
        : category == NodeLibraryStrings.FileInput ? 3 : 4;

    internal static int GetInputNodeOrder(PaletteNodeViewModel node) => node.TypeId switch
    {
        TriggerBlock.TypeId => 0,
        TestSignalOutputBlock.TypeId => 1,
        _ => 0,
    };

    internal static string? GetOutputCategory(PaletteNodeViewModel node) => node.TypeId switch
    {
        TextOutputBlock.TypeId or ChartOutputBlock.TypeId or ImageOutputBlock.TypeId => NodeLibraryStrings.DashboardOutput,
        AudioOutFSBlock.TypeId => NodeLibraryStrings.AudioOutput,
        TextFileOutputBlock.TypeId or ImageFileOutputBlock.TypeId or MovieFileOutputBlock.TypeId or CsvOutputBlock.TypeId => NodeLibraryStrings.FileOutput,
        PythonOutputBlock.TypeId => NodeLibraryStrings.OtherOutput,
        _ => null,
    };

    internal static int GetOutputCategoryOrder(string category) =>
        category == NodeLibraryStrings.DashboardOutput ? 0
        : category == NodeLibraryStrings.AudioOutput ? 1
        : category == NodeLibraryStrings.FileOutput ? 2
        : category == NodeLibraryStrings.OtherOutput ? 3 : 4;

    internal static int GetOutputNodeOrder(PaletteNodeViewModel node) => node.TypeId switch
    {
        TextOutputBlock.TypeId or TextFileOutputBlock.TypeId => 0,
        ChartOutputBlock.TypeId or CsvOutputBlock.TypeId => 1,
        ImageOutputBlock.TypeId or ImageFileOutputBlock.TypeId => 2,
        MovieFileOutputBlock.TypeId => 3,
        _ => 0,
    };

    private static void AddPlaceholderIfNeeded(
        List<PaletteNodeViewModel> nodes, string inputTypeId, string placeholderTypeId, string title, string category)
    {
        if (nodes.Any(node => node.TypeId == inputTypeId)
            && !nodes.Any(node => node.NodeType == NodeType.Output && node.DisplayName == title))
        {
            nodes.Add(new PaletteNodeViewModel(placeholderTypeId, title, category));
        }
    }

    private static string GetGroupDisplayName(PaletteGroupKey key) =>
        key.SpecialGroup == SpecialGroup.Biological ? NodeLibraryStrings.BiologicalAnalysis
        : key.SpecialGroup == SpecialGroup.ImageAnalysis ? NodeLibraryStrings.ImageAnalysis
        : key.NodeType is { } nodeType
            ? PaletteNodeViewModel.GetNodeTypeDisplayName(nodeType)
            : NodeLibraryStrings.Communication;

    private static int GetGroupSortIndex(PaletteGroupKey key) =>
        key.SpecialGroup switch
        {
            SpecialGroup.Biological => int.MaxValue,
            // Placed directly after Basic Process (index 6).
            SpecialGroup.ImageAnalysis => (GetNodeTypeSortIndex(NodeType.BasicProcess) * 2) + 1,
            _ => key.NodeType is null ? 5 : GetNodeTypeSortIndex(key.NodeType.Value) * 2,
        };

    private static int GetNodeTypeSortIndex(NodeType nodeType)
    {
        for (var index = 0; index < NodeTypeOrder.Count; index++)
        {
            if (NodeTypeOrder[index] == nodeType)
            {
                return index;
            }
        }

        return NodeTypeOrder.Count;
    }

    private readonly record struct PaletteGroupKey(NodeType? NodeType, SpecialGroup SpecialGroup = SpecialGroup.None);

    private enum SpecialGroup
    {
        None,
        ImageAnalysis,
        Biological,
    }
}
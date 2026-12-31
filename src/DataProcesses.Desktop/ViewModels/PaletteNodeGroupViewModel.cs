using System.Collections.ObjectModel;

using DataProcesses.Plugin.Abstractions;
using NodeKind = DataProcesses.Plugin.Abstractions.NodeType;

namespace DataProcesses.Desktop.ViewModels;

public sealed class PaletteNodeGroupViewModel : ViewModelBase
{
    private const string UncategorizedName = "Other";

    private readonly Action<bool>? expandedChanged;
    private readonly bool isBiological;
    private bool isExpanded;

    public PaletteNodeGroupViewModel(
        NodeType? nodeType,
        string displayName,
        IEnumerable<PaletteNodeViewModel> nodes,
        bool isExpanded = true,
        Action<bool>? expandedChanged = null,
        bool isBiological = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(nodes);

        NodeType = nodeType;
        DisplayName = displayName;
        Nodes = new(nodes);
        this.isExpanded = isExpanded;
        this.expandedChanged = expandedChanged;
        this.isBiological = isBiological;

        var categories = isBiological
            ? Nodes.GroupBy(_ => string.Empty).OrderBy(group => group.Key)
            : nodeType is null
            ? Nodes.GroupBy(node => NodePaletteViewModel.GetCommunicationCategory(node)
                    ?? throw new InvalidOperationException($"Unknown communication node type '{node.TypeId}'."))
                .OrderBy(group => GetCommunicationCategoryOrder(group.Key))
            : Nodes.GroupBy(node => nodeType == NodeKind.Input
                    ? NodePaletteViewModel.GetInputCategory(node) ?? GetCategoryName(node.Category)
                    : nodeType == NodeKind.Output
                        ? NodePaletteViewModel.GetOutputCategory(node) ?? GetCategoryName(node.Category)
                    : GetCategoryName(node.Category), StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => nodeType == NodeKind.Input ? NodePaletteViewModel.GetInputCategoryOrder(group.Key)
                    : nodeType == NodeKind.Output ? NodePaletteViewModel.GetOutputCategoryOrder(group.Key) : 0)
                .ThenBy(static group => group.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var category in categories)
        {
            Categories.Add(new PaletteNodeCategoryViewModel(category.Key, nodeType == NodeKind.Input
                ? category.OrderBy(NodePaletteViewModel.GetInputNodeOrder).ThenBy(node => node.DisplayName, StringComparer.OrdinalIgnoreCase)
                : nodeType == NodeKind.Output
                    ? category.OrderBy(NodePaletteViewModel.GetOutputNodeOrder).ThenBy(node => node.DisplayName, StringComparer.OrdinalIgnoreCase)
                : category));
        }
    }

    public NodeType? NodeType { get; }

    public string DisplayName { get; }

    public ObservableCollection<PaletteNodeViewModel> Nodes { get; }

    public ObservableCollection<PaletteNodeCategoryViewModel> Categories { get; } = [];

    public int Count => Nodes.Count;

    public bool ShowCategoryHeaders => !isBiological && (NodeType is null || Categories.Count > 1
        || (NodeType == NodeKind.Input && Nodes.Any(node => NodePaletteViewModel.GetInputCategory(node) is not null))
        || (NodeType == NodeKind.Output && Nodes.Any(node => NodePaletteViewModel.GetOutputCategory(node) is not null)));

    public bool IsExpanded
    {
        get => isExpanded;
        set
        {
            if (SetProperty(ref isExpanded, value))
            {
                expandedChanged?.Invoke(value);
            }
        }
    }

    private static string GetCategoryName(string? category)
    {
        return string.IsNullOrWhiteSpace(category) ? UncategorizedName : category.Trim();
    }

    private static int GetCommunicationCategoryOrder(string category) => category switch
    {
        "Serial" => 0,
        "BLE" => 1,
        "MQTT" => 2,
        _ => throw new InvalidOperationException($"Unknown communication category '{category}'."),
    };
}
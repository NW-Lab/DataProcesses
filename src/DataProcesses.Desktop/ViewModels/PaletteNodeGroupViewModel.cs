using System.Collections.ObjectModel;

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

public sealed class PaletteNodeGroupViewModel : ViewModelBase
{
    private const string UncategorizedName = "Other";

    private readonly Action<bool>? expandedChanged;
    private bool isExpanded;

    public PaletteNodeGroupViewModel(
        NodeType? nodeType,
        string displayName,
        IEnumerable<PaletteNodeViewModel> nodes,
        bool isExpanded = true,
        Action<bool>? expandedChanged = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(nodes);

        NodeType = nodeType;
        DisplayName = displayName;
        Nodes = new(nodes);
        this.isExpanded = isExpanded;
        this.expandedChanged = expandedChanged;

        var categories = nodeType is null
            ? Nodes.GroupBy(node => NodePaletteViewModel.GetCommunicationCategory(node)
                    ?? throw new InvalidOperationException($"Unknown communication node type '{node.TypeId}'."))
                .OrderBy(group => GetCommunicationCategoryOrder(group.Key))
            : Nodes.GroupBy(static node => GetCategoryName(node.Category), StringComparer.OrdinalIgnoreCase)
                .OrderBy(static group => group.Key, StringComparer.OrdinalIgnoreCase);
        foreach (var category in categories)
        {
            Categories.Add(new PaletteNodeCategoryViewModel(category.Key, category));
        }
    }

    public NodeType? NodeType { get; }

    public string DisplayName { get; }

    public ObservableCollection<PaletteNodeViewModel> Nodes { get; }

    public ObservableCollection<PaletteNodeCategoryViewModel> Categories { get; } = [];

    public int Count => Nodes.Count;

    public bool ShowCategoryHeaders => NodeType is null || Categories.Count > 1;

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
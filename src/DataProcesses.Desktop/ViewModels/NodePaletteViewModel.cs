using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.Input;

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

public sealed class NodePaletteViewModel : ViewModelBase
{
    private static readonly IReadOnlyList<NodeType> NodeTypeOrder =
    [
        NodeType.Debug,
        NodeType.Input,
        NodeType.BasicProcess,
        NodeType.Output,
    ];

    private readonly IReadOnlyList<PaletteNodeViewModel> allNodes;
    private readonly Dictionary<NodeType, bool> expandedStates = [];
    private string searchText = string.Empty;
    private bool isCompact = true;

    public NodePaletteViewModel(IEnumerable<INodeFactory> factories)
    {
        ArgumentNullException.ThrowIfNull(factories);

        allNodes = factories
            .OrderBy(static factory => GetNodeTypeSortIndex(factory.Definition.NodeType))
            .ThenBy(static factory => factory.Definition.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(static factory => new PaletteNodeViewModel(factory))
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
    /// Gets or sets whether Blocks are shown as single-line rows instead of detailed cards.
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
            .GroupBy(static node => node.NodeType)
            .OrderBy(static group => GetNodeTypeSortIndex(group.Key)))
        {
            // Filtering always reveals matches; user expansion choices apply only to the unfiltered library.
            var isExpanded = isSearchActive || expandedStates.GetValueOrDefault(group.Key, true);
            Groups.Add(new PaletteNodeGroupViewModel(
                group.Key,
                group.OrderBy(static node => node.DisplayName, StringComparer.OrdinalIgnoreCase),
                isExpanded,
                isSearchActive ? null : OnGroupExpandedChanged));
        }
    }

    private void OnGroupExpandedChanged(NodeType nodeType, bool isExpanded)
    {
        expandedStates[nodeType] = isExpanded;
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
            || node.NodeTypeDisplayName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || node.Category.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || node.TypeId.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
    }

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
}
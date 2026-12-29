using DataProcesses.Nodes.BuiltIn.Blocks.StreamChartTS;
using DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;

namespace DataProcesses.Desktop.ViewModels;

public sealed class ChartSeriesViewModel : ViewModelBase
{
    private readonly Action<int, bool> changed;
    private bool isSelected = true;
    private bool isAvailable;
    private string name;

    public ChartSeriesViewModel(int index, Action<int, bool> changed)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(index, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, ChartOutputBlock.MaximumSeries);
        ArgumentNullException.ThrowIfNull(changed);
        Index = index;
        this.changed = changed;
        name = $"CH{index}";
    }

    public int Index { get; }
    public string Color
    {
        get
        {
            var (red, green, blue) = StreamChartTSHistory.GetChannelColor(Index);
            return $"#{red:X2}{green:X2}{blue:X2}";
        }
    }

    public string Name
    {
        get => name;
        private set => SetProperty(ref name, value);
    }

    public bool IsAvailable
    {
        get => isAvailable;
        private set => SetProperty(ref isAvailable, value);
    }

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (SetProperty(ref isSelected, value))
            {
                changed(Index, value);
            }
        }
    }

    public void Update(string? label, bool available, bool selected)
    {
        Name = string.IsNullOrWhiteSpace(label) ? $"CH{Index}" : label;
        IsAvailable = available;
        SetProperty(ref isSelected, selected, nameof(IsSelected));
    }
}

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ChartOutput;

public static class ChartOutputBlock
{
    public const string TypeId = "dataprocesses.output.stream-chart-st";
    public const string LegacyFixedRateTypeId = "dataprocesses.output.stream-chart-fs";
    public const int MaximumSeries = 16;
    public const string IconPath = "Blocks/StreamChartTS/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "ChartOutput", "Output", "0.6.0", CreatePorts(),
        NodeType.Output, "ChartOutput", "Time-series chart", IconPath,
        new DashboardWidgetDefinition(true, 4, 3),
        "Displays time-series or fixed-rate numeric data as a chart.");

    public static string GetInputPortId(int index)
    {
        if (index is < 1 or > MaximumSeries)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return $"stream-{index}";
    }

    public static bool TryGetInputIndex(string id, out int index)
    {
        for (index = 1; index <= MaximumSeries; index++)
        {
            if (string.Equals(id, GetInputPortId(index), StringComparison.Ordinal))
            {
                return true;
            }
        }

        index = 0;
        return false;
    }

    private static IReadOnlyList<PortDefinition> CreatePorts()
    {
        var ports = new PortDefinition[MaximumSeries];
        for (var index = 1; index <= ports.Length; index++)
        {
            ports[index - 1] = new PortDefinition(
                GetInputPortId(index), $"Series {index}", PortDirection.Input, PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: index == 1 ? PortDataSchema.Unspecified : PortDataSchema.TimeSeries1D,
                SupportedDataSchemas: index == 1
                    ? [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D] : null,
                Description: index == 1
                    ? "First TS input or one multi-channel FS input."
                    : "Additional TS series input.")
            {
                InputSchemaGroup = "chart",
                MaximumConnections = 1,
            };
        }

        return ports;
    }
}

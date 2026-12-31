using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeatmapOutput;

public static class HeatmapOutputBlock
{
    public const string TypeId = "dataprocesses.output.vector-chart";
    public const string InputPortId = "input";
    public const string ImageOutputPortId = "image";
    public const string IconPath = "Blocks/StreamChartVector/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "HeatmapOutput",
        Category: "Signal Analysis",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                InputPortId, "Vector", PortDirection.Input, PortDataKind.FastStream,
                DataSchema: PortDataSchema.NumericVector1D,
                Description: "Numeric vectors to display as intensity over time."),
            new PortDefinition(
                ImageOutputPortId, "Image", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.Image2D,
                Description: "RGB24 image of the updated heatmap for each input vector."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "HeatmapOutput",
        Subtitle: "Vector heatmap",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 6, GridHeight: 4),
        Description: "Displays numeric vectors as an intensity-over-time heatmap and outputs the rendered image.");
}

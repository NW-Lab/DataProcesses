using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

public static class TextOutputBlock
{
    public const string TypeId = "dataprocesses.output.stream";
    public const string InputPortId = "input";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/StreamOutputTS/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "TextOutput", "Debug", "0.5.0",
        [
            new PortDefinition(InputPortId, "Data", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.NumericVector1D],
                Description: "Numeric TS, FS or Vector frames for diagnostic text display."),
            new PortDefinition(PayloadInputPortId, "Payload", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Start or Stop output and configure maxFrames and durationSeconds."),
        ],
        NodeType: NodeType.Debug, Title: "TextOutput", Subtitle: "Diagnostic text",
        IconPath: IconPath, DashboardWidget: new DashboardWidgetDefinition(true, 3, 3),
        Description: "Displays bounded diagnostic text for numeric frames on the Dashboard.");
}

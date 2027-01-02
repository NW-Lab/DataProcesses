using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

public static class TextOutputBlock
{
    public const string TypeId = "dataprocesses.output.stream";
    public const string InputPortId = "input";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/StreamOutputTS/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "TextOut", "Output", "0.6.0",
        [
            new PortDefinition(InputPortId, "Data", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.NumericVector1D],
                Description: "Numeric TS, FS or Vector frames whose current value is displayed."),
            new PortDefinition(PayloadInputPortId, "Payload", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Start or Stop output and configure maxFrames and durationSeconds."),
        ],
        NodeType: NodeType.Output, Title: "TextOut", Subtitle: "Current value",
        IconPath: IconPath, DashboardWidget: new DashboardWidgetDefinition(true, 3, 3),
        Description: "Shows the current value of numeric frames on the Dashboard; Debug mode shows the received-frame log.");
}

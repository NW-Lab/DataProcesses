using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextFileOutput;

public static class TextFileOutputBlock
{
    public const string TypeId = "dataprocesses.output.text-file";
    public const string InputPortId = "input";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/StreamOutputTS/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "TextFileOutput", "Output", "0.5.0",
        [
            new PortDefinition(InputPortId, "Data", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.NumericVector1D],
                Description: "Numeric TS, FS or Vector frames to write as UTF-8 text."),
            new PortDefinition(PayloadInputPortId, "Payload", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Start or Stop output and configure maxFrames, durationSeconds, filePath and writeMode."),
        ],
        NodeType: NodeType.Output, Title: "TextFileOutput", Subtitle: "Diagnostic text file",
        IconPath: IconPath, DashboardWidget: new DashboardWidgetDefinition(false),
        Description: "Appends or writes numeric frames to a UTF-8 text file. New overwrites an existing file.");
}

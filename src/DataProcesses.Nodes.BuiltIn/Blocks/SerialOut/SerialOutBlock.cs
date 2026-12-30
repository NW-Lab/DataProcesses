using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialOut;

public static class SerialOutBlock
{
    public const string TypeId = "dataprocesses.output.serial";
    public const string DataPortId = "data";
    public const string MessagePortId = "message";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "SerialOut", "Output", "0.1.0",
        [
            new PortDefinition(DataPortId, "Data", PortDirection.Input, PortDataKind.FastStream,
                IsRequired: false,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D,
                    PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D],
                Description: "TS/FS samples are sent as CSV rows; Vector and Matrix are sent as JSON arrays."),
            new PortDefinition(MessagePortId, "JSON Message", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Sends the complete JSON Message envelope as a JSON line."),
        ],
        NodeType: NodeType.Output, Title: "SerialOut", Subtitle: "Serial output",
        IconPath: "Blocks/SerialInputTS/icon.png",
        Description: "Writes numeric data and JSON Messages to a serial device as UTF-8 lines.");
}

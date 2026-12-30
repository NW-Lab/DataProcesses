using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleOut;

public static class BleOutBlock
{
    public const string TypeId = "dataprocesses.output.ble";
    public const string DataPortId = "data";
    public const string MessagePortId = "message";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "BleOut", "Output", "0.1.0",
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
        NodeType: NodeType.Output, Title: "BleOut", Subtitle: "BLE GATT output",
        IconPath: "Blocks/BleInputTS/icon.png",
        Description: "Writes numeric data and JSON Messages to a BLE UART-style characteristic as UTF-8 lines.");
}

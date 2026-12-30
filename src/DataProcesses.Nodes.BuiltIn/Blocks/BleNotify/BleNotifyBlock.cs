using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleNotify;

public static class BleNotifyBlock
{
    public const string TypeId = "dataprocesses.input.ble-notify";
    public const string DataPortId = "data";
    public const string ControlPortId = "payload";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "BleNotify", "Sources", "0.1.0",
        [
            new PortDefinition(ControlPortId, "Payload", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Send a JSON payload with command Start or Stop to control BLE notification reception."),
            new PortDefinition(DataPortId, "Data", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.NumericVector1D],
                Description: "BLE notification data as TS, FS or Vector; the connected input selects the schema."),
        ],
        NodeType: NodeType.Input, Title: "BleNotify", Subtitle: "Controlled BLE GATT",
        IconPath: "Blocks/BleInputTS/icon.png",
        Description: "Receives BLE notifications with Payload-controlled start and stop.");
}

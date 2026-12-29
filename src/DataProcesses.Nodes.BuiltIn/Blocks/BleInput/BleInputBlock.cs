using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.BleInput;

public static class BleInputBlock
{
    public const string TypeId = "dataprocesses.input.ble";
    public const string DataPortId = "data";
    public const string LegacyTimeSeriesTypeId = "dataprocesses.input.ble-st";
    public const string LegacyFixedRateTypeId = "dataprocesses.input.ble-fs";
    public const string LegacyVectorTypeId = "dataprocesses.input.ble-vector";

    public static IReadOnlyDictionary<string, PortDataSchema> LegacyTypeSchemas { get; } =
        new Dictionary<string, PortDataSchema>(StringComparer.Ordinal)
        {
            [LegacyTimeSeriesTypeId] = PortDataSchema.TimeSeries1D,
            [LegacyFixedRateTypeId] = PortDataSchema.FixedRateTimeSeries1D,
            [LegacyVectorTypeId] = PortDataSchema.NumericVector1D,
        };

    public static NodeDefinition Definition { get; } = new(
        TypeId: TypeId,
        DisplayName: "BLE Input",
        Category: "Sources",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                Id: DataPortId,
                DisplayName: "Data",
                Direction: PortDirection.Output,
                DataKind: PortDataKind.FastStream,
                IsRequired: false,
                SupportedDataSchemas:
                [
                    PortDataSchema.TimeSeries1D,
                    PortDataSchema.FixedRateTimeSeries1D,
                    PortDataSchema.NumericVector1D,
                ],
                Description: "The connected input selects the output schema."),
        ],
        NodeType: NodeType.Input,
        Title: "BLE Input",
        Subtitle: "BLE GATT",
        IconPath: "Blocks/BleInputTS/icon.png",
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: false),
        Description: "Reads BLE GATT notifications and emits typed data selected by the connected input.");
}

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.SerialInput;

public static class SerialInputBlock
{
    public const string TypeId = "dataprocesses.input.serial-st";
    public const string LegacyVectorTypeId = "dataprocesses.input.serial-vector";
    public const string DataPortId = "stream";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "Serial Input", "Sources", "0.2.0",
        [new PortDefinition(DataPortId, "Data", PortDirection.Output, PortDataKind.FastStream,
            IsRequired: false,
            SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D],
            Description: "Emits TS or a three-element Vector according to the Inspector format.")],
        NodeType: NodeType.Input,
        Title: "Serial Input",
        Subtitle: "Serial CSV",
        IconPath: "Blocks/SerialInputTS/icon.png",
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: false, GridWidth: 2, GridHeight: 1),
        Description: "Reads serial CSV rows and emits time-series or vector data.");
}

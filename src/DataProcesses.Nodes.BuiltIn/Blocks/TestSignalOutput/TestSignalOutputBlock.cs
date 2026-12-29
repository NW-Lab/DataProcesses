using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;

public static class TestSignalOutputBlock
{
    public const string TypeId = "dataprocesses.test-signal";
    public const string LegacyFixedRateTypeId = "dataprocesses.test-signal-fs";
    public const string LegacyVectorTypeId = "dataprocesses.test-signal-vec";
    public const string LegacyImageTypeId = "dataprocesses.test-signal-img";
    public const string StreamPortId = "stream";
    public const string PayloadInputPortId = "payload-in";
    public const string PayloadOutputPortId = "payload-out";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "TestSignal Output", "Sources", "0.2.0",
        [
            new PortDefinition(PayloadInputPortId, "Payload In", PortDirection.Input, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "TS accepts settings. Vector and Image report Payload settings but generate from Inspector settings. FS does not accept Payload."),
            new PortDefinition(StreamPortId, "Signal", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D,
                    PortDataSchema.NumericVector1D, PortDataSchema.Image2D],
                Description: "Generated TS, FS, Vector or Image, selected in the Inspector."),
            new PortDefinition(PayloadOutputPortId, "Payload Out", PortDirection.Output, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "TS, Vector and Image emit status and optionally pass through Payload messages. FS emits no Payload."),
        ],
        NodeType: NodeType.Input, Title: "TestSignal Output", Subtitle: "TS / FS / Vector / Image",
        IconPath: "Blocks/TestSignalTS/icon.png",
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 2, GridHeight: 1),
        Description: "Generates a configurable test signal as TS, FS, Vector or Image.");
}

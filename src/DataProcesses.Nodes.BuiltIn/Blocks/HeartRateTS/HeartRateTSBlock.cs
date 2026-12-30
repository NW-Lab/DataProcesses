using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;

/// <summary>
/// Declares the stable identity and Fast Stream port contract for the HeartRateTS Block.
/// </summary>
public static class HeartRateTSBlock
{
    public const string TypeId = "dataprocesses.analysis.heart-rate-st";

    // Misspelled ID persisted by older Flows; migrated to TypeId on load.
    public const string LegacyTypeId = "dataprocesses.analysis.hart-rate-st";
    public const string InputPortId = "stream-in";
    public const string OutputPortId = "heart-rate";
    public const string JsonOutputPortId = "heart-rate-json";
    public const string IconPath = "Blocks/HeartRateTS/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Wave2HeartRate",
        Category: "Signal Analysis",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Stream In",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "Timed waveform; the first channel is analyzed."),
            new PortDefinition(
                OutputPortId,
                "Heart Rate",
                PortDirection.Output,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "Heart rate in BPM every five seconds, or every input sample in legacy mode."),
            new PortDefinition(JsonOutputPortId, "Heart Rate JSON", PortDirection.Output, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Heart rate in BPM every five seconds; null when unavailable."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Wave2HeartRate",
        Subtitle: "Heart rate",
        IconPath: IconPath,
        Description: "Wave2HeartRate (formerly HeartRateTS) estimates heart rate from waveform peaks. Not for medical diagnosis.");
}
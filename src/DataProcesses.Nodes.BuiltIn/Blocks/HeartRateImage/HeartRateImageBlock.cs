using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeartRateImage;

/// <summary>
/// Declares the stable identity and image-to-heart-rate contract for the HeartRateImage Block.
/// </summary>
public static class HeartRateImageBlock
{
    public const string TypeId = "dataprocesses.analysis.heart-rate-image";

    // Misspelled ID persisted by older Flows; migrated to TypeId on load.
    public const string LegacyTypeId = "dataprocesses.analysis.hart-rate-image";
    public const string InputPortId = "image-in";
    public const string OutputPortId = "heart-rate";
    public const string JsonOutputPortId = "heart-rate-json";
    public const string IconPath = "Blocks/HeartRateImage/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Image2HeartRate",
        Category: "Signal Analysis",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Image In",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "RGB or RGBA image frames; the center region is analyzed."),
            new PortDefinition(
                OutputPortId,
                "Heart Rate",
                PortDirection.Output,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "Five-second heart rate, POS waveform, or legacy per-frame heart rate, depending on settings."),
            new PortDefinition(JsonOutputPortId, "Heart Rate JSON", PortDirection.Output, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Heart rate in BPM every five seconds; null when unavailable."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Image2HeartRate",
        Subtitle: "rPPG heart rate",
        IconPath: IconPath,
        Description: "Image2HeartRate (formerly HeartRateImage) estimates heart rate from image color changes. Not for medical diagnosis.");
}
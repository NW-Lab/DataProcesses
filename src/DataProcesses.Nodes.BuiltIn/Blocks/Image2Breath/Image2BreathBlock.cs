using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Image2Breath;

/// <summary>
/// Declares the stable identity and image-to-respiration contract for the Image2Breath Block.
/// </summary>
public static class Image2BreathBlock
{
    public const string TypeId = "dataprocesses.analysis.breath-image";
    public const string InputPortId = "image-in";
    public const string OutputPortId = "breath-rate";
    public const string JsonOutputPortId = "breath-json";
    public const string IconPath = "Blocks/Image2Breath/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Image2Breath",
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
                Description: "Sequential RGB or RGBA image frames used to extract the central region's Cg signal."),
            new PortDefinition(
                OutputPortId,
                "Breath Stream",
                PortDirection.Output,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "Depending on Inspector selection, emits breaths per minute every five seconds or a filtered waveform per image."),
            new PortDefinition(
                JsonOutputPortId,
                "Breath JSON",
                PortDirection.Output,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "When selected, emits breathRateBpm every five seconds; null means unavailable."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Image2Breath",
        Subtitle: "Image respiration",
        IconPath: IconPath,
        Description: "Image2Breath (formerly BreathImage) experimentally estimates respiration from image color changes. Not for medical diagnosis.");
}
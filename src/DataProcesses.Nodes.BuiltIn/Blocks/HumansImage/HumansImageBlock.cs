using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;

/// <summary>
/// Declares the stable identity and image-to-face-candidate-count contract for Image2FaceCount.
/// </summary>
public static class HumansImageBlock
{
    public const string TypeId = "dataprocesses.analysis.humans-image";
    public const string InputPortId = "image-in";
    public const string OutputPortId = "humans-count";
    public const string IconPath = "Blocks/HumansImage/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Image2FaceCount",
        Category: "Image Analysis",
        Version: "0.1.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Image In",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "RGB24 or RGBA32 image to analyze; Gray8 produces zero."),
            new PortDefinition(
                OutputPortId,
                "Face Count",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "One sample containing the number of face-like regions."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Image2FaceCount",
        Subtitle: "Face count",
        IconPath: IconPath,
        Description: "Counts face-like skin-color regions in an image; this is not a validated face detector.");
}
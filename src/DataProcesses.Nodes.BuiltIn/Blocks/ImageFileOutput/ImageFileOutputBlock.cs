using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageFileOutput;

/// <summary>
/// Declares the Image File Output Block's image and Payload inputs.
/// </summary>
public static class ImageFileOutputBlock
{
    public const string TypeId = "dataprocesses.output.image-file";
    public const string ImageInputPortId = "image";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/ImageFileOutput/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Image File Output",
        Category: "Output",
        Version: "0.1.0",
        Ports:
        [
            new PortDefinition(
                ImageInputPortId,
                "Image",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "Writes each incoming ImageFrame to an image file with OpenCV imwrite."),
            new PortDefinition(
                PayloadInputPortId,
                "Payload",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optionally changes filePath and writeMode for subsequent images."),
        ],
        NodeType: NodeType.Output,
        Title: "Image File Output",
        Subtitle: "OpenCV image file sink",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: false),
        Description: "Writes incoming ImageFrame data to image files using OpenCV imwrite.");
}

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

/// <summary>
/// Declares the stable identity and image-display contract for the Image Output Block.
/// </summary>
public static class ImageOutputBlock
{
    public const string TypeId = "dataprocesses.output.image";
    public const string InputPortId = "input";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/ImageOutput/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Image Output",
        Category: "Output",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Image",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "Displays incoming ImageFrame data using an OpenCV HighGUI window."),
            new PortDefinition(
                PayloadInputPortId,
                "Payload",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optionally updates windowName, windowMode, windowWidth, and windowHeight for subsequent images."),
        ],
        NodeType: NodeType.Output,
        Title: "Image Output",
        Subtitle: "OpenCV image window",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(
            IsVisibleByDefault: true,
            GridWidth: 3,
            GridHeight: 2),
        Description: "Displays incoming ImageFrame data using an OpenCV HighGUI window and also provides a Dashboard preview.");
}



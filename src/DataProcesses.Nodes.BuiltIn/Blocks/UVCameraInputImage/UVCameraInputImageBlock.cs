using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.UVCameraInputImage;

/// <summary>
/// Declares the stable identity and port contract for the UVCamera2Image Block.
/// </summary>
public static class UVCameraInputImageBlock
{
    public const string TypeId = "dataprocesses.input.uv-camera-image";
    public const string ControlInputPortId = "control";
    public const string ImageOutputPortId = "image";
    public const string IconPath = "Blocks/UVCameraInputImage/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId,
        "UVCamera2Image",
        "Sources",
        "0.1.0",
        [
            new PortDefinition(ControlInputPortId, "Control", PortDirection.Input, PortDataKind.JsonMessage, IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optional JSON Message with boolean isPlay to start or stop capture."),
            new PortDefinition(ImageOutputPortId, "Image", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D,
                Description: "RGB24 image frames with the dimensions returned by the camera."),
        ],
        NodeType.Input,
        "UVCamera2Image",
        "UV camera stream",
        IconPath,
        new DashboardWidgetDefinition(IsVisibleByDefault: true, GridWidth: 3, GridHeight: 2),
        Description: "Captures RGB24 image frames from a UV camera accessible by camera index.");
}
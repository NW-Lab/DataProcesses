using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;

/// <summary>
/// Declares the stable identity and port contract for the CameraInputImage Block.
/// </summary>
public static class CameraInputImageBlock
{
    public const string TypeId = "dataprocesses.input.camera-image";
    public const string TriggerInputPortId = "trigger";
    public const string StatusOutputPortId = "status";
    public const string ImageOutputPortId = "image";
    public const string CameraMode = "Camera";
    public const string MovieMode = "Movie";
    public const string IconPath = "Blocks/CameraInputImage/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId: TypeId,
        DisplayName: "CameraInputImage",
        Category: "Sources",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                TriggerInputPortId,
                "Control",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optional JSON controls: Trigger=true, mode=Camera|Movie, play=Play|Stop, command=getCameraInfo|setCameraNo, cameraNo=integer, autoGain=On|Off, WB=On|Off, and whiteBalanceTemperature=2000..10000 K."),
            new PortDefinition(
                StatusOutputPortId,
                "Status",
                PortDirection.Output,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Emits the selected mode, play state, camera number, requested image dimensions, FPS, and requested autoGain/WB settings after control changes or getCameraInfo."),
            new PortDefinition(
                ImageOutputPortId,
                "Image",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "RGB24 image frames from the selected local camera or movie source."),
        ],
        NodeType: NodeType.Input,
        Title: "CameraInputImage",
        Subtitle: "Camera / Movie source",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(
            IsVisibleByDefault: true,
            GridWidth: 3,
            GridHeight: 2),
        Description: "Captures RGB24 frames from a local camera or movie, accepts JSON controls, and emits source status.");
}
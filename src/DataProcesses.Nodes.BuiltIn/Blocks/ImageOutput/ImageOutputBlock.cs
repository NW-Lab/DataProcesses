using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

/// <summary>
/// Declares the stable identity and image-display contract for the ImageOut Block.
/// </summary>
public static class ImageOutputBlock
{
    public const string TypeId = "dataprocesses.output.image";
    public const string InputPortId = "input";

    /// <summary>Removed in 0.3.0; saved connections to this port are dropped when a project is loaded.</summary>
    public const string LegacyPayloadInputPortId = "payload-in";

    public const string IconPath = "Blocks/ImageOutput/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "ImageOut",
        Category: "Output",
        Version: "0.3.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Image",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "Shows incoming ImageFrame data as the latest image on the Dashboard."),
        ],
        NodeType: NodeType.Output,
        Title: "ImageOut",
        Subtitle: "Dashboard image",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(
            IsVisibleByDefault: true,
            GridWidth: 3,
            GridHeight: 2),
        Description: "Shows incoming ImageFrame data as an image preview on the Dashboard. No separate window is opened.");
}

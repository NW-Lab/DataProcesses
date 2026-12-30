using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieInputImage;

/// <summary>
/// Declares the stable identity and port contract for the MovieFile2Image Block.
/// </summary>
public static class MovieInputImageBlock
{
    public const string TypeId = "dataprocesses.input.movie-image";
    public const string ControlInputPortId = "control";
    public const string ImageOutputPortId = "image";
    public const string IconPath = "Blocks/MovieInputImage/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId: TypeId,
        DisplayName: "MovieFile2Image",
        Category: "Sources",
        Version: "0.1.0",
        Ports:
        [
            new PortDefinition(
                ControlInputPortId,
                "Control",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optional JSON Message with boolean isPlay to start or stop playback."),
            new PortDefinition(
                ImageOutputPortId,
                "Image",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.Image2D,
                Description: "Sequential RGB24 frames decoded from the movie and resized to the configured dimensions."),
        ],
        NodeType: NodeType.Input,
        Title: "MovieFile2Image",
        Subtitle: "Movie playback",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(
            IsVisibleByDefault: true,
            GridWidth: 3,
            GridHeight: 2),
        Description: "Reads and loops a movie file, emitting RGB24 image frames during playback.");
}
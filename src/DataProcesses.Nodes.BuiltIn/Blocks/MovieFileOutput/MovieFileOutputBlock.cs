using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

/// <summary>
/// Declares the Movie File Output Block's image and Payload inputs.
/// </summary>
public static class MovieFileOutputBlock
{
    public const string TypeId = "dataprocesses.output.movie-file";
    public const string ImageInputPortId = "image";
    public const string PayloadInputPortId = "payload-in";
    public const string IconPath = "Blocks/MovieFileOutput/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Movie File Output",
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
                Description: "Records incoming ImageFrame data using OpenCV VideoWriter."),
            new PortDefinition(
                PayloadInputPortId,
                "Payload",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optionally configures filePath, framesPerSecond, fourCc, overwriteExisting, and command (Start or Stop)."),
        ],
        NodeType: NodeType.Output,
        Title: "Movie File Output",
        Subtitle: "OpenCV video file sink",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(IsVisibleByDefault: false),
        Description: "Records ImageFrame data to a video file using OpenCV VideoWriter.");
}

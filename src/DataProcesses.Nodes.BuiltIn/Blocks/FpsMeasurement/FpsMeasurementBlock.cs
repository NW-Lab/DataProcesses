using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FpsMeasurement;

/// <summary>
/// Declares the stable identity and image-to-frame-rate contract for FpsMeasurement.
/// </summary>
public static class FpsMeasurementBlock
{
    public const string TypeId = "dataprocesses.analysis.fps-measurement";
    public const string InputPortId = "image-in";
    public const string OutputPortId = "fps";
    public const string OutputChannelName = "fps";
    public const string IconPath = "Blocks/FpsMeasurement/icon.png";

    /// <summary>
    /// Arrival history used to average the frame rate. The previous arrival is always kept, so slower rates use the interval since that arrival instead.
    /// </summary>
    public static readonly TimeSpan MeasurementWindow = TimeSpan.FromSeconds(1);

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "FpsMeasurement",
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
                Description: "Image frames whose arrival rate is measured; pixel content is ignored."),
            new PortDefinition(
                OutputPortId,
                "FPS",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "One sample per received image: the frames per second over the last second, or from the interval since the previous image when none arrived within that second."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "FpsMeasurement",
        Subtitle: "Frame rate",
        IconPath: IconPath,
        Description: "Measures how many image frames per second reach this node and outputs the rate as a Fast Stream.");
}

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveMovingAverage;

public static class WaveMovingAverageBlock
{
    public const string TypeId = "dataprocesses.filter.moving-average";
    public const string InputPortId = "input";
    public const string OutputPortId = "output";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "WaveMovingAverage", "Signal Processing", "0.2.0",
        [
            new PortDefinition(InputPortId, "Input", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Timed wave or fixed-rate wave to smooth.") { MaximumConnections = 1 },
            new PortDefinition(OutputPortId, "Average", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Moving average with the same schema and timing as the input.")
                { MatchingInputPortId = InputPortId },
        ],
        NodeType.BasicProcess, "WaveMovingAverage", "Smooth wave", "Blocks/MovingAverage/icon.png",
        Description: "Smooths each waveform channel using a sample-count or time-based moving average.");
}

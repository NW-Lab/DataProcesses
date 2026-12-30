using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.WaveFrequencyFilter;

public static class WaveFrequencyFilterBlock
{
    public const string TypeId = "dataprocesses.filter.filter-st";
    public const string LegacyFixedRateTypeId = "dataprocesses.filter.filter-fs";
    public const string InputPortId = "input";
    public const string OutputPortId = "output";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "WaveFrequencyFilter", "Signal Processing", "0.2.0",
        [
            new PortDefinition(InputPortId, "Input", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Timed wave or fixed-rate wave to filter.") { MaximumConnections = 1 },
            new PortDefinition(OutputPortId, "Filtered", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Filtered wave with the same schema and timing as the input.")
                { MatchingInputPortId = InputPortId },
        ],
        NodeType.BasicProcess, "WaveFrequencyFilter", "Wave frequency filter",
        "Blocks/FilterTS/icon.png",
        Description: "Filters each waveform channel with a low-pass, high-pass, band-pass, band-stop, or notch filter.");
}

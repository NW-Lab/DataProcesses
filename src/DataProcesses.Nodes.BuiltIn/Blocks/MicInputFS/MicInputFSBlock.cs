using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MicInputFS;

/// <summary>
/// Declares the Fast Stream output contract for microphone capture.
/// </summary>
public static class MicInputFSBlock
{
    public const string TypeId = "dataprocesses.input.mic-fs";
    public const string StreamOutputPortId = "stream";
    public const string IconPath = "Blocks/MicInputFS/icon.png";

    public static NodeDefinition Definition { get; } = new(
        TypeId: TypeId,
        DisplayName: "Mic2Wave",
        Category: "Sources",
        Version: "0.1.0",
        Ports:
        [
            new PortDefinition(
                StreamOutputPortId,
                "Signal",
                PortDirection.Output,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.FixedRateTimeSeries1D,
                Description: "Fixed-rate mono or stereo microphone samples with sample-rate and timing metadata."),
        ],
        NodeType: NodeType.Input,
        Title: "Mic2Wave",
        Subtitle: "Microphone Fast Stream",
        IconPath: IconPath,
        Description: "Captures waveforms from the Windows default microphone.");
}
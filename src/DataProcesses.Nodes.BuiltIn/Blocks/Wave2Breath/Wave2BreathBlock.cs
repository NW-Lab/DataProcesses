using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;

/// <summary>
/// Declares the stable identity and port contract for the Wave2Breath Block.
/// </summary>
public static class Wave2BreathBlock
{
    public const string TypeId = "dataprocesses.analysis.breath-st";
    public const string InputPortId = "stream-in";
    public const string RateOutputPortId = "breath-rate";
    public const string JsonRateOutputPortId = "breath-json";
    public const string EventOutputPortId = "events";
    public const string IconPath = "Blocks/Wave2Breath/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Wave2Breath",
        Category: "Signal Analysis",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Stream In",
                PortDirection.Input,
                PortDataKind.FastStream,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "Timed numeric waveform; only the first channel is analyzed."),
            new PortDefinition(
                RateOutputPortId,
                "Breath Stream",
                PortDirection.Output,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.TimeSeries1D,
                Description: "When selected, emits breaths per minute every five seconds; NaN means unavailable."),
            new PortDefinition(
                JsonRateOutputPortId,
                "Breath JSON",
                PortDirection.Output,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "When selected, emits breathRateBpm every five seconds; null means unavailable."),
            new PortDefinition(
                EventOutputPortId,
                "Events",
                PortDirection.Output,
                PortDataKind.JsonMessage,
                IsRequired: false,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Optional signal-derived cough-like spike events; available independently of rate output."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Wave2Breath",
        Subtitle: "Respiration rate",
        IconPath: IconPath,
        Description: "Wave2Breath (formerly BreathTS) experimentally estimates respiration from waveform peaks. Not for medical diagnosis.");
}
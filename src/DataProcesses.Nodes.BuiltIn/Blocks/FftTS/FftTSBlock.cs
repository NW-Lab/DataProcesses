using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FftTS;

/// <summary>
/// Declares the stable identity and port contract for the unified FFT Block.
/// </summary>
public static class FftTSBlock
{
    public const string TypeId = "dataprocesses.analysis.fft-st";
    public const string InputPortId = "stream-in";
    public const string OutputPortId = "fft-vector";
    public const string SpectrumPortId = "spectrum";
    public const string MatrixPortId = "fft-matrix";
    public const string LegacySpectrumTypeId = "dataprocesses.analysis.fft";
    public const string IconPath = "Blocks/FftTS/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "FFT",
        Category: "Signal Analysis",
        Version: "0.3.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "Stream In",
                PortDirection.Input,
                PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Timed Wave, fixed-rate FS, numeric vector, or numeric matrix selected in the Inspector.") { MaximumConnections = 1 },
            new PortDefinition(
                OutputPortId,
                "FFT Vector",
                PortDirection.Output,
                PortDataKind.FastStream,
                IsRequired: false,
                DataSchema: PortDataSchema.NumericVector1D,
                Description: "One-sided magnitude of the first Wave or FS data channel, or the input vector."),
            new PortDefinition(SpectrumPortId, "Spectrum", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.Spectrum1D,
                Description: "Wave or FS spectra with frequency resolution and source timing."),
            new PortDefinition(MatrixPortId, "FFT Matrix", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.NumericMatrix2D,
                Description: "Two-dimensional magnitude matrix with DC at the top left."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "FFT",
        Subtitle: "Dashboard spectrum vector",
        IconPath: IconPath,
        DashboardWidget: new DashboardWidgetDefinition(
            IsVisibleByDefault: true,
            GridWidth: 3,
            GridHeight: 2),
        Description: "Computes magnitude spectra from a timed Wave, fixed-rate FS, numeric vector, or numeric matrix.");
}
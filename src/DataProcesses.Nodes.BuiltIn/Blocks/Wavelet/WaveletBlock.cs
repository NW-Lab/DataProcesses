using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;

public static class WaveletBlock
{
    public const string TypeId = "dataprocesses.analysis.wavelet";
    public const string InputPortId = "stream-in";
    public const string VectorPortId = "wavelet-vector";
    public const string MatrixPortId = "wavelet-matrix";
    public const string IconPath = "Blocks/Wavelet/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "Wavelet",
        Category: "Signal Analysis",
        Version: "0.2.0",
        Ports:
        [
            new PortDefinition(InputPortId, "Stream In", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D, PortDataSchema.NumericMatrix2D, PortDataSchema.FixedRateTimeSeries1D],
                Description: "Timed Wave, fixed-rate FS, numeric vector, or numeric matrix selected in the Inspector.") { MaximumConnections = 1 },
            new PortDefinition(VectorPortId, "Wavelet Vector", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.NumericVector1D,
                Description: "Packed Haar approximation and detail coefficients of the first Wave or FS data channel, or vector."),
            new PortDefinition(MatrixPortId, "Wavelet Matrix", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.NumericMatrix2D,
                Description: "Packed two-dimensional Haar approximation and detail coefficient quadrants."),
        ],
        NodeType: NodeType.BasicProcess,
        Title: "Wavelet",
        Subtitle: "Haar DWT",
        IconPath: IconPath,
        Description: "Decomposes a timed Wave, fixed-rate FS, numeric vector, or numeric matrix using the Haar discrete wavelet transform.");
}

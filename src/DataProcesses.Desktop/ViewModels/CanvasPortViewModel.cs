using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

public sealed class CanvasPortViewModel(CanvasNodeViewModel node, PortDefinition definition) : ViewModelBase
{
    public CanvasNodeViewModel Node { get; } = node;

    public PortDefinition Definition { get; } = definition;

    public string Id => Definition.Id;

    public string DisplayName => Definition.DisplayName;

    public PortDirection Direction => Definition.Direction;

    public PortDataKind DataKind => Definition.DataKind;

    public PortDataSchema DataSchema => Definition.DataSchema;

    public IReadOnlyList<PortDataSchema> SupportedDataSchemas => Definition.SupportedDataSchemas ?? [];

    public bool SelectsSchemaFromInput => IsOutput && SupportedDataSchemas.Count > 1;

    public bool IsInput => Direction == PortDirection.Input;

    public bool IsOutput => Direction == PortDirection.Output;

    public bool IsFastStream => DataKind == PortDataKind.FastStream;

    public bool IsJsonMessage => DataKind == PortDataKind.JsonMessage;

    public string KindLabel => DataKind == PortDataKind.FastStream ? "S" : "J";

    public string DataFamilyLabel => DataKind == PortDataKind.FastStream ? "Fast Stream" : "Payload";

    public bool HasDetailedSchema => DataSchema != PortDataSchema.Unspecified || SupportedDataSchemas.Count > 0;

    public string SchemaLabel => SelectsSchemaFromInput
        ? $"Selected by connected input ({string.Join(", ", SupportedDataSchemas.Select(GetSchemaBadge))})"
        : SupportedDataSchemas.Count > 0
            ? string.Join(", ", SupportedDataSchemas.Select(GetSchemaBadge))
        : DataSchema switch
        {
            PortDataSchema.Unspecified => "Unspecified",
            PortDataSchema.TimeSeries1D => "Time Series (1D)",
            PortDataSchema.FixedRateTimeSeries1D => "Fixed-Rate Time Series (1D)",
            PortDataSchema.Spectrum1D => "Spectrum (1D)",
            PortDataSchema.NumericVector1D => "Numeric Vector (1D)",
            PortDataSchema.NumericMatrix2D => "Numeric Matrix (2D)",
            PortDataSchema.Image2D => "Image (2D)",
            PortDataSchema.JsonEnvelope => "JSON Envelope",
            _ => "Unknown Schema",
        };

    public string SchemaBadge => SupportedDataSchemas.Count > 1
        ? "AUTO"
        : SupportedDataSchemas.Count == 1
            ? GetSchemaBadge(SupportedDataSchemas[0])
        : DataSchema switch
        {
            PortDataSchema.Unspecified => string.Empty,
            PortDataSchema.TimeSeries1D => "TS",
            PortDataSchema.FixedRateTimeSeries1D => "FS",
            PortDataSchema.Spectrum1D => "VEC",
            PortDataSchema.NumericVector1D => "VEC",
            PortDataSchema.NumericMatrix2D => "VEC",
            PortDataSchema.Image2D => "IMG",
            PortDataSchema.JsonEnvelope => "JSON",
            _ => "?",
        };

    public string KindBadgeBackground => IsFastStream ? PortKindColors.FastStream : PortKindColors.JsonMessage;

    public string SchemaBadgeBackground => IsFastStream ? PortKindColors.FastStreamSchemaBackground : PortKindColors.JsonMessageSchemaBackground;

    public string SchemaBadgeBorderBrush => IsFastStream ? PortKindColors.FastStreamSchemaBorder : PortKindColors.JsonMessageSchemaBorder;

    public string SchemaBadgeForeground => IsFastStream ? PortKindColors.FastStreamSchemaForeground : PortKindColors.JsonMessageSchemaForeground;

    public string ShapeClass => DataKind == PortDataKind.FastStream ? "fastStream" : "payload";

    public string DirectionLabel => IsInput ? "Input" : "Output";

    public string AccessibleName => HasDetailedSchema
        ? $"{DirectionLabel}: {DisplayName} ({DataFamilyLabel}, {SchemaLabel})"
        : $"{DirectionLabel}: {DisplayName} ({DataFamilyLabel})";

    public string ToolTipText => HasDetailedSchema
        ? $"{AccessibleName} [{SchemaBadge}]"
        : AccessibleName;

    private static string GetSchemaBadge(PortDataSchema schema)
    {
        return schema switch
        {
            PortDataSchema.TimeSeries1D => "TS",
            PortDataSchema.FixedRateTimeSeries1D => "FS",
            PortDataSchema.NumericVector1D or PortDataSchema.Spectrum1D or PortDataSchema.NumericMatrix2D => "VEC",
            PortDataSchema.Image2D => "IMG",
            PortDataSchema.JsonEnvelope => "JSON",
            _ => schema.ToString(),
        };
    }
}
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Desktop.ViewModels;

/// <summary>
/// Compact port summary shown in the Node Library. Fast Stream and JSON Message badges differ by shape and letter, not only color.
/// </summary>
public sealed class PalettePortBadgeViewModel
{
    public PalettePortBadgeViewModel(PortDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        DataKind = definition.DataKind;
        Direction = definition.Direction;
        DataSchema = definition.DataSchema;
        SupportedDataSchemas = definition.SupportedDataSchemas ?? [];
        PortDescription = definition.Description;
    }

    public PortDataKind DataKind { get; }

    public PortDirection Direction { get; }

    public PortDataSchema DataSchema { get; }

    public IReadOnlyList<PortDataSchema> SupportedDataSchemas { get; }

    public string? PortDescription { get; }

    public bool IsFastStream => DataKind == PortDataKind.FastStream;

    public bool IsJsonMessage => DataKind == PortDataKind.JsonMessage;

    public string KindLetter => IsFastStream ? "S" : "J";

    public string KindColor => IsFastStream ? PortKindColors.FastStream : PortKindColors.JsonMessage;

    public string SchemaLabel => SupportedDataSchemas.Count > 1
        ? "AUTO"
        : (SupportedDataSchemas.Count == 1 ? SupportedDataSchemas[0] : DataSchema) switch
        {
            PortDataSchema.TimeSeries1D => "TS",
            PortDataSchema.FixedRateTimeSeries1D => "FS",
            PortDataSchema.Spectrum1D => "VEC",
            PortDataSchema.NumericVector1D => "VEC",
            PortDataSchema.NumericMatrix2D => "VEC",
            PortDataSchema.Image2D => "IMG",
            _ => string.Empty,
        };

    public bool HasSchemaLabel => SchemaLabel.Length > 0;

    public string Description
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(PortDescription))
            {
                return PortDescription;
            }

            var kind = IsFastStream ? "Fast Stream" : "JSON Message";
            if (SupportedDataSchemas.Count > 1)
            {
                return Direction == PortDirection.Input
                    ? $"{kind}; accepts {string.Join(", ", SupportedDataSchemas.Select(GetSchemaName))}."
                    : $"{kind}; the connected input selects {string.Join(", ", SupportedDataSchemas.Select(GetSchemaName))}.";
            }

            return HasSchemaLabel ? $"{kind} {SchemaLabel}" : kind;
        }
    }

    internal static IReadOnlyList<PalettePortBadgeViewModel> Create(IReadOnlyList<PortDefinition> ports, PortDirection direction)
    {
        var badges = new List<PalettePortBadgeViewModel>();
        foreach (var port in ports)
        {
            if (port.Direction != direction)
            {
                continue;
            }

            var candidate = new PalettePortBadgeViewModel(port);
            var exists = false;
            foreach (var badge in badges)
            {
                if (badge.DataKind == candidate.DataKind
                    && string.Equals(badge.SchemaLabel, candidate.SchemaLabel, StringComparison.Ordinal))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                badges.Add(candidate);
            }
        }

        return badges;
    }

    private static string GetSchemaName(PortDataSchema schema)
    {
        return schema switch
        {
            PortDataSchema.TimeSeries1D => "TS",
            PortDataSchema.FixedRateTimeSeries1D => "FS",
            PortDataSchema.NumericVector1D => "Vector",
            PortDataSchema.Spectrum1D => "Spectrum",
            PortDataSchema.NumericMatrix2D => "Matrix",
            PortDataSchema.Image2D => "Image",
            PortDataSchema.JsonEnvelope => "JSON Message",
            _ => "unspecified data",
        };
    }
}

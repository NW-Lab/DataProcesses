namespace DataProcesses.Plugin.Abstractions;

public enum PortDirection
{
    Input,
    Output,
}

public enum NodeType
{
    Input = 0,
    BasicProcess = 1,
    Output = 2,
    Debug = 3,
}

/// <summary>
/// Refines the shape or semantic contract within a <see cref="PortDataKind"/> family.
/// </summary>
public enum PortDataSchema
{
    Unspecified = 0,

    /// <summary>
    /// TS: a time series whose timing comes from source timestamps or a nominal sample period,
    /// such as Arduino-style <c>millis,data</c> input. <see cref="FastStreamFrame.SampleRateHertz"/> is optional.
    /// </summary>
    TimeSeries1D = 1,
    Spectrum1D = 2,
    NumericVector1D = 3,
    NumericMatrix2D = 4,
    Image2D = 5,
    JsonEnvelope = 6,

    /// <summary>
    /// FS: a fixed-rate time series, such as 44.1 kHz audio. Every frame must set
    /// <see cref="FastStreamFrame.SampleRateHertz"/>. Not interchangeable with <see cref="TimeSeries1D"/>.
    /// </summary>
    FixedRateTimeSeries1D = 7,
}

/// <summary>
/// Describes one typed input or output port exposed by a Block.
/// </summary>
/// <param name="Id">Stable persistence-facing port identifier.</param>
/// <param name="DisplayName">User-facing port name.</param>
/// <param name="Direction">Whether the port receives or emits data.</param>
/// <param name="DataKind">The data family carried by the port.</param>
/// <param name="IsRequired">Whether an input must be connected for the Block to be valid.</param>
/// <param name="DataSchema">The single detailed schema, or <see cref="PortDataSchema.Unspecified"/>.</param>
/// <param name="SupportedDataSchemas">
/// Optional schemas for a flexible port. For a connected flexible output, every connection must select
/// the same schema. A flexible input accepts only the listed schemas.
/// </param>
/// <param name="Description">Optional user-facing explanation of this port.</param>
public sealed record PortDefinition(
    string Id,
    string DisplayName,
    PortDirection Direction,
    PortDataKind DataKind,
    bool IsRequired = true,
    PortDataSchema DataSchema = PortDataSchema.Unspecified,
    IReadOnlyList<PortDataSchema>? SupportedDataSchemas = null,
    string? Description = null)
{
    /// <summary>Optional input group whose connected ports must resolve to the same schema.</summary>
    public string? InputSchemaGroup { get; init; }

    /// <summary>Maximum incoming connections, or null when unrestricted.</summary>
    public int? MaximumConnections { get; init; }

    /// <summary>
    /// For an output, identifies an input whose connected schema must match this output's schema.
    /// Null preserves the independent port behavior of existing Add-ins.
    /// </summary>
    public string? MatchingInputPortId { get; init; }
}

/// <summary>
/// Stable metadata and port contract for a Block type.
/// </summary>
/// <param name="TypeId">Stable persistence-facing Block identifier.</param>
/// <param name="DisplayName">User-facing Block name.</param>
/// <param name="Category">Compatibility and descriptive category metadata.</param>
/// <param name="Version">Block contract version.</param>
/// <param name="Ports">The Block's input and output port definitions.</param>
/// <param name="NodeType">The Node Library group containing the Block.</param>
/// <param name="Title">Optional short title shown for the Block.</param>
/// <param name="Subtitle">Optional short secondary label.</param>
/// <param name="IconPath">Optional path to the Block icon.</param>
/// <param name="DashboardWidget">Optional default Dashboard widget configuration.</param>
/// <param name="Description">Optional user-facing Block description.</param>
public sealed record NodeDefinition(
    string TypeId,
    string DisplayName,
    string Category,
    string Version,
    IReadOnlyList<PortDefinition> Ports,
    NodeType NodeType = NodeType.BasicProcess,
    string? Title = null,
    string? Subtitle = null,
    string? IconPath = null,
    DashboardWidgetDefinition? DashboardWidget = null,
    string? Description = null);

/// <summary>
/// Default dashboard widget settings for newly placed Block instances.
/// The desktop host may let a user override these values per placed Block.
/// </summary>
/// <param name="IsVisibleByDefault">Whether a dashboard widget is created by default.</param>
/// <param name="GridWidth">Default dashboard widget width in grid cells.</param>
/// <param name="GridHeight">Default dashboard widget height in grid cells.</param>
public sealed record DashboardWidgetDefinition(
    bool IsVisibleByDefault = false,
    int GridWidth = 2,
    int GridHeight = 2);

public interface INode
{
    NodeDefinition Definition { get; }

    ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken);

    ValueTask OnPacketAsync(
        string inputPortId,
        IDataPacket packet,
        CancellationToken cancellationToken);

    ValueTask StartAsync(CancellationToken cancellationToken);

    ValueTask StopAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Optional contract for nodes that need source-connection metadata when receiving a packet.
/// Hosts call this in preference to <see cref="INode.OnPacketAsync"/> when available.
/// </summary>
public interface IConnectionAwareNode : INode
{
    ValueTask OnPacketAsync(
        string inputPortId,
        IDataPacket packet,
        string sourceNodeId,
        string sourcePortId,
        string? connectionTag,
        CancellationToken cancellationToken);
}

public interface INodeContext
{
    string NodeId { get; }

    ValueTask EmitAsync(
        string outputPortId,
        IDataPacket packet,
        CancellationToken cancellationToken);
}

/// <summary>
/// Optional context for retaining node-owned state across steps of one host execution session.
/// </summary>
/// <remarks>
/// State is isolated by node ID and type. The host disposes disposable state when the session ends.
/// Nodes must continue to work when this optional interface is unavailable.
/// </remarks>
public interface IFlowSessionNodeContext : INodeContext
{
    T GetOrCreateSessionState<T>(Func<T> createState) where T : class;
}

/// <summary>Optional context for resolving the schema of a particular incoming connection.</summary>
public interface IInputSchemaAwareNodeContext : INodeContext
{
    PortDataSchema GetResolvedInputSchema(string inputPortId, string sourceNodeId, string sourcePortId);
}

/// <summary>
/// Optional context contract for nodes whose output schema is selected by a connected input port.
/// </summary>
/// <remarks>
/// The host resolves the schema from the output's saved connections. All connections from one flexible output
/// must select one schema; an unconnected output resolves to <see cref="PortDataSchema.Unspecified"/>.
/// </remarks>
public interface IOutputSchemaAwareNodeContext : INodeContext
{
    /// <summary>
    /// Gets the detailed schema selected for one output by its connected input ports.
    /// </summary>
    /// <param name="outputPortId">Stable identifier of the output port.</param>
    /// <returns>The connected schema, or <see cref="PortDataSchema.Unspecified"/> when unconnected.</returns>
    PortDataSchema GetResolvedOutputSchema(string outputPortId);
}

public interface INodeFactory
{
    NodeDefinition Definition { get; }

    INode CreateNode(string nodeId);
}

/// <summary>
/// Optional factory contract for Blocks that need their persisted settings when creating a runtime node.
/// Implementations must validate the JSON they consume and keep unsupported fields compatible unless a
/// future contract version explicitly changes the settings schema.
/// </summary>
public interface IConfiguredNodeFactory : INodeFactory
{
    INode CreateNode(string nodeId, string settingsJson);
}

public interface INodePlugin
{
    string Id { get; }

    string Version { get; }

    IReadOnlyCollection<INodeFactory> NodeFactories { get; }
}
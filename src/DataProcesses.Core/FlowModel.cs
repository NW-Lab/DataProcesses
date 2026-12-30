using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Core;

public sealed record FlowDocument(
    Guid Id,
    string Name,
    IReadOnlyList<NodeInstance> Nodes,
    IReadOnlyList<Connection> Connections,
    int SchemaVersion = 1);

public sealed record NodeInstance(
    string Id,
    string TypeId,
    double X,
    double Y,
    string SettingsJson,
    string? Name = null,
    string? Description = null,
    bool IsEnabled = true,
    bool? ShowOnDashboard = null,
    int? DashboardGridWidth = null,
    int? DashboardGridHeight = null);

public sealed record Connection(
    string SourceNodeId,
    string SourcePortId,
    string TargetNodeId,
    string TargetPortId,
    PortDataKind DataKind,
    string? Tag = null,
    PortDataSchema DataSchema = PortDataSchema.Unspecified);

public sealed record FlowValidationResult(IReadOnlyList<FlowValidationIssue> Issues)
{
    public bool IsValid => Issues.All(static issue => issue.Severity != FlowValidationSeverity.Error);
}

public sealed record FlowValidationIssue(
    FlowValidationSeverity Severity,
    FlowValidationIssueCode Code,
    string Message,
    string? NodeId = null,
    Connection? Connection = null);

public enum FlowValidationSeverity
{
    Warning,
    Error,
}

public enum FlowValidationIssueCode
{
    DuplicateNodeId,
    UnknownNodeType,
    UnknownSourceNode,
    UnknownTargetNode,
    UnknownSourcePort,
    UnknownTargetPort,
    IncompatiblePorts,
    MissingRequiredInput,
    CycleDetected,
}

public static class FlowValidator
{
    public static FlowValidationResult Validate(
        FlowDocument document,
        IEnumerable<NodeDefinition> nodeDefinitions)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(nodeDefinitions);

        var issues = new List<FlowValidationIssue>();
        var definitionsByTypeId = nodeDefinitions.ToDictionary(static definition => definition.TypeId, StringComparer.Ordinal);
        var nodesById = new Dictionary<string, NodeInstance>(StringComparer.Ordinal);
        var duplicateNodeIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var node in document.Nodes)
        {
            if (!nodesById.TryAdd(node.Id, node))
            {
                duplicateNodeIds.Add(node.Id);
            }

            if (!definitionsByTypeId.ContainsKey(node.TypeId))
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.UnknownNodeType,
                    $"Node '{node.Id}' references unknown type '{node.TypeId}'.",
                    node.Id));
            }
        }

        foreach (var duplicateNodeId in duplicateNodeIds)
        {
            issues.Add(new FlowValidationIssue(
                FlowValidationSeverity.Error,
                FlowValidationIssueCode.DuplicateNodeId,
                $"Node id '{duplicateNodeId}' is used more than once.",
                duplicateNodeId));
        }

        var validConnectionEdges = new List<(string SourceNodeId, string TargetNodeId)>();
        var resolvedOutputSchemas = new Dictionary<(string NodeId, string PortId), PortDataSchema>();
        var resolvedInputGroups = new Dictionary<(string NodeId, string Group), PortDataSchema>();
        var inputConnectionCounts = new Dictionary<(string NodeId, string PortId), int>();
        var resolvedInputSchemas = new Dictionary<(string NodeId, string PortId), HashSet<PortDataSchema>>();

        foreach (var connection in document.Connections)
        {
            if (!nodesById.TryGetValue(connection.SourceNodeId, out var sourceNode))
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.UnknownSourceNode,
                    $"Connection references unknown source node '{connection.SourceNodeId}'.",
                    connection.SourceNodeId,
                    connection));
                continue;
            }

            if (!nodesById.TryGetValue(connection.TargetNodeId, out var targetNode))
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.UnknownTargetNode,
                    $"Connection references unknown target node '{connection.TargetNodeId}'.",
                    connection.TargetNodeId,
                    connection));
                continue;
            }

            if (!definitionsByTypeId.TryGetValue(sourceNode.TypeId, out var sourceDefinition)
                || !definitionsByTypeId.TryGetValue(targetNode.TypeId, out var targetDefinition))
            {
                continue;
            }

            var sourcePort = sourceDefinition.Ports.FirstOrDefault(port => string.Equals(port.Id, connection.SourcePortId, StringComparison.Ordinal));
            if (sourcePort is null)
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.UnknownSourcePort,
                    $"Connection references unknown source port '{connection.SourcePortId}' on node '{connection.SourceNodeId}'.",
                    connection.SourceNodeId,
                    connection));
                continue;
            }

            var targetPort = targetDefinition.Ports.FirstOrDefault(port => string.Equals(port.Id, connection.TargetPortId, StringComparison.Ordinal));
            if (targetPort is null)
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.UnknownTargetPort,
                    $"Connection references unknown target port '{connection.TargetPortId}' on node '{connection.TargetNodeId}'.",
                    connection.TargetNodeId,
                    connection));
                continue;
            }

            if (!ConnectionValidator.CanConnect(sourcePort, targetPort)
                || connection.DataKind != sourcePort.DataKind
                || !IsConnectionSchemaCompatible(connection.DataSchema, sourcePort, targetPort))
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.IncompatiblePorts,
                    $"Connection from '{connection.SourceNodeId}.{connection.SourcePortId}' to '{connection.TargetNodeId}.{connection.TargetPortId}' is not compatible.",
                    connection.TargetNodeId,
                    connection));
                continue;
            }

            var inputKey = (connection.TargetNodeId, connection.TargetPortId);
            var inputCount = inputConnectionCounts.GetValueOrDefault(inputKey) + 1;
            if (targetPort.MaximumConnections is int maximum && inputCount > maximum)
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                    $"Input '{connection.TargetNodeId}.{connection.TargetPortId}' accepts at most {maximum} connections.",
                    connection.TargetNodeId, connection));
                continue;
            }

            if (!string.IsNullOrWhiteSpace(targetPort.InputSchemaGroup))
            {
                var schema = sourcePort.SupportedDataSchemas is { Count: > 0 }
                    ? connection.DataSchema : sourcePort.DataSchema;
                var groupKey = (connection.TargetNodeId, targetPort.InputSchemaGroup);
                if (schema == PortDataSchema.Unspecified
                    || (resolvedInputGroups.TryGetValue(groupKey, out var existingInputSchema) && existingInputSchema != schema))
                {
                    issues.Add(new FlowValidationIssue(
                        FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                        $"Input group '{targetPort.InputSchemaGroup}' on node '{connection.TargetNodeId}' must use one schema.",
                        connection.TargetNodeId, connection));
                    continue;
                }

            }

            if (sourcePort.SupportedDataSchemas is { Count: > 0 })
            {
                var outputKey = (connection.SourceNodeId, connection.SourcePortId);
                if (resolvedOutputSchemas.TryGetValue(outputKey, out var existingSchema)
                    && existingSchema != connection.DataSchema)
                {
                    issues.Add(new FlowValidationIssue(
                        FlowValidationSeverity.Error,
                        FlowValidationIssueCode.IncompatiblePorts,
                        $"Output '{connection.SourceNodeId}.{connection.SourcePortId}' cannot fan out to multiple data schemas.",
                        connection.SourceNodeId,
                        connection));
                    continue;
                }

                resolvedOutputSchemas[outputKey] = connection.DataSchema;
            }
            else if (sourcePort.DataSchema != PortDataSchema.Unspecified)
            {
                resolvedOutputSchemas[(connection.SourceNodeId, connection.SourcePortId)] = sourcePort.DataSchema;
            }

            if (!string.IsNullOrWhiteSpace(targetPort.InputSchemaGroup))
            {
                resolvedInputGroups[(connection.TargetNodeId, targetPort.InputSchemaGroup)] =
                    sourcePort.SupportedDataSchemas is { Count: > 0 } ? connection.DataSchema : sourcePort.DataSchema;
            }

            inputConnectionCounts[inputKey] = inputCount;
            if (!resolvedInputSchemas.TryGetValue(inputKey, out var inputSchemas))
            {
                inputSchemas = [];
                resolvedInputSchemas[inputKey] = inputSchemas;
            }
            inputSchemas.Add(sourcePort.SupportedDataSchemas is { Count: > 0 }
                ? connection.DataSchema : sourcePort.DataSchema);
            validConnectionEdges.Add((connection.SourceNodeId, connection.TargetNodeId));
        }

        foreach (var node in document.Nodes)
        {
            if (!definitionsByTypeId.TryGetValue(node.TypeId, out var definition))
            {
                continue;
            }

            foreach (var port in definition.Ports)
            {
                if (port.Direction == PortDirection.Output && port.MatchingInputPortId is { Length: > 0 } inputId
                    && resolvedInputSchemas.TryGetValue((node.Id, inputId), out var inputSchemas)
                    && resolvedOutputSchemas.TryGetValue((node.Id, port.Id), out var outputSchema)
                    && inputSchemas.Any(schema => schema != outputSchema))
                {
                    issues.Add(new FlowValidationIssue(
                        FlowValidationSeverity.Error, FlowValidationIssueCode.IncompatiblePorts,
                        $"Output '{node.Id}.{port.Id}' must use the same schema as input '{inputId}'.", node.Id));
                }
            }
        }

        AddMissingRequiredInputIssues(document, definitionsByTypeId, issues);
        AddCycleIssues(validConnectionEdges, issues);

        return new FlowValidationResult(issues);
    }

    private static bool IsConnectionSchemaCompatible(
        PortDataSchema connectionSchema,
        PortDefinition sourcePort,
        PortDefinition targetPort)
    {
        if (targetPort.SupportedDataSchemas is { Count: > 0 } acceptedSchemas)
        {
            var effectiveSchema = connectionSchema;
            if (sourcePort.SupportedDataSchemas is not { Count: > 0 }
                && (connectionSchema == PortDataSchema.Unspecified
                    || (connectionSchema == PortDataSchema.TimeSeries1D
                        && sourcePort.DataSchema == PortDataSchema.FixedRateTimeSeries1D)))
            {
                effectiveSchema = sourcePort.DataSchema;
            }

            if (effectiveSchema == PortDataSchema.Unspecified
                || !acceptedSchemas.Contains(effectiveSchema))
            {
                return false;
            }

            if (sourcePort.SupportedDataSchemas is { Count: > 0 } offeredSchemas)
            {
                return offeredSchemas.Contains(effectiveSchema);
            }

            return sourcePort.DataSchema == effectiveSchema;
        }

        if (sourcePort.SupportedDataSchemas is { Count: > 0 } supportedSchemas)
        {
            return connectionSchema != PortDataSchema.Unspecified
                && supportedSchemas.Contains(connectionSchema)
                && (targetPort.DataSchema == PortDataSchema.Unspecified
                    || targetPort.DataSchema == connectionSchema);
        }

        if (connectionSchema == PortDataSchema.Unspecified)
        {
            // Backward compatibility with existing flow files.
            return true;
        }

        if (sourcePort.DataSchema == PortDataSchema.Unspecified)
        {
            return true;
        }

        if (connectionSchema == PortDataSchema.TimeSeries1D
            && sourcePort.DataSchema == PortDataSchema.FixedRateTimeSeries1D)
        {
            // Flows saved before ADR 0005 recorded FS source ports as TimeSeries1D.
            return true;
        }

        return connectionSchema == sourcePort.DataSchema
            && (targetPort.DataSchema == PortDataSchema.Unspecified
                || targetPort.DataSchema == connectionSchema);
    }

    private static void AddMissingRequiredInputIssues(
        FlowDocument document,
        IReadOnlyDictionary<string, NodeDefinition> definitionsByTypeId,
        ICollection<FlowValidationIssue> issues)
    {
        foreach (var node in document.Nodes)
        {
            if (!node.IsEnabled)
            {
                continue;
            }

            if (!definitionsByTypeId.TryGetValue(node.TypeId, out var definition))
            {
                continue;
            }

            foreach (var requiredInput in definition.Ports.Where(static port => port.Direction == PortDirection.Input && port.IsRequired))
            {
                var hasConnection = document.Connections.Any(connection =>
                    string.Equals(connection.TargetNodeId, node.Id, StringComparison.Ordinal)
                    && string.Equals(connection.TargetPortId, requiredInput.Id, StringComparison.Ordinal));

                if (!hasConnection)
                {
                    issues.Add(new FlowValidationIssue(
                        FlowValidationSeverity.Error,
                        FlowValidationIssueCode.MissingRequiredInput,
                        $"Node '{node.Id}' has unconnected required input '{requiredInput.Id}'.",
                        node.Id));
                }
            }
        }
    }

    private static void AddCycleIssues(
        IReadOnlyList<(string SourceNodeId, string TargetNodeId)> edges,
        ICollection<FlowValidationIssue> issues)
    {
        var outgoing = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var edge in edges)
        {
            if (!outgoing.TryGetValue(edge.SourceNodeId, out var targets))
            {
                targets = [];
                outgoing.Add(edge.SourceNodeId, targets);
            }

            targets.Add(edge.TargetNodeId);
        }

        var visited = new HashSet<string>(StringComparer.Ordinal);
        var visiting = new HashSet<string>(StringComparer.Ordinal);

        foreach (var nodeId in outgoing.Keys)
        {
            if (HasCycle(nodeId, outgoing, visited, visiting))
            {
                issues.Add(new FlowValidationIssue(
                    FlowValidationSeverity.Error,
                    FlowValidationIssueCode.CycleDetected,
                    "Flow contains a cycle."));
                return;
            }
        }
    }

    private static bool HasCycle(
        string nodeId,
        IReadOnlyDictionary<string, List<string>> outgoing,
        ISet<string> visited,
        ISet<string> visiting)
    {
        if (visited.Contains(nodeId))
        {
            return false;
        }

        if (!visiting.Add(nodeId))
        {
            return true;
        }

        if (outgoing.TryGetValue(nodeId, out var targets))
        {
            foreach (var target in targets)
            {
                if (HasCycle(target, outgoing, visited, visiting))
                {
                    return true;
                }
            }
        }

        visiting.Remove(nodeId);
        visited.Add(nodeId);
        return false;
    }
}

public static class ConnectionValidator
{
    public static bool CanConnect(PortDefinition source, PortDefinition target)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        return source.Direction == PortDirection.Output
            && target.Direction == PortDirection.Input
            && source.DataKind == target.DataKind
            && AreSchemasCompatible(source, target);
    }

    private static bool AreSchemasCompatible(PortDefinition source, PortDefinition target)
    {
        if (target.SupportedDataSchemas is { Count: > 0 } acceptedSchemas)
        {
            if (source.SupportedDataSchemas is { Count: > 0 } offeredSchemas)
            {
                return offeredSchemas.Any(acceptedSchemas.Contains);
            }

            return source.DataSchema != PortDataSchema.Unspecified
                && acceptedSchemas.Contains(source.DataSchema);
        }

        if (source.SupportedDataSchemas is { Count: > 0 } supportedSchemas)
        {
            return target.DataSchema != PortDataSchema.Unspecified
                ? supportedSchemas.Contains(target.DataSchema)
                : supportedSchemas.Count == 1;
        }

        if (source.DataSchema == PortDataSchema.Unspecified
            || target.DataSchema == PortDataSchema.Unspecified)
        {
            // Keep existing flows compatible: unspecified means "family-level only".
            return true;
        }

        return source.DataSchema == target.DataSchema;
    }
}
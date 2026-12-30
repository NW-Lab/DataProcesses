using System.Collections.Concurrent;

using DataProcesses.Core;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Engine;

public sealed class FlowRunner
{
    private readonly IReadOnlyDictionary<string, INodeFactory> factoriesByTypeId;

    public FlowRunner(IEnumerable<INodeFactory> factories)
    {
        ArgumentNullException.ThrowIfNull(factories);

        factoriesByTypeId = factories.ToDictionary(static factory => factory.Definition.TypeId, StringComparer.Ordinal);
    }

    public FlowExecutionState State { get; private set; } = FlowExecutionState.Stopped;

    public ValueTask<FlowRunResult> RunAsync(
        FlowDocument document,
        CancellationToken cancellationToken)
    {
        return RunSingleStepAsync(document, cancellationToken);
    }

    private async ValueTask<FlowRunResult> RunSingleStepAsync(
        FlowDocument document,
        CancellationToken cancellationToken)
    {
        using var session = new FlowExecutionSession();
        return await RunAsync(document, session, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<FlowRunResult> RunAsync(
        FlowDocument document,
        FlowExecutionSession session,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(session);
        session.Bind(document.Id);

        var logs = new ConcurrentQueue<FlowExecutionLogEntry>();
        var outputPackets = new ConcurrentQueue<FlowOutputPacket>();
        State = FlowExecutionState.Validating;
        logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Validating flow."));

        var validationResult = FlowValidator.Validate(
            document,
            factoriesByTypeId.Values.Select(static factory => factory.Definition));

        if (!validationResult.IsValid)
        {
            State = FlowExecutionState.Faulted;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Error, "Flow validation failed."));
            return new FlowRunResult(State, validationResult.Issues, logs.ToArray());
        }

        var orderedNodes = GetTopologicalOrder(document);
        var enabledNodes = orderedNodes.Where(static node => node.IsEnabled).ToArray();
        var runtimeNodes = new Dictionary<string, INode>(StringComparer.Ordinal);
        var initializedNodes = new List<NodeInstance>();

        try
        {
            State = FlowExecutionState.Starting;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Starting flow."));

            foreach (var node in enabledNodes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var factory = factoriesByTypeId[node.TypeId];
                var runtimeNode = factory is IConfiguredNodeFactory configuredFactory
                    ? configuredFactory.CreateNode(node.Id, node.SettingsJson)
                    : factory.CreateNode(node.Id);
                runtimeNodes.Add(node.Id, runtimeNode);
            }

            var inputGates = runtimeNodes.Keys.ToDictionary(static id => id, static _ => new SemaphoreSlim(1, 1), StringComparer.Ordinal);
            var contexts = runtimeNodes.ToDictionary(
                static pair => pair.Key,
                pair => new FlowNodeContext(pair.Key, document.Connections, document.Nodes, factoriesByTypeId, runtimeNodes, inputGates, logs, outputPackets, session),
                StringComparer.Ordinal);

            foreach (var node in enabledNodes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await runtimeNodes[node.Id].InitializeAsync(contexts[node.Id], cancellationToken).ConfigureAwait(false);
                initializedNodes.Add(node);
                logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Initialized node.", node.Id));
            }

            State = FlowExecutionState.Running;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Flow is running."));

            using var runCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var startTasks = enabledNodes.Select(node => Task.Run(async () =>
            {
                try
                {
                    await runtimeNodes[node.Id].StartAsync(runCancellation.Token).ConfigureAwait(false);
                    logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Started node.", node.Id));
                }
                catch
                {
                    await runCancellation.CancelAsync().ConfigureAwait(false);
                    throw;
                }
            }, CancellationToken.None)).ToArray();
            await Task.WhenAll(startTasks).ConfigureAwait(false);

            State = FlowExecutionState.Stopping;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Stopping flow."));

            for (var index = enabledNodes.Length - 1; index >= 0; index--)
            {
                var node = enabledNodes[index];
                await runtimeNodes[node.Id].StopAsync(cancellationToken).ConfigureAwait(false);
                logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Stopped node.", node.Id));
            }

            State = FlowExecutionState.Stopped;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Flow stopped."));
            return new FlowRunResult(State, validationResult.Issues, logs.ToArray())
            {
                OutputPackets = outputPackets.ToArray(),
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            State = FlowExecutionState.Stopping;
            await StopInitializedNodesAsync(initializedNodes, runtimeNodes, logs, CancellationToken.None).ConfigureAwait(false);
            State = FlowExecutionState.Stopped;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Warning, "Flow run was canceled."));
            return new FlowRunResult(State, validationResult.Issues, logs.ToArray())
            {
                OutputPackets = outputPackets.ToArray(),
            };
        }
        catch (Exception exception)
        {
            State = FlowExecutionState.Faulted;
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Error, exception.Message));
            await StopInitializedNodesAsync(initializedNodes, runtimeNodes, logs, CancellationToken.None).ConfigureAwait(false);
            return new FlowRunResult(State, validationResult.Issues, logs.ToArray())
            {
                OutputPackets = outputPackets.ToArray(),
            };
        }
    }

    private static async ValueTask StopInitializedNodesAsync(
        IReadOnlyList<NodeInstance> orderedNodes,
        IReadOnlyDictionary<string, INode> runtimeNodes,
        ConcurrentQueue<FlowExecutionLogEntry> logs,
        CancellationToken cancellationToken)
    {
        for (var index = orderedNodes.Count - 1; index >= 0; index--)
        {
            var node = orderedNodes[index];
            if (!runtimeNodes.TryGetValue(node.Id, out var runtimeNode))
            {
                continue;
            }

            await runtimeNode.StopAsync(cancellationToken).ConfigureAwait(false);
            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, "Stopped node.", node.Id));
        }
    }

    private static IReadOnlyList<NodeInstance> GetTopologicalOrder(FlowDocument document)
    {
        var nodesById = document.Nodes.ToDictionary(static node => node.Id, StringComparer.Ordinal);
        var incomingCounts = document.Nodes.ToDictionary(static node => node.Id, static _ => 0, StringComparer.Ordinal);
        var outgoing = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var connection in document.Connections)
        {
            incomingCounts[connection.TargetNodeId]++;

            if (!outgoing.TryGetValue(connection.SourceNodeId, out var targets))
            {
                targets = [];
                outgoing.Add(connection.SourceNodeId, targets);
            }

            targets.Add(connection.TargetNodeId);
        }

        var ready = new Queue<string>(incomingCounts.Where(static pair => pair.Value == 0).Select(static pair => pair.Key));
        var orderedNodes = new List<NodeInstance>(document.Nodes.Count);

        while (ready.Count > 0)
        {
            var nodeId = ready.Dequeue();
            orderedNodes.Add(nodesById[nodeId]);

            if (!outgoing.TryGetValue(nodeId, out var targets))
            {
                continue;
            }

            foreach (var targetNodeId in targets)
            {
                incomingCounts[targetNodeId]--;
                if (incomingCounts[targetNodeId] == 0)
                {
                    ready.Enqueue(targetNodeId);
                }
            }
        }

        return orderedNodes;
    }

    private static FlowExecutionLogEntry CreateLog(
        FlowExecutionLogLevel level,
        string message,
        string? nodeId = null)
    {
        return new FlowExecutionLogEntry(DateTimeOffset.UtcNow, level, message, nodeId);
    }

    private sealed class FlowNodeContext(
        string nodeId,
        IReadOnlyList<Connection> connections,
        IReadOnlyList<NodeInstance> nodes,
        IReadOnlyDictionary<string, INodeFactory> factories,
        IReadOnlyDictionary<string, INode> runtimeNodes,
        IReadOnlyDictionary<string, SemaphoreSlim> inputGates,
        ConcurrentQueue<FlowExecutionLogEntry> logs,
        ConcurrentQueue<FlowOutputPacket> outputPackets,
        FlowExecutionSession session) : IOutputSchemaAwareNodeContext, IInputSchemaAwareNodeContext, IFlowSessionNodeContext
    {
        public string NodeId { get; } = nodeId;

        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class =>
            session.GetOrCreateState(NodeId, createState);

        public PortDataSchema GetResolvedInputSchema(string inputPortId, string sourceNodeId, string sourcePortId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourceNodeId);
            ArgumentException.ThrowIfNullOrWhiteSpace(sourcePortId);
            Connection? connection = null;
            foreach (var candidate in connections)
            {
                if (candidate.TargetNodeId == NodeId && candidate.TargetPortId == inputPortId
                    && candidate.SourceNodeId == sourceNodeId && candidate.SourcePortId == sourcePortId)
                {
                    connection = candidate;
                    break;
                }
            }

            if (connection is null)
            {
                throw new InvalidOperationException("The specified input connection does not exist.");
            }

            NodeInstance? sourceNode = null;
            foreach (var node in nodes)
            {
                if (node.Id == sourceNodeId)
                {
                    sourceNode = node;
                    break;
                }
            }

            if (sourceNode is null)
            {
                throw new InvalidOperationException("The source node for the input connection does not exist.");
            }

            PortDefinition? sourcePort = null;
            foreach (var port in factories[sourceNode.TypeId].Definition.Ports)
            {
                if (port.Id == sourcePortId)
                {
                    sourcePort = port;
                    break;
                }
            }

            if (sourcePort is null)
            {
                throw new InvalidOperationException("The source port for the input connection does not exist.");
            }
            if (sourcePort.DataSchema == PortDataSchema.FixedRateTimeSeries1D
                && connection.DataSchema is PortDataSchema.Unspecified or PortDataSchema.TimeSeries1D)
            {
                return PortDataSchema.FixedRateTimeSeries1D;
            }

            return connection.DataSchema == PortDataSchema.Unspecified ? sourcePort.DataSchema : connection.DataSchema;
        }

        public PortDataSchema GetResolvedOutputSchema(string outputPortId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(outputPortId);

            var outputConnections = connections
                .Where(connection => string.Equals(connection.SourceNodeId, NodeId, StringComparison.Ordinal)
                    && string.Equals(connection.SourcePortId, outputPortId, StringComparison.Ordinal))
                .ToArray();
            var schemas = outputConnections
                .Select(static connection => connection.DataSchema)
                .Where(static schema => schema != PortDataSchema.Unspecified)
                .Distinct()
                .Take(2)
                .ToArray();

            if (schemas.Length > 1)
            {
                throw new InvalidOperationException(
                    $"Output '{NodeId}.{outputPortId}' is connected using multiple data schemas.");
            }

            if (schemas.Length == 1)
            {
                return schemas[0];
            }

            return outputConnections.Length > 0
                ? runtimeNodes[NodeId].Definition.Ports.Single(port =>
                    port.Direction == PortDirection.Output && port.Id == outputPortId).DataSchema
                : PortDataSchema.Unspecified;
        }

        public async ValueTask EmitAsync(
            string outputPortId,
            IDataPacket packet,
            CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(outputPortId);
            ArgumentNullException.ThrowIfNull(packet);

            logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, $"Emitted packet on '{outputPortId}'.", NodeId));
            outputPackets.Enqueue(new FlowOutputPacket(NodeId, outputPortId, packet));

            foreach (var connection in connections)
            {
                if (!string.Equals(connection.SourceNodeId, NodeId, StringComparison.Ordinal)
                    || !string.Equals(connection.SourcePortId, outputPortId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (runtimeNodes.TryGetValue(connection.TargetNodeId, out var targetNode))
                {
                    var gate = inputGates[connection.TargetNodeId];
                    await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        if (targetNode is IConnectionAwareNode connectionAwareNode)
                        {
                            await connectionAwareNode.OnPacketAsync(
                                connection.TargetPortId,
                                packet,
                                NodeId,
                                outputPortId,
                                connection.Tag,
                                cancellationToken).ConfigureAwait(false);
                        }
                        else
                        {
                            await targetNode.OnPacketAsync(connection.TargetPortId, packet, cancellationToken).ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        gate.Release();
                    }

                    logs.Enqueue(CreateLog(FlowExecutionLogLevel.Information, $"Delivered packet to '{connection.TargetPortId}'.", connection.TargetNodeId));
                }
            }
        }
    }
}
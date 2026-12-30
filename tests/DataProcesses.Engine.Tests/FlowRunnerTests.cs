using DataProcesses.Core;
using DataProcesses.Engine;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Engine.Tests;

public sealed class FlowRunnerTests
{
    [Fact]
    public async Task RunAsync_StartsIndependentNodesConcurrently()
    {
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var definition = new NodeDefinition("wait", "Wait", "Tests", "1", []);
        var runner = new FlowRunner([new TestNodeFactory(definition, id =>
            id == "first"
                ? new CoordinatedNode(definition, firstStarted, secondStarted.Task)
                : new CoordinatedNode(definition, secondStarted, firstStarted.Task))]);
        var flow = new FlowDocument(Guid.NewGuid(), "Parallel",
            [new NodeInstance("first", "wait", 0, 0, "{}"), new NodeInstance("second", "wait", 0, 0, "{}")], []);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var result = await runner.RunAsync(flow, timeout.Token);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.True(firstStarted.Task.IsCompletedSuccessfully);
        Assert.True(secondStarted.Task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task RunAsync_CancelsOtherNodesWhenOneFails()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var definition = new NodeDefinition("failure", "Failure", "Tests", "1", []);
        var runner = new FlowRunner([new TestNodeFactory(definition, id =>
            new FailureNode(definition, id == "fail", entered, canceled))]);
        var flow = new FlowDocument(Guid.NewGuid(), "Failure",
            [new NodeInstance("wait", "failure", 0, 0, "{}"), new NodeInstance("fail", "failure", 0, 0, "{}")], []);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var result = await runner.RunAsync(flow, timeout.Token);

        Assert.Equal(FlowExecutionState.Faulted, result.State);
        Assert.True(canceled.Task.IsCompletedSuccessfully);
        Assert.Contains(result.Logs, log => log.Message.Contains("synthetic failure", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_SerializesConcurrentInputsToOneNode()
    {
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondAttempted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var source = new NodeDefinition("source", "Source", "Tests", "1",
            [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]);
        var sink = new NodeDefinition("sink", "Sink", "Tests", "1",
            [
                new PortDefinition("first", "First", PortDirection.Input, PortDataKind.FastStream),
                new PortDefinition("second", "Second", PortDirection.Input, PortDataKind.FastStream),
            ]);
        var runner = new FlowRunner([
            new TestNodeFactory(source, id => new ConcurrentSourceNode(source, id == "second", firstEntered, secondAttempted)),
            new TestNodeFactory(sink, _ => new ConcurrentSinkNode(sink, firstEntered, secondEntered, release)),
        ]);
        var flow = new FlowDocument(Guid.NewGuid(), "Concurrent inputs",
            [
                new NodeInstance("first", "source", 0, 0, "{}"),
                new NodeInstance("second", "source", 0, 0, "{}"),
                new NodeInstance("sink", "sink", 0, 0, "{}"),
            ],
            [
                new Connection("first", "out", "sink", "first", PortDataKind.FastStream),
                new Connection("second", "out", "sink", "second", PortDataKind.FastStream),
            ]);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var run = runner.RunAsync(flow, timeout.Token).AsTask();
        try
        {
            await secondAttempted.Task.WaitAsync(timeout.Token);
            Assert.False(secondEntered.Task.IsCompleted);
        }
        finally
        {
            release.TrySetResult();
        }

        Assert.Equal(FlowExecutionState.Stopped, (await run).State);
        Assert.True(secondEntered.Task.IsCompletedSuccessfully);
    }

    [Theory]
    [InlineData(true, PortDataSchema.TimeSeries1D)]
    [InlineData(false, PortDataSchema.Unspecified)]
    public async Task RunAsync_ResolvesFixedOutputSchemaForLegacyConnection(bool connected, PortDataSchema expected)
    {
        var resolved = PortDataSchema.Unspecified;
        var source = new NodeDefinition("source", "Source", "Tests", "1",
            [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.TimeSeries1D)]);
        var sink = new NodeDefinition("sink", "Sink", "Tests", "1",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream,
                IsRequired: false, DataSchema: PortDataSchema.TimeSeries1D)]);
        INodeFactory[] factories =
        [
            new TestNodeFactory(source, _ => new SchemaAwareNode(source, value => resolved = value)),
            new TestNodeFactory(sink, _ => new NoOpNode()),
        ];
        var document = new FlowDocument(Guid.NewGuid(), "Test",
            [new NodeInstance("source", source.TypeId, 0, 0, "{}"), new NodeInstance("sink", sink.TypeId, 0, 0, "{}")],
            connected ? [new Connection("source", "out", "sink", "in", PortDataKind.FastStream)] : []);
        var result = await new FlowRunner(factories).RunAsync(document, CancellationToken.None);
        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Equal(expected, resolved);
    }

    [Fact]
    public async Task RunAsync_PreservesSessionStateAcrossStepsAndDisposesIt()
    {
        var definition = new NodeDefinition("stateful", "Stateful", "Tests", "0.1.0", []);
        var runner = new FlowRunner([new TestNodeFactory(definition, _ => new SessionStateNode(definition))]);
        var flow = new FlowDocument(Guid.NewGuid(), "Session", [new NodeInstance("node", definition.TypeId, 0, 0, "{}")], []);
        var session = new FlowExecutionSession();

        Assert.Equal(FlowExecutionState.Stopped, (await runner.RunAsync(flow, session, CancellationToken.None)).State);
        Assert.Equal(FlowExecutionState.Stopped, (await runner.RunAsync(flow, session, CancellationToken.None)).State);
        Assert.True(session.TryGetState<SessionState>("node", out var state));
        Assert.NotNull(state);
        Assert.Equal(2, state.Count);
        Assert.False(state.IsDisposed);

        session.Dispose();

        Assert.True(state.IsDisposed);
        Assert.Throws<ObjectDisposedException>(() => session.TryGetState<SessionState>("node", out _));
    }

    [Fact]
    public async Task RunAsync_RejectsReusingSessionForAnotherFlow()
    {
        var runner = new FlowRunner([]);
        using var session = new FlowExecutionSession();
        var first = new FlowDocument(Guid.NewGuid(), "First", [], []);
        var second = first with { Id = Guid.NewGuid() };

        await runner.RunAsync(first, session, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await runner.RunAsync(second, session, CancellationToken.None));
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(PortDataSchema.NumericVector1D)]
    public async Task RunAsync_ResolvesFlexibleOutputSchemaFromConnectedInput(PortDataSchema schema)
    {
        var resolvedSchema = PortDataSchema.Unspecified;
        var sourceDefinition = new NodeDefinition(
            "flexible-source",
            "Flexible Source",
            "Sources",
            "0.2.0",
            [
                new PortDefinition(
                    "out",
                    "Output",
                    PortDirection.Output,
                    PortDataKind.FastStream,
                    SupportedDataSchemas:
                    [
                        PortDataSchema.TimeSeries1D,
                        PortDataSchema.FixedRateTimeSeries1D,
                        PortDataSchema.NumericVector1D,
                    ]),
            ]);
        var receiverDefinition = new NodeDefinition(
            "schema-receiver",
            "Schema Receiver",
            "Visualization",
            "0.2.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: schema)]);
        INodeFactory[] factories =
        [
            new TestNodeFactory(sourceDefinition, _ => new SchemaAwareNode(sourceDefinition, value => resolvedSchema = value)),
            new TestNodeFactory(receiverDefinition, _ => new NoOpNode()),
        ];
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Flexible output",
            [
                new NodeInstance("source-1", sourceDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("receiver-1", receiverDefinition.TypeId, 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "receiver-1", "in", PortDataKind.FastStream, DataSchema: schema)]);

        var result = await new FlowRunner(factories).RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Empty(result.ValidationIssues);
        Assert.Equal(schema, resolvedSchema);
    }

    [Fact]
    public async Task RunAsync_DeliversPacketsAlongConnections()
    {
        var packet = new TestPacket();
        var receivedPackets = new List<IDataPacket>();
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "source",
                    "Source",
                    "Sources",
                    "0.1.0",
                    [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]),
                nodeId => new SourceNode(nodeId, packet)),
            new TestNodeFactory(
                new NodeDefinition(
                    "sink",
                    "Sink",
                    "Visualization",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]),
                nodeId => new SinkNode(nodeId, receivedPackets)),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Test flow",
            [
                new NodeInstance("source-1", "source", 0, 0, "{}"),
                new NodeInstance("sink-1", "sink", 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream)]);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Empty(result.ValidationIssues);
        Assert.Same(packet, Assert.Single(receivedPackets));
        var outputPacket = Assert.Single(result.OutputPackets);
        Assert.Equal("source-1", outputPacket.NodeId);
        Assert.Equal("out", outputPacket.OutputPortId);
        Assert.Same(packet, outputPacket.Packet);
        Assert.Contains(result.Logs, log => log.NodeId == "sink-1" && log.Message.Contains("Delivered", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_DeliversPacketsToEveryFanOutConnection()
    {
        var packet = new TestPacket();
        var firstReceivedPackets = new List<IDataPacket>();
        var secondReceivedPackets = new List<IDataPacket>();
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "source",
                    "Source",
                    "Sources",
                    "0.1.0",
                    [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]),
                nodeId => new SourceNode(nodeId, packet)),
            new TestNodeFactory(
                new NodeDefinition(
                    "sink",
                    "Sink",
                    "Visualization",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]),
                nodeId => nodeId == "sink-1" ? new SinkNode(nodeId, firstReceivedPackets) : new SinkNode(nodeId, secondReceivedPackets)),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Fan-out flow",
            [
                new NodeInstance("source-1", "source", 0, 0, "{}"),
                new NodeInstance("sink-1", "sink", 100, 0, "{}"),
                new NodeInstance("sink-2", "sink", 100, 120, "{}"),
            ],
            [
                new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream),
                new Connection("source-1", "out", "sink-2", "in", PortDataKind.FastStream),
            ]);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Empty(result.ValidationIssues);
        Assert.Same(packet, Assert.Single(firstReceivedPackets));
        Assert.Same(packet, Assert.Single(secondReceivedPackets));
    }

    [Fact]
    public async Task RunAsync_PassesConnectionMetadataToConnectionAwareNode()
    {
        var packet = new TestPacket();
        var received = new List<(string SourceNodeId, string SourcePortId, string? Tag, IDataPacket Packet)>();
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "source",
                    "Source",
                    "Sources",
                    "0.1.0",
                    [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]),
                nodeId => new SourceNode(nodeId, packet)),
            new TestNodeFactory(
                new NodeDefinition(
                    "sink-aware",
                    "Sink Aware",
                    "Outputs",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]),
                _ => new ConnectionAwareSinkNode(received)),
        };

        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Connection-aware flow",
            [
                new NodeInstance("source-1", "source", 0, 0, "{}"),
                new NodeInstance("sink-1", "sink-aware", 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream, Tag: "SensorA")]);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        var delivery = Assert.Single(received);
        Assert.Equal("source-1", delivery.SourceNodeId);
        Assert.Equal("out", delivery.SourcePortId);
        Assert.Equal("SensorA", delivery.Tag);
        Assert.Same(packet, delivery.Packet);
    }

    [Fact]
    public async Task RunAsync_PassesSettingsJsonToConfiguredFactory()
    {
        var factory = new ConfiguredTestNodeFactory(
            new NodeDefinition(
                "configured",
                "Configured",
                "Sources",
                "0.1.0",
                []));
        var runner = new FlowRunner([factory]);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Configured flow",
            [new NodeInstance("configured-1", "configured", 0, 0, "{\"frequency\":12.5}")],
            []);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Equal("{\"frequency\":12.5}", factory.SettingsJson);
    }

    [Fact]
    public async Task RunAsync_DeliversNumericVectorPacketsAlongConnections()
    {
        var packet = new NumericVectorFrame(
            Name: "fft",
            Values: new double[] { 1, 2, 3, 4 }.AsMemory(),
            SequenceNumber: 3,
            Timestamp: DateTimeOffset.UnixEpoch);
        var receivedPackets = new List<IDataPacket>();
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "source",
                    "Source",
                    "Sources",
                    "0.1.0",
                    [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)]),
                nodeId => new SourceNode(nodeId, packet)),
            new TestNodeFactory(
                new NodeDefinition(
                    "sink",
                    "Sink",
                    "Visualization",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)]),
                nodeId => new SinkNode(nodeId, receivedPackets)),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Vector flow",
            [
                new NodeInstance("source-1", "source", 0, 0, "{}"),
                new NodeInstance("sink-1", "sink", 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.NumericVector1D)]);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Empty(result.ValidationIssues);
        Assert.Same(packet, Assert.Single(receivedPackets));
    }

    [Fact]
    public async Task RunAsync_DeliversImagePacketsAlongConnections()
    {
        var packet = new ImageFrame(
            name: "camera",
            width: 2,
            height: 1,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: new byte[] { 255, 0, 0, 0, 255, 0 }.AsMemory(),
            sequenceNumber: 4,
            timestamp: DateTimeOffset.UnixEpoch);
        var receivedPackets = new List<IDataPacket>();
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "source",
                    "Source",
                    "Sources",
                    "0.1.0",
                    [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)]),
                nodeId => new SourceNode(nodeId, packet)),
            new TestNodeFactory(
                new NodeDefinition(
                    "sink",
                    "Sink",
                    "Visualization",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)]),
                nodeId => new SinkNode(nodeId, receivedPackets)),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Image flow",
            [
                new NodeInstance("source-1", "source", 0, 0, "{}"),
                new NodeInstance("sink-1", "sink", 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D)]);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Empty(result.ValidationIssues);
        Assert.Same(packet, Assert.Single(receivedPackets));
    }

    [Fact]
    public async Task RunAsync_DoesNotCreateOrStartDisabledNodes()
    {
        var createCount = 0;
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "disabled-source",
                    "Disabled Source",
                    "Sources",
                    "0.1.0",
                    []),
                _ =>
                {
                    createCount++;
                    return new NoOpNode();
                }),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Disabled flow",
            [new NodeInstance("source-1", "disabled-source", 0, 0, "{}", IsEnabled: false)],
            []);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Stopped, result.State);
        Assert.Equal(0, createCount);
    }

    [Fact]
    public async Task RunAsync_ReturnsFaulted_WhenValidationFails()
    {
        var factories = new INodeFactory[]
        {
            new TestNodeFactory(
                new NodeDefinition(
                    "sink",
                    "Sink",
                    "Visualization",
                    "0.1.0",
                    [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]),
                nodeId => new SinkNode(nodeId, [])),
        };
        var runner = new FlowRunner(factories);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Invalid flow",
            [new NodeInstance("sink-1", "sink", 0, 0, "{}")],
            []);

        var result = await runner.RunAsync(document, CancellationToken.None);

        Assert.Equal(FlowExecutionState.Faulted, result.State);
        Assert.Contains(result.ValidationIssues, issue => issue.Code == FlowValidationIssueCode.MissingRequiredInput);
    }

    private sealed class CoordinatedNode(NodeDefinition definition, TaskCompletionSource entered, Task other) : INode
    {
        public NodeDefinition Definition => definition;
        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public async ValueTask StartAsync(CancellationToken cancellationToken)
        {
            entered.SetResult();
            await other.WaitAsync(cancellationToken);
        }
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class FailureNode(NodeDefinition definition, bool fail, TaskCompletionSource entered, TaskCompletionSource canceled) : INode
    {
        public NodeDefinition Definition => definition;
        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public async ValueTask StartAsync(CancellationToken cancellationToken)
        {
            if (fail)
            {
                await entered.Task.WaitAsync(cancellationToken);
                throw new InvalidOperationException("synthetic failure");
            }

            entered.SetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            finally
            {
                canceled.SetResult();
            }
        }
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class ConcurrentSourceNode(
        NodeDefinition definition, bool second, TaskCompletionSource firstEntered, TaskCompletionSource attempted) : INode
    {
        private INodeContext? context;
        public NodeDefinition Definition => definition;
        public ValueTask InitializeAsync(INodeContext nodeContext, CancellationToken cancellationToken)
        {
            context = nodeContext;
            return ValueTask.CompletedTask;
        }
        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public async ValueTask StartAsync(CancellationToken cancellationToken)
        {
            if (second) await firstEntered.Task.WaitAsync(cancellationToken);
            var delivery = context!.EmitAsync("out", new TestPacket(), cancellationToken);
            if (second) attempted.SetResult();
            await delivery;
        }
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class ConcurrentSinkNode(
        NodeDefinition definition, TaskCompletionSource firstEntered, TaskCompletionSource secondEntered,
        TaskCompletionSource release) : INode
    {
        public NodeDefinition Definition => definition;
        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            if (inputPortId == "first")
            {
                firstEntered.SetResult();
                await release.Task.WaitAsync(cancellationToken);
            }
            else
            {
                secondEntered.SetResult();
            }
        }
        public ValueTask StartAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class SessionState : IDisposable
    {
        public int Count { get; set; }
        public bool IsDisposed { get; private set; }
        public void Dispose() => IsDisposed = true;
    }

    private sealed class SessionStateNode(NodeDefinition definition) : INode
    {
        private SessionState? state;
        public NodeDefinition Definition => definition;

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            state = ((IFlowSessionNodeContext)context).GetOrCreateSessionState(static () => new SessionState());
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) => ValueTask.CompletedTask;
        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            state!.Count++;
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken) => ValueTask.CompletedTask;
    }

    private sealed class TestPacket : IDataPacket
    {
        public PortDataKind Kind => PortDataKind.FastStream;
    }

    private sealed class TestNodeFactory(NodeDefinition definition, Func<string, INode> createNode) : INodeFactory
    {
        public NodeDefinition Definition { get; } = definition;

        public INode CreateNode(string nodeId)
        {
            return createNode(nodeId);
        }
    }

    private sealed class ConfiguredTestNodeFactory(NodeDefinition definition) : IConfiguredNodeFactory
    {
        public NodeDefinition Definition { get; } = definition;

        public string? SettingsJson { get; private set; }

        public INode CreateNode(string nodeId)
        {
            return new NoOpNode();
        }

        public INode CreateNode(string nodeId, string settingsJson)
        {
            SettingsJson = settingsJson;
            return new NoOpNode();
        }
    }

    private sealed class NoOpNode : INode
    {
        public NodeDefinition Definition { get; } = new(
            "no-op",
            "No-op",
            "Test",
            "0.1.0",
            []);

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SourceNode(string nodeId, IDataPacket packet) : INode
    {
        private INodeContext? context;

        public NodeDefinition Definition { get; } = new(
            "source",
            "Source",
            "Sources",
            "0.1.0",
            [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]);

        public ValueTask InitializeAsync(INodeContext nodeContext, CancellationToken cancellationToken)
        {
            context = nodeContext;
            Assert.Equal(nodeId, nodeContext.NodeId);
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket inputPacket, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            return context!.EmitAsync("out", packet, cancellationToken);
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SchemaAwareNode(NodeDefinition definition, Action<PortDataSchema> captureSchema) : INode
    {
        public NodeDefinition Definition { get; } = definition;

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            captureSchema(Assert.IsAssignableFrom<IOutputSchemaAwareNodeContext>(context)
                .GetResolvedOutputSchema("out"));
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SinkNode(string nodeId, ICollection<IDataPacket> receivedPackets) : INode
    {
        public NodeDefinition Definition { get; } = new(
            "sink",
            "Sink",
            "Visualization",
            "0.1.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]);

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            Assert.Equal(nodeId, context.NodeId);
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            Assert.Equal("in", inputPortId);
            receivedPackets.Add(packet);
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class ConnectionAwareSinkNode(
        ICollection<(string SourceNodeId, string SourcePortId, string? Tag, IDataPacket Packet)> deliveries) : IConnectionAwareNode
    {
        public NodeDefinition Definition { get; } = new(
            "sink-aware",
            "Sink Aware",
            "Test",
            "0.1.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]);

        public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Connection-aware callback should be used.");
        }

        public ValueTask OnPacketAsync(
            string inputPortId,
            IDataPacket packet,
            string sourceNodeId,
            string sourcePortId,
            string? connectionTag,
            CancellationToken cancellationToken)
        {
            Assert.Equal("in", inputPortId);
            deliveries.Add((sourceNodeId, sourcePortId, connectionTag, packet));
            return ValueTask.CompletedTask;
        }

        public ValueTask StartAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask StopAsync(CancellationToken cancellationToken)
        {
            return ValueTask.CompletedTask;
        }
    }
}
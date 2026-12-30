using DataProcesses.Core;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Core.Tests;

public sealed class FlowModelTests
{
    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, PortDataSchema.TimeSeries1D, true)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, true)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.TimeSeries1D, false)]
    public void Validate_MatchedInputOutputMustUseSameSchema(PortDataSchema inputSchema, PortDataSchema outputSchema, bool expected)
    {
        var schemas = new[] { PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D };
        var source = new NodeDefinition("source", "Source", "Test", "1",
            [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream, DataSchema: inputSchema)]);
        var processor = new NodeDefinition("processor", "Processor", "Test", "1",
            [new PortDefinition("in", "In", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: schemas) { MaximumConnections = 1 },
             new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: schemas) { MatchingInputPortId = "in" }]);
        var sink = new NodeDefinition("sink", "Sink", "Test", "1",
            [new PortDefinition("in", "In", PortDirection.Input, PortDataKind.FastStream, DataSchema: outputSchema)]);
        var incoming = new Connection("source", "out", "processor", "in", PortDataKind.FastStream, DataSchema: inputSchema);
        var outgoing = new Connection("processor", "out", "sink", "in", PortDataKind.FastStream, DataSchema: outputSchema);
        var flow = new FlowDocument(Guid.NewGuid(), "Test",
            [new NodeInstance("source", "source", 0, 0, "{}"), new NodeInstance("processor", "processor", 0, 0, "{}"),
             new NodeInstance("sink", "sink", 0, 0, "{}")], [outgoing, incoming]);

        Assert.Equal(expected, FlowValidator.Validate(flow, [source, processor, sink]).IsValid);
        Assert.Equal(expected, FlowValidator.Validate(flow with { Connections = [incoming, outgoing] }, [source, processor, sink]).IsValid);
    }

    [Fact]
    public void Validate_InputSchemaGroupRejectsMixedFormatsAndDuplicateConnections()
    {
        var ts = new NodeDefinition("ts", "TS", "Test", "1",
            [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        var fs = new NodeDefinition("fs", "FS", "Test", "1",
            [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D)]);
        var target = new NodeDefinition("chart", "Chart", "Test", "1",
            [
                new PortDefinition("one", "One", PortDirection.Input, PortDataKind.FastStream, IsRequired: false,
                    SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D])
                    { InputSchemaGroup = "chart", MaximumConnections = 1 },
                new PortDefinition("two", "Two", PortDirection.Input, PortDataKind.FastStream, IsRequired: false,
                    DataSchema: PortDataSchema.TimeSeries1D) { InputSchemaGroup = "chart", MaximumConnections = 1 },
            ]);
        var nodes = new[] { new NodeInstance("ts", "ts", 0, 0, "{}"), new NodeInstance("fs", "fs", 0, 0, "{}"),
            new NodeInstance("chart", "chart", 0, 0, "{}") };
        var first = new Connection("fs", "out", "chart", "one", PortDataKind.FastStream,
            DataSchema: PortDataSchema.FixedRateTimeSeries1D);
        var mixed = new Connection("ts", "out", "chart", "two", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D);
        var flow = new FlowDocument(Guid.NewGuid(), "Chart", nodes, [first, mixed]);
        Assert.False(FlowValidator.Validate(flow, [ts, fs, target]).IsValid);

        var duplicate = flow with { Connections = [mixed, mixed] };
        Assert.False(FlowValidator.Validate(duplicate, [ts, fs, target]).IsValid);
        Assert.True(FlowValidator.Validate(flow with { Connections = [mixed] }, [ts, fs, target]).IsValid);
    }

    [Fact]
    public void Validate_RejectedFanOutDoesNotReserveAnInputSchemaGroup()
    {
        var flexible = new NodeDefinition("flex", "Flexible", "Test", "1",
            [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D])]);
        var source = new NodeDefinition("ts", "TS", "Test", "1",
            [new PortDefinition("out", "Out", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        var target = new NodeDefinition("chart", "Chart", "Test", "1",
            [new PortDefinition("in", "In", PortDirection.Input, PortDataKind.FastStream, IsRequired: false,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D])
                { InputSchemaGroup = "chart" }]);
        var flow = new FlowDocument(Guid.NewGuid(), "Chart",
            [new NodeInstance("flex", "flex", 0, 0, "{}"), new NodeInstance("ts", "ts", 0, 0, "{}"),
                new NodeInstance("first", "chart", 0, 0, "{}"), new NodeInstance("second", "chart", 0, 0, "{}")],
            [new Connection("flex", "out", "first", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
                new Connection("flex", "out", "second", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D),
                new Connection("ts", "out", "second", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);

        var issue = Assert.Single(FlowValidator.Validate(flow, [flexible, source, target]).Issues);
        Assert.Contains("cannot fan out", issue.Message);
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, true)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, true)]
    [InlineData(PortDataSchema.NumericVector1D, true)]
    [InlineData(PortDataSchema.Image2D, false)]
    [InlineData(PortDataSchema.Unspecified, false)]
    public void CanConnect_FlexibleInputAcceptsOnlyDeclaredSchemas(PortDataSchema schema, bool expected)
    {
        var source = new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: schema);
        var target = new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream,
            SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.NumericVector1D]);

        Assert.Equal(expected, ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void Validate_FlexibleInputRejectsUnsupportedSelectedSchema()
    {
        var source = new NodeDefinition("source-flex", "Source", "Test", "1",
            [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.Image2D])]);
        var target = new NodeDefinition("target-flex", "Target", "Test", "1",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream,
                SupportedDataSchemas: [PortDataSchema.TimeSeries1D, PortDataSchema.NumericVector1D])]);
        var connection = new Connection("source", "out", "target", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.Image2D);
        var flow = new FlowDocument(Guid.NewGuid(), "Test",
            [new NodeInstance("source", source.TypeId, 0, 0, "{}"), new NodeInstance("target", target.TypeId, 0, 0, "{}")],
            [connection]);

        Assert.True(ConnectionValidator.CanConnect(source.Ports[0], target.Ports[0]));
        Assert.Contains(FlowValidator.Validate(flow, [source, target]).Issues,
            issue => issue.Code == FlowValidationIssueCode.IncompatiblePorts);
        var validFlow = flow with { Connections = [connection with { DataSchema = PortDataSchema.TimeSeries1D }] };
        Assert.True(FlowValidator.Validate(validFlow, [source, target]).IsValid);
    }

    private static readonly NodeDefinition SourceDefinition = new(
        "source",
        "Source",
        "Sources",
        "0.1.0",
        [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream)]);

    private static readonly NodeDefinition ProcessorDefinition = new(
        "processor",
        "Processor",
        "Processing",
        "0.1.0",
        [
            new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream),
            new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream),
        ]);

    private static readonly NodeDefinition SinkDefinition = new(
        "sink",
        "Sink",
        "Visualization",
        "0.1.0",
        [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream)]);

    private static readonly NodeDefinition OptionalSinkDefinition = new(
        "optional-sink",
        "Optional Sink",
        "Visualization",
        "0.1.0",
        [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, IsRequired: false)]);

    private static readonly IReadOnlyList<NodeDefinition> Definitions =
    [
        SourceDefinition,
        ProcessorDefinition,
        SinkDefinition,
        OptionalSinkDefinition,
    ];

    [Fact]
    public void CanConnect_ReturnsTrue_ForMatchingOutputAndInput()
    {
        var source = new PortDefinition(
            "out",
            "Output",
            PortDirection.Output,
            PortDataKind.FastStream);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.FastStream);

        Assert.True(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_ReturnsFalse_ForDifferentDataKinds()
    {
        var source = new PortDefinition(
            "out",
            "Output",
            PortDirection.Output,
            PortDataKind.FastStream);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.JsonMessage);

        Assert.False(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_ReturnsTrue_WhenEitherSchemaIsUnspecified()
    {
        var source = new PortDefinition(
            "out",
            "Output",
            PortDirection.Output,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.NumericVector1D);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.Unspecified);

        Assert.True(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_ReturnsFalse_ForDifferentSpecifiedSchemas()
    {
        var source = new PortDefinition(
            "out",
            "Output",
            PortDirection.Output,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.Image2D);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.NumericMatrix2D);

        Assert.False(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_ReturnsTrue_ForMatchingSpecifiedSchemas()
    {
        var source = new PortDefinition(
            "out",
            "Output",
            PortDirection.Output,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.Image2D);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.Image2D);

        Assert.True(ConnectionValidator.CanConnect(source, target));
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(PortDataSchema.NumericVector1D)]
    public void CanConnect_UsesTargetSchemaForFlexibleOutput(PortDataSchema targetSchema)
    {
        var source = new PortDefinition(
            "data",
            "Data",
            PortDirection.Output,
            PortDataKind.FastStream,
            DataSchema: PortDataSchema.Unspecified,
            SupportedDataSchemas:
            [
                PortDataSchema.TimeSeries1D,
                PortDataSchema.FixedRateTimeSeries1D,
                PortDataSchema.NumericVector1D,
            ]);
        var target = new PortDefinition(
            "in",
            "Input",
            PortDirection.Input,
            PortDataKind.FastStream,
            DataSchema: targetSchema);

        Assert.True(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_RejectsFlexibleOutputWhenTargetDoesNotSelectASchema()
    {
        var source = new PortDefinition(
            "data",
            "Data",
            PortDirection.Output,
            PortDataKind.FastStream,
            SupportedDataSchemas:
            [
                PortDataSchema.TimeSeries1D,
                PortDataSchema.FixedRateTimeSeries1D,
            ]);
        var target = new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream);

        Assert.False(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void FlowValidator_RejectsMixedSchemaFanoutFromFlexibleOutput()
    {
        var source = new NodeDefinition(
            "flexible-source",
            "Flexible Source",
            "Sources",
            "0.2.0",
            [
                new PortDefinition(
                    "data",
                    "Data",
                    PortDirection.Output,
                    PortDataKind.FastStream,
                    IsRequired: false,
                    SupportedDataSchemas:
                    [
                        PortDataSchema.TimeSeries1D,
                        PortDataSchema.FixedRateTimeSeries1D,
                    ]),
            ]);
        var timeSeriesSink = new NodeDefinition(
            "ts-sink",
            "TS Sink",
            "Outputs",
            "0.1.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D)]);
        var fixedRateSink = new NodeDefinition(
            "fs-sink",
            "FS Sink",
            "Outputs",
            "0.1.0",
            [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D)]);
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Flexible source",
            [
                new NodeInstance("source", source.TypeId, 0, 0, "{}"),
                new NodeInstance("ts", timeSeriesSink.TypeId, 100, 0, "{}"),
                new NodeInstance("fs", fixedRateSink.TypeId, 100, 100, "{}"),
            ],
            [
                new Connection("source", "data", "ts", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.TimeSeries1D),
                new Connection("source", "data", "fs", "in", PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D),
            ]);

        var result = FlowValidator.Validate(document, [source, timeSeriesSink, fixedRateSink]);

        Assert.Contains(result.Issues, issue =>
            issue.Code == FlowValidationIssueCode.IncompatiblePorts
            && issue.Message.Contains("multiple data schemas", StringComparison.Ordinal));
    }

    [Fact]
    public void FastStreamFrame_ReportsChannelAndSampleCounts()
    {
        var frame = new FastStreamFrame(
            StartTimeUnixNanoseconds: 0,
            SamplePeriodNanoseconds: 1_000_000,
            ChannelNames: ["ch1", "ch2"],
            Samples:
            [
                new double[] { 1, 2, 3 }.AsMemory(),
                new double[] { 4, 5, 6 }.AsMemory(),
            ],
            SequenceNumber: 1);

        Assert.Equal(2, frame.ChannelCount);
        Assert.Equal(3, frame.SampleCount);
    }

    [Fact]
    public void NumericVectorFrame_ReportsLength()
    {
        var frame = new NumericVectorFrame(
            Name: "fft-magnitude",
            Values: new double[] { 1, 2, 3, 4 }.AsMemory(),
            SequenceNumber: 7,
            Timestamp: DateTimeOffset.UnixEpoch);

        Assert.Equal(4, frame.Length);
        Assert.Equal(PortDataKind.FastStream, frame.Kind);
    }

    [Fact]
    public void NumericMatrixFrame_Throws_WhenShapeDoesNotMatchBufferLength()
    {
        var values = new double[] { 1, 2, 3 }.AsMemory();

        var exception = Assert.Throws<ArgumentException>(() =>
            new NumericMatrixFrame("matrix", rowCount: 2, columnCount: 2, values, sequenceNumber: 1));

        Assert.Contains("Values length", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ImageFrame_UsesInterleavedHwcBuffer()
    {
        var pixels = new byte[]
        {
            255, 0, 0,
            0, 255, 0,
        }.AsMemory();

        var frame = new ImageFrame(
            name: "preview",
            width: 2,
            height: 1,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: pixels,
            sequenceNumber: 2,
            timestamp: DateTimeOffset.UnixEpoch);

        Assert.Equal(3, frame.ChannelCount);
        Assert.Equal(PortDataKind.FastStream, frame.Kind);
    }

    [Fact]
    public void Validate_ReturnsValid_ForConnectedAcyclicFlow()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Valid flow",
            [
                new NodeInstance("source-1", SourceDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("processor-1", ProcessorDefinition.TypeId, 100, 0, "{}"),
                new NodeInstance("sink-1", SinkDefinition.TypeId, 200, 0, "{}"),
            ],
            [
                new Connection("source-1", "out", "processor-1", "in", PortDataKind.FastStream),
                new Connection("processor-1", "out", "sink-1", "in", PortDataKind.FastStream),
            ]);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.True(result.IsValid);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_ReturnsInvalid_ForMissingRequiredInput()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Missing input",
            [new NodeInstance("sink-1", SinkDefinition.TypeId, 0, 0, "{}")],
            []);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == FlowValidationIssueCode.MissingRequiredInput);
    }

    [Fact]
    public void Validate_AllowsUnconnectedOptionalInput()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Optional input",
            [new NodeInstance("sink-1", OptionalSinkDefinition.TypeId, 0, 0, "{}")],
            []);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_AllowsMissingRequiredInputOnDisabledNode()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Disabled sink",
            [new NodeInstance("sink-1", SinkDefinition.TypeId, 0, 0, "{}", IsEnabled: false)],
            []);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Validate_ReturnsInvalid_ForUnknownPort()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Unknown port",
            [
                new NodeInstance("source-1", SourceDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("sink-1", SinkDefinition.TypeId, 100, 0, "{}"),
            ],
            [new Connection("source-1", "missing", "sink-1", "in", PortDataKind.FastStream)]);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == FlowValidationIssueCode.UnknownSourcePort);
    }

    [Fact]
    public void Validate_ReturnsInvalid_ForCycle()
    {
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Cycle",
            [
                new NodeInstance("processor-1", ProcessorDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("processor-2", ProcessorDefinition.TypeId, 100, 0, "{}"),
            ],
            [
                new Connection("processor-1", "out", "processor-2", "in", PortDataKind.FastStream),
                new Connection("processor-2", "out", "processor-1", "in", PortDataKind.FastStream),
            ]);

        var result = FlowValidator.Validate(document, Definitions);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == FlowValidationIssueCode.CycleDetected);
    }

    [Fact]
    public void Validate_ReturnsInvalid_WhenConnectionSchemaConflictsWithSourcePortSchema()
    {
        var sourceDefinition = SourceDefinition with
        {
            Ports =
            [
                new PortDefinition(
                    "out",
                    "Output",
                    PortDirection.Output,
                    PortDataKind.FastStream,
                    DataSchema: PortDataSchema.NumericVector1D),
            ],
        };

        var sinkDefinition = SinkDefinition with
        {
            Ports =
            [
                new PortDefinition(
                    "in",
                    "Input",
                    PortDirection.Input,
                    PortDataKind.FastStream,
                    DataSchema: PortDataSchema.NumericVector1D),
            ],
        };

        var document = new FlowDocument(
            Guid.NewGuid(),
            "Mismatched connection schema",
            [
                new NodeInstance("source-1", sourceDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("sink-1", sinkDefinition.TypeId, 100, 0, "{}"),
            ],
            [
                new Connection(
                    "source-1",
                    "out",
                    "sink-1",
                    "in",
                    PortDataKind.FastStream,
                    DataSchema: PortDataSchema.Image2D),
            ]);

        var result = FlowValidator.Validate(document, [sourceDefinition, sinkDefinition]);

        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, issue => issue.Code == FlowValidationIssueCode.IncompatiblePorts);
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, PortDataSchema.FixedRateTimeSeries1D)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, PortDataSchema.TimeSeries1D)]
    public void CanConnect_ReturnsFalse_BetweenTsAndFs(PortDataSchema sourceSchema, PortDataSchema targetSchema)
    {
        var source = new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: sourceSchema);
        var target = new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: targetSchema);

        Assert.False(ConnectionValidator.CanConnect(source, target));
    }

    [Fact]
    public void CanConnect_ReturnsTrue_BetweenFsPorts()
    {
        var source = new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D);
        var target = new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D);

        Assert.True(ConnectionValidator.CanConnect(source, target));
    }

    [Theory]
    [InlineData(PortDataSchema.TimeSeries1D, true)]
    [InlineData(PortDataSchema.FixedRateTimeSeries1D, true)]
    [InlineData(PortDataSchema.NumericVector1D, false)]
    public void Validate_AcceptsLegacyTsConnectionSchema_ForFsPorts(PortDataSchema savedConnectionSchema, bool expectedValid)
    {
        var sourceDefinition = SourceDefinition with
        {
            Ports = [new PortDefinition("out", "Output", PortDirection.Output, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D)],
        };
        var sinkDefinition = SinkDefinition with
        {
            Ports = [new PortDefinition("in", "Input", PortDirection.Input, PortDataKind.FastStream, DataSchema: PortDataSchema.FixedRateTimeSeries1D)],
        };
        var document = new FlowDocument(
            Guid.NewGuid(),
            "Saved FS flow",
            [
                new NodeInstance("source-1", sourceDefinition.TypeId, 0, 0, "{}"),
                new NodeInstance("sink-1", sinkDefinition.TypeId, 100, 0, "{}"),
            ],
            [new Connection("source-1", "out", "sink-1", "in", PortDataKind.FastStream, DataSchema: savedConnectionSchema)]);

        var result = FlowValidator.Validate(document, [sourceDefinition, sinkDefinition]);

        Assert.Equal(expectedValid, result.IsValid);
    }
}
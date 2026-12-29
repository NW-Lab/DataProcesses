using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalFS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalImg;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalTS;
using DataProcesses.Nodes.BuiltIn.Blocks.TestSignalVec;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TestSignalOutput;

public sealed class TestSignalOutputNode : INode
{
    private readonly PortDataSchema format;
    private readonly INode node;

    public TestSignalOutputNode(string settingsJson, Func<DateTimeOffset>? getTimestamp = null)
    {
        ArgumentNullException.ThrowIfNull(settingsJson);
        format = TestSignalOutputSettings.GetFormat(settingsJson);
        node = format switch
        {
            PortDataSchema.TimeSeries1D => new TestSignalNode(TestSignalSettings.FromJson(settingsJson), getTimestamp),
            PortDataSchema.FixedRateTimeSeries1D => new TestSignalFSNode(TestSignalFSSettings.FromJson(settingsJson), getTimestamp),
            PortDataSchema.NumericVector1D => new TestSignalVecNode(TestSignalVecSettings.FromJson(settingsJson), getTimestamp),
            PortDataSchema.Image2D => new TestSignalImgNode(TestSignalImgSettings.FromJson(settingsJson), getTimestamp),
            _ => throw new InvalidOperationException($"Unsupported TestSignal Output schema '{format}'."),
        };
    }

    public NodeDefinition Definition => TestSignalOutputBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();
        if (context is IOutputSchemaAwareNodeContext schemaContext)
        {
            var schema = schemaContext.GetResolvedOutputSchema(TestSignalOutputBlock.StreamPortId);
            if (schema != PortDataSchema.Unspecified && schema != format)
            {
                throw new InvalidOperationException("TestSignal Output format does not match the connected schema.");
            }
        }

        return node.InitializeAsync(context, cancellationToken);
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken) =>
        node.OnPacketAsync(inputPortId, packet, cancellationToken);

    public ValueTask StartAsync(CancellationToken cancellationToken) => node.StartAsync(cancellationToken);

    public ValueTask StopAsync(CancellationToken cancellationToken) => node.StopAsync(cancellationToken);
}

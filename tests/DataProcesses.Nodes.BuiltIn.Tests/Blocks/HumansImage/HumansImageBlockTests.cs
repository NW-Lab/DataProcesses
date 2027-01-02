using DataProcesses.Nodes.BuiltIn.Blocks.HumansImage;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Tests.Blocks.HumansImage;

public sealed class HumansImageBlockTests
{
    [Fact]
    public void Definition_UsesImageInputAndCountStreamOutput()
    {
        var ports = HumansImageBlock.Definition.Ports;
        Assert.Equal("Image2FaceCount", HumansImageBlock.Definition.DisplayName);
        Assert.Equal("Image2FaceCount", HumansImageBlock.Definition.Title);
        Assert.Equal("dataprocesses.analysis.humans-image", HumansImageBlock.Definition.TypeId);

        Assert.Collection(
            ports,
            input =>
            {
                Assert.Equal(HumansImageBlock.InputPortId, input.Id);
                Assert.Equal(PortDirection.Input, input.Direction);
                Assert.Equal(PortDataKind.FastStream, input.DataKind);
                Assert.Equal(PortDataSchema.Image2D, input.DataSchema);
            },
            output =>
            {
                Assert.Equal(HumansImageBlock.OutputPortId, output.Id);
                Assert.Equal(PortDirection.Output, output.Direction);
                Assert.Equal(PortDataKind.FastStream, output.DataKind);
                Assert.Equal(PortDataSchema.TimeSeries1D, output.DataSchema);
            });
    }

    [Fact]
    public void Settings_FromJson_ReadsFaceCandidateThresholds()
    {
        var settings = HumansImageSettings.FromJson(
            "{\"minimumFacePixelCount\":9,\"minimumFaceWidthPixels\":3,\"minimumFaceHeightPixels\":3,\"minimumSkinRatio\":0.75}");

        Assert.Equal(9, settings.MinimumFacePixelCount);
        Assert.Equal(3, settings.MinimumFaceWidthPixels);
        Assert.Equal(3, settings.MinimumFaceHeightPixels);
        Assert.Equal(0.75, settings.MinimumSkinRatio);
    }

    [Fact]
    public async Task OnPacketAsync_CountsSeparateFaceColoredRegions()
    {
        var context = new RecordingNodeContext();
        var node = new HumansImageNode(new HumansImageSettings(
            MinimumFacePixelCount: 9,
            MinimumFaceWidthPixels: 3,
            MinimumFaceHeightPixels: 3,
            MinimumSkinRatio: 0.75));
        await node.InitializeAsync(context, CancellationToken.None);

        var image = CreateRgbImageWithFaces(16, 8, [(1, 1, 4, 4), (10, 2, 4, 4)], sequenceNumber: 7);

        await node.OnPacketAsync(HumansImageBlock.InputPortId, image, CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(HumansImageBlock.OutputPortId, context.EmittedPackets[0].OutputPortId);
        Assert.Equal(new[] { "humans-count" }, output.ChannelNames);
        Assert.Equal(7, output.SequenceNumber);
        Assert.Equal(2.0, output.Samples[0].Span[0]);
    }

    [Fact]
    public async Task OnPacketAsync_IgnoresSmallSkinColoredNoise()
    {
        var context = new RecordingNodeContext();
        var node = new HumansImageNode(new HumansImageSettings(MinimumFacePixelCount: 9));
        await node.InitializeAsync(context, CancellationToken.None);

        var image = CreateRgbImageWithFaces(8, 8, [(1, 1, 2, 2)], sequenceNumber: 1);
        await node.OnPacketAsync(HumansImageBlock.InputPortId, image, CancellationToken.None);

        var output = Assert.IsType<FastStreamFrame>(Assert.Single(context.EmittedPackets).Packet);
        Assert.Equal(0.0, output.Samples[0].Span[0]);
    }

    [Fact]
    public async Task OnPacketAsync_EmitsPositivePeriodAcrossRunsOfOneFlowSession()
    {
        var context = new SessionContext();
        var start = DateTimeOffset.UnixEpoch.AddSeconds(10);
        var periods = new List<long>();

        // Continuous capture re-runs the flow, so every frame reaches a new node instance.
        for (var sequence = 0; sequence < 2; sequence++)
        {
            var node = new HumansImageNode();
            await node.InitializeAsync(context, CancellationToken.None);
            var image = new ImageFrame("camera", 2, 1, ImagePixelFormat.Rgb24, new byte[6], sequence,
                start.AddMilliseconds(250 * sequence));
            await node.OnPacketAsync(HumansImageBlock.InputPortId, image, CancellationToken.None);
            periods.Add(Assert.IsType<FastStreamFrame>(context.Packets[^1]).SamplePeriodNanoseconds);
        }

        Assert.Equal(1_000_000_000L / 30, periods[0]);
        Assert.Equal(250_000_000L, periods[1]);
    }

    [Fact]
    public async Task OnPacketAsync_RejectsNonImagePackets()
    {
        var context = new RecordingNodeContext();
        var node = new HumansImageNode();
        await node.InitializeAsync(context, CancellationToken.None);
        var vector = new NumericVectorFrame(
            Name: "values",
            Values: new double[] { 1.0 }.AsMemory(),
            SequenceNumber: 1);

        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await node.OnPacketAsync(HumansImageBlock.InputPortId, vector, CancellationToken.None));
    }

    private sealed class SessionContext : IFlowSessionNodeContext
    {
        private readonly Dictionary<Type, object> states = [];

        public string NodeId => "faces";

        public List<IDataPacket> Packets { get; } = [];

        public T GetOrCreateSessionState<T>(Func<T> createState) where T : class
        {
            if (!states.TryGetValue(typeof(T), out var value))
            {
                value = createState();
                states.Add(typeof(T), value);
            }

            return (T)value;
        }

        public ValueTask EmitAsync(string outputPortId, IDataPacket packet, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Packets.Add(packet);
            return ValueTask.CompletedTask;
        }
    }

    private static ImageFrame CreateRgbImageWithFaces(
        int width,
        int height,
        (int Left, int Top, int Width, int Height)[] faceRegions,
        long sequenceNumber)
    {
        var pixels = new byte[width * height * 3];
        for (var offset = 0; offset < pixels.Length; offset += 3)
        {
            pixels[offset] = 35;
            pixels[offset + 1] = 48;
            pixels[offset + 2] = 68;
        }

        foreach (var face in faceRegions)
        {
            for (var y = face.Top; y < face.Top + face.Height; y++)
            {
                for (var x = face.Left; x < face.Left + face.Width; x++)
                {
                    var offset = ((y * width) + x) * 3;
                    pixels[offset] = 220;
                    pixels[offset + 1] = 170;
                    pixels[offset + 2] = 135;
                }
            }
        }

        return new ImageFrame(
            name: "camera",
            width: width,
            height: height,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: pixels.AsMemory(),
            sequenceNumber: sequenceNumber,
            timestamp: DateTimeOffset.UnixEpoch.AddMilliseconds(sequenceNumber));
    }
}
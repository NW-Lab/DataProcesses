using DataProcesses.Nodes.BuiltIn.Blocks.FftTS;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wavelet;

public sealed class WaveletNode : INode
{
    private const double Scale = 0.7071067811865475244;
    private readonly WaveletSettings settings;
    private INodeContext? context;
    private SessionState? state;

    public WaveletNode(WaveletSettings? settings = null)
    {
        this.settings = settings ?? new WaveletSettings();
        this.settings.Validate();
    }

    public NodeDefinition Definition => WaveletBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        if (context is IOutputSchemaAwareNodeContext outputs
            && ((settings.InputMode == "matrix" && outputs.GetResolvedOutputSchema(WaveletBlock.VectorPortId) == PortDataSchema.NumericVector1D)
                || (settings.InputMode != "matrix" && outputs.GetResolvedOutputSchema(WaveletBlock.MatrixPortId) == PortDataSchema.NumericMatrix2D)))
        {
            throw new InvalidOperationException("Wavelet has an output connection incompatible with the selected mode.");
        }

        this.context = context;
        state = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(() => new SessionState())
            : new SessionState();
        state.Configure(settings);
        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        if (inputPortId != WaveletBlock.InputPortId)
        {
            throw new ArgumentException($"Unknown Wavelet input port '{inputPortId}'.", nameof(inputPortId));
        }

        var target = context ?? throw new InvalidOperationException("Wavelet must be initialized.");
        if (settings.InputMode == "vector" && packet is NumericVectorFrame vector)
        {
            var result = TransformVector(vector.Values.Span, settings.Levels, cancellationToken);
            await target.EmitAsync(WaveletBlock.VectorPortId,
                new NumericVectorFrame("wavelet-haar", result, vector.SequenceNumber, vector.Timestamp), cancellationToken);
            return;
        }

        if (settings.InputMode == "matrix" && packet is NumericMatrixFrame matrix)
        {
            var result = TransformMatrix(matrix, settings.Levels, cancellationToken);
            await target.EmitAsync(WaveletBlock.MatrixPortId, result, cancellationToken);
            return;
        }

        if (settings.InputMode == "fs" && packet is FastStreamFrame fixedRateFrame)
        {
            FftTSNode.ValidateFixedRateFrame(fixedRateFrame);
            var result = TransformVector(fixedRateFrame.Samples[0].Span, settings.Levels, cancellationToken);
            var timestamp = DateTimeOffset.UnixEpoch.AddTicks(fixedRateFrame.StartTimeUnixNanoseconds / 100);
            await target.EmitAsync(WaveletBlock.VectorPortId,
                new NumericVectorFrame("wavelet-haar", result, fixedRateFrame.SequenceNumber, timestamp), cancellationToken);
            return;
        }

        if (settings.InputMode != "wave" || packet is not FastStreamFrame frame)
        {
            throw new ArgumentException("Wavelet packet does not match the selected input mode.", nameof(packet));
        }

        if (!frame.HasValidTiming || frame.ChannelCount == 0 || frame.ChannelNames.Count != frame.ChannelCount)
        {
            throw new ArgumentException("Wavelet Wave requires valid timing and channel names.", nameof(packet));
        }

        for (var channel = 0; channel < frame.ChannelCount; channel++)
        {
            if (frame.Samples[channel].Length != frame.SampleCount)
            {
                throw new ArgumentException("Wavelet Wave channels must have equal lengths.", nameof(packet));
            }
        }

        var firstChannel = frame.ChannelCount > 1 && string.Equals(frame.ChannelNames[0], "millis", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        var wave = state?.Wave ?? throw new InvalidOperationException("Wavelet must be initialized.");
        wave.Prepare(frame, firstChannel);
        for (var index = 0; index < frame.SampleCount; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var blocks = wave.Append(frame, firstChannel, index, cancellationToken);
            if (blocks is null)
            {
                continue;
            }

            foreach (var block in blocks)
            {
                var result = TransformVector(block.Channels[0], settings.Levels, cancellationToken);
                var timestamp = DateTimeOffset.UnixEpoch.AddTicks(block.Start / 100);
                await target.EmitAsync(WaveletBlock.VectorPortId,
                    new NumericVectorFrame("wavelet-haar", result, frame.SequenceNumber, timestamp), cancellationToken);
            }
        }
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    private static double[] TransformVector(ReadOnlySpan<double> input, int levels, CancellationToken cancellationToken)
    {
        if (input.IsEmpty)
        {
            return [];
        }

        var size = PaddedSize(input.Length, levels);
        var result = new double[size];
        for (var i = 0; i < size; i++)
        {
            if ((i & 4095) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var value = input[Math.Min(i, input.Length - 1)];
            if (!double.IsFinite(value))
            {
                throw new ArgumentException("Wavelet values must be finite.");
            }

            result[i] = value;
        }

        var scratch = new double[size];
        for (var length = size; length > size >> levels; length /= 2)
        {
            TransformLine(result, scratch, length, cancellationToken);
        }

        return result;
    }

    private static NumericMatrixFrame TransformMatrix(NumericMatrixFrame input, int levels, CancellationToken cancellationToken)
    {
        if (input.RowCount == 0 || input.ColumnCount == 0)
        {
            return new NumericMatrixFrame("wavelet-haar", input.RowCount, input.ColumnCount, ReadOnlyMemory<double>.Empty,
                input.SequenceNumber, input.Timestamp);
        }

        var rows = PaddedSize(input.RowCount, levels);
        var columns = PaddedSize(input.ColumnCount, levels);
        var values = new double[checked(rows * columns)];
        for (var row = 0; row < rows; row++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            for (var column = 0; column < columns; column++)
            {
                var value = input.ValuesRowMajor.Span[(Math.Min(row, input.RowCount - 1) * input.ColumnCount)
                    + Math.Min(column, input.ColumnCount - 1)];
                if (!double.IsFinite(value))
                {
                    throw new ArgumentException("Wavelet values must be finite.");
                }

                values[(row * columns) + column] = value;
            }
        }

        var line = new double[Math.Max(rows, columns)];
        var scratch = new double[line.Length];
        var height = rows;
        var width = columns;
        for (var level = 0; level < levels; level++)
        {
            for (var row = 0; row < height; row++)
            {
                Array.Copy(values, row * columns, line, 0, width);
                TransformLine(line, scratch, width, cancellationToken);
                Array.Copy(line, 0, values, row * columns, width);
            }

            for (var column = 0; column < width; column++)
            {
                for (var row = 0; row < height; row++)
                {
                    line[row] = values[(row * columns) + column];
                }

                TransformLine(line, scratch, height, cancellationToken);
                for (var row = 0; row < height; row++)
                {
                    values[(row * columns) + column] = line[row];
                }
            }

            height /= 2;
            width /= 2;
        }

        return new NumericMatrixFrame("wavelet-haar", rows, columns, values, input.SequenceNumber, input.Timestamp);
    }

    private static int PaddedSize(int size, int levels)
    {
        var factor = 1 << levels;
        if (size < (factor / 2))
        {
            throw new ArgumentException("Wavelet levels are too high for the input dimensions.");
        }

        return checked((int)(((long)size + factor - 1) / factor * factor));
    }

    private static void TransformLine(double[] values, double[] scratch, int length, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var half = length / 2;
        for (var i = 0; i < half; i++)
        {
            if ((i & 4095) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var first = values[2 * i] * Scale;
            var second = values[(2 * i) + 1] * Scale;
            scratch[i] = first + second;
            scratch[half + i] = first - second;
            if (!double.IsFinite(scratch[i]) || !double.IsFinite(scratch[half + i]))
            {
                throw new ArithmeticException("Wavelet coefficients overflowed.");
            }
        }

        Array.Copy(scratch, values, length);
    }

    private sealed class SessionState
    {
        private WaveletSettings? current;
        public FftTSNode.WaveState Wave { get; private set; } = new();

        public void Configure(WaveletSettings settings)
        {
            if (current != settings)
            {
                Wave = new FftTSNode.WaveState();
                Wave.Configure(settings.WaveSettings);
                current = settings;
            }
        }
    }
}

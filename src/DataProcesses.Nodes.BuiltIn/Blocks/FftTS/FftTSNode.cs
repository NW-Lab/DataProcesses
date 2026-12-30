using System.Numerics;
using DataProcesses.Nodes.BuiltIn.Blocks.FastFourierTransform;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.FftTS;

/// <summary>Transforms timed waves, vectors, or matrices into magnitude spectra.</summary>
public sealed class FftTSNode : INode
{
    private readonly FftTSSettings settings;
    private INodeContext? context;
    private WaveState? state;

    public FftTSNode(FftTSSettings? settings = null)
    {
        this.settings = settings ?? new FftTSSettings();
        this.settings.Validate();
    }

    public NodeDefinition Definition => FftTSBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        if (context is IOutputSchemaAwareNodeContext outputs
            && ((settings.InputMode == "matrix"
                    && (outputs.GetResolvedOutputSchema(FftTSBlock.OutputPortId) == PortDataSchema.NumericVector1D
                        || outputs.GetResolvedOutputSchema(FftTSBlock.SpectrumPortId) == PortDataSchema.Spectrum1D))
                || (settings.InputMode != "matrix"
                    && outputs.GetResolvedOutputSchema(FftTSBlock.MatrixPortId) == PortDataSchema.NumericMatrix2D)
                || (settings.InputMode == "vector"
                    && outputs.GetResolvedOutputSchema(FftTSBlock.SpectrumPortId) == PortDataSchema.Spectrum1D)))
        {
            throw new InvalidOperationException("FFT has an output connection incompatible with the selected mode.");
        }

        state = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(() => new WaveState())
            : new WaveState();
        state.Configure(settings);
        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        if (inputPortId != FftTSBlock.InputPortId)
        {
            throw new ArgumentException($"Unknown FFT input port '{inputPortId}'.", nameof(inputPortId));
        }

        var target = context ?? throw new InvalidOperationException("FFT must be initialized.");
        if (settings.InputMode == "vector" && packet is NumericVectorFrame vector)
        {
            var result = Magnitudes(vector.Values.Span, cancellationToken);
            await target.EmitAsync(FftTSBlock.OutputPortId,
                new NumericVectorFrame("fft-magnitude", result, vector.SequenceNumber, vector.Timestamp), cancellationToken);
            return;
        }

        if (settings.InputMode == "matrix" && packet is NumericMatrixFrame matrix)
        {
            var result = MatrixMagnitudes(matrix, cancellationToken);
            await target.EmitAsync(FftTSBlock.MatrixPortId,
                new NumericMatrixFrame("fft-magnitude", matrix.RowCount, matrix.ColumnCount, result,
                    matrix.SequenceNumber, matrix.Timestamp), cancellationToken);
            return;
        }

        if (settings.InputMode == "fs" && packet is FastStreamFrame fixedRateFrame)
        {
            ValidateFixedRateFrame(fixedRateFrame);
            var magnitudes = new ReadOnlyMemory<double>[fixedRateFrame.ChannelCount];
            for (var channel = 0; channel < magnitudes.Length; channel++)
            {
                magnitudes[channel] = Magnitudes(fixedRateFrame.Samples[channel].Span, cancellationToken);
            }

            var resolution = fixedRateFrame.SampleCount == 0
                ? 0 : (double)fixedRateFrame.SampleRateHertz!.Value / fixedRateFrame.SampleCount;
            var spectrum = new SpectrumFrame(fixedRateFrame.StartTimeUnixNanoseconds,
                fixedRateFrame.SamplePeriodNanoseconds, resolution, fixedRateFrame.ChannelNames, magnitudes,
                fixedRateFrame.SequenceNumber, fixedRateFrame.SampleRateHertz);
            var timestamp = DateTimeOffset.UnixEpoch.AddTicks(fixedRateFrame.StartTimeUnixNanoseconds / 100);
            await target.EmitAsync(FftTSBlock.OutputPortId,
                new NumericVectorFrame("fft-magnitude", magnitudes[0], fixedRateFrame.SequenceNumber, timestamp), cancellationToken);
            await target.EmitAsync(FftTSBlock.SpectrumPortId, spectrum, cancellationToken);
            return;
        }

        if (settings.InputMode != "wave" || packet is not FastStreamFrame frame)
        {
            throw new ArgumentException("FFT packet does not match the selected input mode.", nameof(packet));
        }

        if (!frame.HasValidTiming || frame.ChannelCount == 0 || frame.ChannelNames.Count != frame.ChannelCount)
        {
            throw new ArgumentException("FFT Wave requires valid timing and channel names.", nameof(packet));
        }

        var firstChannel = frame.ChannelCount > 1 && string.Equals(frame.ChannelNames[0], "millis", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
        for (var channel = 0; channel < frame.ChannelCount; channel++)
        {
            if (frame.Samples[channel].Length != frame.SampleCount)
            {
                throw new ArgumentException("FFT Wave channels must have equal lengths.", nameof(packet));
            }
        }

        var wave = state ?? throw new InvalidOperationException("FFT must be initialized.");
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
                var spectra = new ReadOnlyMemory<double>[block.Channels.Length];
                for (var channel = 0; channel < spectra.Length; channel++)
                {
                    spectra[channel] = Magnitudes(block.Channels[channel], cancellationToken);
                }

                var spectrum = new SpectrumFrame(block.Start, block.Period,
                    1_000_000_000.0 / block.Period / settings.SampleCount, wave.Names!, spectra, frame.SequenceNumber);
                var timestampValue = DateTimeOffset.UnixEpoch.AddTicks(block.Start / 100);
                await target.EmitAsync(FftTSBlock.OutputPortId,
                    new NumericVectorFrame("fft-magnitude", spectra[0], frame.SequenceNumber, timestampValue), cancellationToken);
                await target.EmitAsync(FftTSBlock.SpectrumPortId, spectrum, cancellationToken);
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

    internal static void ValidateFixedRateFrame(FastStreamFrame frame)
    {
        if (frame.SampleRateHertz is not > 0 || frame.ChannelCount == 0 || frame.ChannelNames.Count != frame.ChannelCount)
        {
            throw new ArgumentException("FS input requires a positive sample rate and matching, nonempty channel names.");
        }

        for (var channel = 0; channel < frame.ChannelCount; channel++)
        {
            if (frame.Samples[channel].Length != frame.SampleCount)
            {
                throw new ArgumentException("FS input channels must have equal lengths.");
            }
        }
    }

    private static double[] Magnitudes(ReadOnlySpan<double> input, CancellationToken cancellationToken)
    {
        if (input.Length > 0 && (input.Length & (input.Length - 1)) != 0)
        {
            for (var index = 0; index < input.Length; index++)
            {
                if ((index & 4095) == 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                }

                if (!double.IsFinite(input[index]))
                {
                    throw new ArgumentException("FFT values must be finite.");
                }
            }

            var direct = FastFourierTransformNode.CalculateOneSidedMagnitudes(input, cancellationToken);
            foreach (var value in direct)
            {
                if (!double.IsFinite(value))
                {
                    throw new ArithmeticException("FFT magnitude overflowed.");
                }
            }

            return direct;
        }

        var values = new Complex[input.Length];
        for (var index = 0; index < input.Length; index++)
        {
            if (!double.IsFinite(input[index]))
            {
                throw new ArgumentException("FFT values must be finite.");
            }

            values[index] = new Complex(input[index], 0);
        }

        Transform(values, cancellationToken);
        var result = new double[input.Length == 0 ? 0 : (input.Length / 2) + 1];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = values[index].Magnitude / input.Length;
            if (index > 0 && index < input.Length - index)
            {
                result[index] *= 2;
            }

            if (!double.IsFinite(result[index]))
            {
                throw new ArithmeticException("FFT magnitude overflowed.");
            }
        }

        return result;
    }

    private static double[] MatrixMagnitudes(NumericMatrixFrame input, CancellationToken cancellationToken)
    {
        if ((long)input.RowCount * input.ColumnCount != input.ValuesRowMajor.Length)
        {
            throw new ArgumentException("FFT matrix dimensions do not match its values.", nameof(input));
        }

        if (input.RowCount == 0 || input.ColumnCount == 0)
        {
            return [];
        }

        var values = new Complex[input.ValuesRowMajor.Length];
        for (var index = 0; index < values.Length; index++)
        {
            var value = input.ValuesRowMajor.Span[index];
            if (!double.IsFinite(value))
            {
                throw new ArgumentException("FFT values must be finite.");
            }

            values[index] = new Complex(value, 0);
        }

        var row = new Complex[input.ColumnCount];
        for (var r = 0; r < input.RowCount; r++)
        {
            Array.Copy(values, r * input.ColumnCount, row, 0, row.Length);
            Transform(row, cancellationToken);
            Array.Copy(row, 0, values, r * input.ColumnCount, row.Length);
        }

        var column = new Complex[input.RowCount];
        for (var c = 0; c < input.ColumnCount; c++)
        {
            for (var r = 0; r < input.RowCount; r++)
            {
                column[r] = values[(r * input.ColumnCount) + c];
            }

            Transform(column, cancellationToken);
            for (var r = 0; r < input.RowCount; r++)
            {
                values[(r * input.ColumnCount) + c] = column[r];
            }
        }

        var result = new double[values.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = values[index].Magnitude / values.Length;
            if (!double.IsFinite(result[index]))
            {
                throw new ArithmeticException("FFT magnitude overflowed.");
            }
        }

        return result;
    }

    private static void Transform(Complex[] values, CancellationToken cancellationToken)
    {
        var count = values.Length;
        if (count < 2)
        {
            return;
        }

        if ((count & (count - 1)) != 0)
        {
            var input = (Complex[])values.Clone();
            for (var bin = 0; bin < count; bin++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var sum = Complex.Zero;
                for (var index = 0; index < count; index++)
                {
                    sum += input[index] * Complex.FromPolarCoordinates(1, -2 * Math.PI * bin * (double)index / count);
                }

                values[bin] = sum;
            }

            return;
        }

        for (int i = 1, j = 0; i < count; i++)
        {
            var bit = count >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (values[i], values[j]) = (values[j], values[i]);
            }
        }

        for (var length = 2; ; length *= 2)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var step = Complex.FromPolarCoordinates(1, -2 * Math.PI / length);
            for (var offset = 0; offset < count; offset += length)
            {
                var factor = Complex.One;
                for (var index = 0; index < length / 2; index++)
                {
                    var even = values[offset + index];
                    var odd = values[offset + index + length / 2] * factor;
                    values[offset + index] = even + odd;
                    values[offset + index + length / 2] = even - odd;
                    factor *= step;
                }
            }

            if (length == count)
            {
                break;
            }
        }
    }

    internal sealed record WaveBlock(long Start, long Period, double[][] Channels);

    internal sealed class WaveState
    {
        private FftTSSettings? settings;
        private double[][]? channels;
        private double[]? previous;
        private double[]? current;
        private long? previousTimestamp;
        private long? period;
        private long nextTimestamp;
        private long start;
        private int count;
        public string[]? Names { get; private set; }

        public void Configure(FftTSSettings value)
        {
            if (settings == value)
            {
                return;
            }

            settings = value;
            Names = null;
            previousTimestamp = null;
            period = null;
            count = 0;
        }

        public void Prepare(FastStreamFrame frame, int firstChannel)
        {
            if (Names is not null)
            {
                if (Names.Length != frame.ChannelCount - firstChannel)
                {
                    throw new ArgumentException("Wave channels must remain stable during a run.");
                }

                for (var index = 0; index < Names.Length; index++)
                {
                    if (Names[index] != frame.ChannelNames[index + firstChannel])
                    {
                        throw new ArgumentException("Wave channel names must remain stable during a run.");
                    }
                }

                return;
            }

            Names = frame.ChannelNames.Skip(firstChannel).ToArray();
            channels = Names.Select(_ => new double[settings!.SampleCount]).ToArray();
            previous = new double[Names.Length];
            current = new double[Names.Length];
        }

        public List<WaveBlock>? Append(FastStreamFrame frame, int firstChannel, int index, CancellationToken cancellationToken)
        {
            var timestamp = frame.GetSampleTimestampUnixNanoseconds(index);
            for (var channel = 0; channel < current!.Length; channel++)
            {
                current[channel] = frame.Samples[channel + firstChannel].Span[index];
                if (!double.IsFinite(current[channel]))
                {
                    throw new ArgumentException("Wave samples must be finite.");
                }
            }

            List<WaveBlock>? blocks = null;
            if (previousTimestamp is null)
            {
                if (settings!.TimingMode == "resample")
                {
                    period = checked((long)Math.Round(settings.ResampleIntervalMilliseconds * 1_000_000));
                    nextTimestamp = checked(timestamp + period.Value);
                }

                Add(timestamp, current, ref blocks);
            }
            else
            {
                var delta = checked(timestamp - previousTimestamp.Value);
                if (delta <= 0)
                {
                    throw new ArgumentException("Wave timestamps must be strictly increasing.");
                }

                if (settings!.TimingMode == "strict")
                {
                    period ??= delta;
                    if (Math.Abs(delta - period.Value) > 1)
                    {
                        throw new ArgumentException("Wave requires equal sample intervals; select resampling for irregular timing.");
                    }

                    Add(timestamp, current, ref blocks);
                }
                else
                {
                    if (delta / period!.Value > 65_536)
                    {
                        throw new ArgumentException("Wave input gap exceeds the resampling limit.");
                    }

                    while (nextTimestamp <= timestamp)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var fraction = (double)(nextTimestamp - previousTimestamp.Value) / delta;
                        AddInterpolated(nextTimestamp, fraction, ref blocks);
                        nextTimestamp = checked(nextTimestamp + period!.Value);
                    }
                }
            }

            previousTimestamp = timestamp;
            (previous, current) = (current, previous);
            return blocks;
        }

        private void AddInterpolated(long timestamp, double fraction, ref List<WaveBlock>? blocks)
        {
            if (count == 0)
            {
                start = timestamp;
            }

            for (var channel = 0; channel < current!.Length; channel++)
            {
                channels![channel][count] = previous![channel] + ((current[channel] - previous[channel]) * fraction);
            }

            FinishSample(ref blocks);
        }

        private void Add(long timestamp, double[] samples, ref List<WaveBlock>? blocks)
        {
            if (count == 0)
            {
                start = timestamp;
            }

            for (var channel = 0; channel < samples.Length; channel++)
            {
                channels![channel][count] = samples[channel];
            }

            FinishSample(ref blocks);
        }

        private void FinishSample(ref List<WaveBlock>? blocks)
        {
            count++;
            if (count == settings!.SampleCount)
            {
                (blocks ??= []).Add(new WaveBlock(start, period!.Value, channels!));
                channels = Names!.Select(_ => new double[settings.SampleCount]).ToArray();
                count = 0;
            }
        }
    }
}

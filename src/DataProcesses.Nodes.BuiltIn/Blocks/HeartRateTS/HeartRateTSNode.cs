using System.Text.Json;
using DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.HeartRateTS;

/// <summary>
/// Detects local peaks in the first Fast Stream channel and emits a BPM time series.
/// </summary>
public sealed class HeartRateTSNode : INode
{
    private const long MinPeakIntervalNanoseconds = 300_000_000;
    private const long MaxPeakIntervalNanoseconds = 2_000_000_000;
    private const double PeakThresholdFraction = 0.6;
    private const long ReportIntervalNanoseconds = 5_000_000_000;

    private readonly HeartRateTSSettings settings;
    private INodeContext? _context;
    private State state = new();
    private bool usesSession;

    public HeartRateTSNode(HeartRateTSSettings? settings = null)
    {
        this.settings = settings ?? new HeartRateTSSettings();
        if (!Enum.IsDefined(this.settings.OutputMode) || this.settings.OutputMode == HeartRateOutputMode.Waveform)
        {
            throw new ArgumentOutOfRangeException(nameof(settings));
        }
    }

    public NodeDefinition Definition => HeartRateTSBlock.Definition;

    public ValueTask InitializeAsync(
        INodeContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context = context ?? throw new ArgumentNullException(nameof(context));
        if (context is IOutputSchemaAwareNodeContext outputs
            && (settings.OutputMode == HeartRateOutputMode.RateJson
                ? outputs.GetResolvedOutputSchema(HeartRateTSBlock.OutputPortId) == PortDataSchema.TimeSeries1D
                : outputs.GetResolvedOutputSchema(HeartRateTSBlock.JsonOutputPortId) == PortDataSchema.JsonEnvelope))
        {
            throw new InvalidOperationException("Wave2HeartRate has a connection to an inactive output.");
        }

        usesSession = context is IFlowSessionNodeContext;
        state = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(() => new State()) : new State();
        if (state.Settings != settings)
        {
            state.Reset();
            state.Settings = settings;
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(
        string inputPortId,
        IDataPacket packet,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(inputPortId, HeartRateTSBlock.InputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not FastStreamFrame inputFrame)
        {
            throw new ArgumentException("HeartRateTS accepts Fast Stream input only.", nameof(packet));
        }

        if (!inputFrame.HasValidTiming)
        {
            throw new ArgumentException("HeartRateTS requires a positive sample period or sample rate.", nameof(packet));
        }

        if (inputFrame.ChannelCount == 0)
        {
            throw new ArgumentException("HeartRateTS requires at least one Fast Stream channel.", nameof(packet));
        }

        if (inputFrame.ChannelNames.Count != inputFrame.ChannelCount)
        {
            throw new ArgumentException("Fast Stream channel names must match the channel count.", nameof(packet));
        }

        var context = _context
            ?? throw new InvalidOperationException("The node must be initialized before it receives packets.");
        var sampleCount = inputFrame.SampleCount;

        for (var channelIndex = 0; channelIndex < inputFrame.ChannelCount; channelIndex++)
        {
            if (inputFrame.Samples[channelIndex].Length != sampleCount)
            {
                throw new ArgumentException("All Fast Stream channels must have the same sample count.", nameof(packet));
            }
        }

        var sourceSamples = inputFrame.Samples[0].Span;
        var heartRateSamples = settings.OutputMode == HeartRateOutputMode.LegacyStream ? new double[sourceSamples.Length] : null;
        var peakThreshold = heartRateSamples is null ? 0 : CalculatePeakThreshold(sourceSamples);
        List<(long Timestamp, double Rate)>? reports = null;

        for (var sampleIndex = 0; sampleIndex < sourceSamples.Length; sampleIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sample = sourceSamples[sampleIndex];
            var timestamp = inputFrame.GetSampleTimestampUnixNanoseconds(sampleIndex);
            if (heartRateSamples is null && state.LastInputTimestamp is { } previous
                && (timestamp <= previous || unchecked((ulong)timestamp - (ulong)previous) > MaxPeakIntervalNanoseconds))
            {
                state.Reset();
            }

            state.FirstTimestamp ??= timestamp;

            if (double.IsFinite(sample))
            {
                if (heartRateSamples is null)
                {
                    state.Range.Add(timestamp, sample, MaxPeakIntervalNanoseconds);
                    peakThreshold = state.Range.Minimum == state.Range.Maximum ? double.PositiveInfinity
                        : state.Range.Minimum + ((state.Range.Maximum - state.Range.Minimum) * PeakThresholdFraction);
                }

                if (IsPeak(sample, peakThreshold) && TryAcceptPeak(state.PreviousTimestamp, out var heartRateBpm))
                {
                    state.LastRate = heartRateBpm;
                }

                PushSample(sample, timestamp);
                if (heartRateSamples is null && state.LastPeak is { } lastPeak
                    && unchecked((ulong)timestamp - (ulong)lastPeak) > MaxPeakIntervalNanoseconds)
                {
                    state.LastRate = double.NaN;
                }
            }
            else
            {
                if (heartRateSamples is null)
                {
                    state.ResetDetector();
                }
                else
                {
                    ResetWindow();
                }
            }

            state.LastInputTimestamp = timestamp;
            if (heartRateSamples is not null)
            {
                heartRateSamples[sampleIndex] = state.LastRate;
            }
            else if (unchecked((ulong)timestamp - (ulong)(state.LastReport ?? state.FirstTimestamp.Value)) >= ReportIntervalNanoseconds)
            {
                (reports ??= []).Add((timestamp, state.LastRate));
                state.LastReport = timestamp;
            }
        }

        if (heartRateSamples is not null)
        {
            await context.EmitAsync(HeartRateTSBlock.OutputPortId,
                new FastStreamFrame(inputFrame.StartTimeUnixNanoseconds, inputFrame.SamplePeriodNanoseconds,
                    ["heart-rate-bpm"], [heartRateSamples.AsMemory()], inputFrame.SequenceNumber, inputFrame.SampleRateHertz),
                cancellationToken);
        }
        else if (reports is not null)
        {
            foreach (var report in reports)
            {
                if (settings.OutputMode == HeartRateOutputMode.RateJson)
                {
                    var payload = JsonSerializer.SerializeToElement(new
                    {
                        heartRateBpm = double.IsFinite(report.Rate) ? (double?)report.Rate : null,
                    });
                    await context.EmitAsync(HeartRateTSBlock.JsonOutputPortId,
                        new JsonMessage("dataprocesses.wave2heartrate.rate", payload,
                            DateTimeOffset.UnixEpoch.AddTicks(report.Timestamp / 100)), cancellationToken);
                }
                else
                {
                    await context.EmitAsync(HeartRateTSBlock.OutputPortId,
                        new FastStreamFrame(report.Timestamp, ReportIntervalNanoseconds, ["heart-rate-bpm"],
                            [new double[] { report.Rate }], inputFrame.SequenceNumber), cancellationToken);
                }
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
        if (!usesSession)
        {
            state.Reset();
        }
        return ValueTask.CompletedTask;
    }

    private bool IsPeak(double currentSample, double threshold)
    {
        return state.HasPreviousPrevious
            && state.Previous >= threshold
            && state.Previous > state.PreviousPrevious
            && state.Previous >= currentSample;
    }

    private bool TryAcceptPeak(long peakTimestampNanoseconds, out double heartRateBpm)
    {
        heartRateBpm = double.NaN;

        if (state.LastPeak is null)
        {
            state.LastPeak = peakTimestampNanoseconds;
            return false;
        }

        var intervalNanoseconds = peakTimestampNanoseconds - state.LastPeak.Value;
        if (intervalNanoseconds < MinPeakIntervalNanoseconds)
        {
            return false;
        }

        state.LastPeak = peakTimestampNanoseconds;
        if (intervalNanoseconds > MaxPeakIntervalNanoseconds)
        {
            return false;
        }

        heartRateBpm = 60_000_000_000.0 / intervalNanoseconds;
        return true;
    }

    private void PushSample(double sample, long timestampNanoseconds)
    {
        if (state.HasPrevious)
        {
            state.PreviousPrevious = state.Previous;
            state.HasPreviousPrevious = true;
        }

        state.Previous = sample;
        state.PreviousTimestamp = timestampNanoseconds;
        state.HasPrevious = true;
    }

    private void ResetWindow()
    {
        state.HasPrevious = false;
        state.HasPreviousPrevious = false;
    }

    private static double CalculatePeakThreshold(ReadOnlySpan<double> samples)
    {
        var hasFiniteSample = false;
        var minimum = 0.0;
        var maximum = 0.0;

        for (var index = 0; index < samples.Length; index++)
        {
            var sample = samples[index];
            if (!double.IsFinite(sample))
            {
                continue;
            }

            if (!hasFiniteSample)
            {
                minimum = sample;
                maximum = sample;
                hasFiniteSample = true;
                continue;
            }

            minimum = Math.Min(minimum, sample);
            maximum = Math.Max(maximum, sample);
        }

        if (!hasFiniteSample || minimum == maximum)
        {
            return double.PositiveInfinity;
        }

        return minimum + ((maximum - minimum) * PeakThresholdFraction);
    }

    private sealed class State
    {
        public HeartRateTSSettings? Settings { get; set; }
        public Wave2BreathNode.ExtremaWindow Range { get; } = new();
        public bool HasPrevious { get; set; }
        public bool HasPreviousPrevious { get; set; }
        public double Previous { get; set; }
        public double PreviousPrevious { get; set; }
        public long PreviousTimestamp { get; set; }
        public long? LastPeak { get; set; }
        public double LastRate { get; set; } = double.NaN;
        public long? LastInputTimestamp { get; set; }
        public long? FirstTimestamp { get; set; }
        public long? LastReport { get; set; }

        public void ResetDetector()
        {
            Range.Clear();
            HasPrevious = false;
            HasPreviousPrevious = false;
            LastPeak = null;
            LastRate = double.NaN;
        }

        public void Reset()
        {
            ResetDetector();
            LastInputTimestamp = null;
            FirstTimestamp = null;
            LastReport = null;
        }
    }
}
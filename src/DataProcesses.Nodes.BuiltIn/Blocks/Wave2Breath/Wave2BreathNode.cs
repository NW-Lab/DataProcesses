using System.Text.Json;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.Wave2Breath;

/// <summary>Estimates respiration from peaks in the first time-series channel.</summary>
public sealed class Wave2BreathNode : INode
{
    private const long ReportIntervalNanoseconds = 5_000_000_000L;
    private readonly Wave2BreathSettings settings;
    private State state = new();
    private INodeContext? context;
    private bool usesSession;

    public Wave2BreathNode(Wave2BreathSettings? settings = null)
    {
        this.settings = settings ?? Wave2BreathSettings.Default;
        this.settings.Validate();
    }

    public NodeDefinition Definition => Wave2BreathBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        if (context is IOutputSchemaAwareNodeContext outputs
            && (settings.OutputMode == Wave2BreathOutputMode.RateJson
                ? outputs.GetResolvedOutputSchema(Wave2BreathBlock.RateOutputPortId) == PortDataSchema.TimeSeries1D
                : outputs.GetResolvedOutputSchema(Wave2BreathBlock.JsonRateOutputPortId) == PortDataSchema.JsonEnvelope))
        {
            throw new InvalidOperationException("Wave2Breath has a connection to a rate output inactive in the selected mode.");
        }

        this.context = context;
        usesSession = context is IFlowSessionNodeContext;
        state = context is IFlowSessionNodeContext session
            ? session.GetOrCreateSessionState(() => new State())
            : new State();
        if (state.Settings != settings)
        {
            state.Reset();
            state.Settings = settings;
        }

        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        if (inputPortId != Wave2BreathBlock.InputPortId)
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not FastStreamFrame inputFrame)
        {
            throw new ArgumentException("Wave2Breath accepts Fast Stream input only.", nameof(packet));
        }

        ValidateFrame(inputFrame);
        var nodeContext = context ?? throw new InvalidOperationException("The node must be initialized before it receives packets.");
        var sourceSamples = inputFrame.Samples[0].Span;
        var coughThreshold = CalculateCoughThreshold(sourceSamples, settings.CoughSpikeThresholdFraction);
        List<JsonMessage>? anomalyEvents = null;
        List<RateReport>? reports = null;
        var maximumInterval = MillisecondsToNanoseconds(settings.MaximumBreathIntervalMilliseconds);

        for (var index = 0; index < sourceSamples.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var timestamp = inputFrame.GetSampleTimestampUnixNanoseconds(index);
            if (state.LastInputTimestamp is { } previous
                && (timestamp <= previous || ElapsedNanoseconds(timestamp, previous) > (ulong)maximumInterval))
            {
                state.Reset();
            }

            state.FirstTimestamp ??= timestamp;
            var rawSample = sourceSamples[index];
            if (double.IsFinite(rawSample))
            {
                var sample = settings.Method == Wave2BreathDetectionMethod.LedOxygen ? -rawSample : rawSample;
                state.Range.Add(timestamp, sample, maximumInterval);
                var threshold = state.Range.Minimum + ((state.Range.Maximum - state.Range.Minimum) * settings.PeakThresholdFraction);
                if (state.Range.Minimum != state.Range.Maximum && IsBreathPeak(sample, threshold))
                {
                    AcceptBreath(state.PreviousSampleTimestamp);
                }

                if (settings.EmitAnomalyEvents && state.HasPreviousSample
                    && Math.Abs(rawSample - state.PreviousRawSample) >= coughThreshold
                    && (state.LastCoughTimestamp is null
                        || ElapsedNanoseconds(timestamp, state.LastCoughTimestamp.Value)
                            >= (ulong)MillisecondsToNanoseconds(settings.CoughRefractoryMilliseconds)))
                {
                    state.LastCoughTimestamp = timestamp;
                    (anomalyEvents ??= []).Add(CreateCoughEvent(inputFrame, index, timestamp, rawSample - state.PreviousRawSample));
                }

                PushSample(sample, rawSample, timestamp);
                if (state.LastBreathTimestamp is { } lastBreath
                    && ElapsedNanoseconds(timestamp, lastBreath) > (ulong)maximumInterval)
                {
                    state.LastBreathRate = double.NaN;
                }
            }
            else
            {
                state.ResetDetector();
            }

            state.LastInputTimestamp = timestamp;
            var lastReport = state.LastReportTimestamp ?? state.FirstTimestamp.Value;
            if (ElapsedNanoseconds(timestamp, lastReport) >= ReportIntervalNanoseconds)
            {
                (reports ??= []).Add(new RateReport(timestamp, state.LastBreathRate));
                state.LastReportTimestamp = timestamp;
            }
        }

        if (reports is not null)
        {
            foreach (var report in reports)
            {
                if (settings.OutputMode == Wave2BreathOutputMode.RateJson)
                {
                    var payload = JsonSerializer.SerializeToElement(new
                    {
                        breathRateBpm = double.IsFinite(report.Rate) ? (double?)report.Rate : null,
                    });
                    await nodeContext.EmitAsync(Wave2BreathBlock.JsonRateOutputPortId,
                        new JsonMessage("dataprocesses.wave2breath.rate", payload,
                            DateTimeOffset.UnixEpoch.AddTicks(report.Timestamp / 100)), cancellationToken);
                }
                else
                {
                    await nodeContext.EmitAsync(Wave2BreathBlock.RateOutputPortId,
                        new FastStreamFrame(report.Timestamp, ReportIntervalNanoseconds, ["breath-rate-brpm"],
                            [new double[] { report.Rate }.AsMemory()], inputFrame.SequenceNumber), cancellationToken);
                }
            }
        }

        if (anomalyEvents is not null)
        {
            foreach (var anomaly in anomalyEvents)
            {
                await nodeContext.EmitAsync(Wave2BreathBlock.EventOutputPortId, anomaly, cancellationToken);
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

    private bool IsBreathPeak(double current, double threshold) =>
        state.HasPreviousPreviousSample && state.PreviousSample >= threshold
        && state.PreviousSample > state.PreviousPreviousSample && state.PreviousSample >= current;

    private void AcceptBreath(long timestamp)
    {
        if (state.LastBreathTimestamp is not { } last)
        {
            state.LastBreathTimestamp = timestamp;
            return;
        }

        var interval = ElapsedNanoseconds(timestamp, last);
        if (interval < (ulong)MillisecondsToNanoseconds(settings.MinimumBreathIntervalMilliseconds))
        {
            return;
        }

        state.LastBreathTimestamp = timestamp;
        if (interval <= (ulong)MillisecondsToNanoseconds(settings.MaximumBreathIntervalMilliseconds))
        {
            state.LastBreathRate = 60_000_000_000.0 / interval;
        }
        else
        {
            state.LastBreathRate = double.NaN;
        }
    }

    private void PushSample(double sample, double rawSample, long timestamp)
    {
        if (state.HasPreviousSample)
        {
            state.PreviousPreviousSample = state.PreviousSample;
            state.HasPreviousPreviousSample = true;
        }

        state.PreviousSample = sample;
        state.PreviousRawSample = rawSample;
        state.PreviousSampleTimestamp = timestamp;
        state.HasPreviousSample = true;
    }

    private JsonMessage CreateCoughEvent(FastStreamFrame frame, int index, long timestamp, double delta)
    {
        var payload = JsonSerializer.SerializeToElement(new
        {
            eventType = "cough-like-spike",
            method = settings.Method == Wave2BreathDetectionMethod.LedOxygen ? "ledOxygen" : "breathBelt",
            channel = frame.ChannelNames[0],
            sequenceNumber = frame.SequenceNumber,
            sampleIndex = index,
            timestampUnixNanoseconds = timestamp,
            delta,
        });
        return new JsonMessage("dataprocesses.breath-st.anomaly", payload,
            DateTimeOffset.UnixEpoch.AddTicks(timestamp / 100));
    }

    private static void ValidateFrame(FastStreamFrame frame)
    {
        if (!frame.HasValidTiming)
        {
            throw new ArgumentException("Wave2Breath requires a positive sample period or sample rate.", nameof(frame));
        }

        if (frame.ChannelCount == 0)
        {
            throw new ArgumentException("Wave2Breath requires at least one Fast Stream channel.", nameof(frame));
        }

        if (frame.ChannelNames.Count != frame.ChannelCount)
        {
            throw new ArgumentException("Fast Stream channel names must match the channel count.", nameof(frame));
        }

        for (var index = 0; index < frame.ChannelCount; index++)
        {
            if (frame.Samples[index].Length != frame.SampleCount)
            {
                throw new ArgumentException("All Fast Stream channels must have the same sample count.", nameof(frame));
            }
        }
    }

    private static double CalculateCoughThreshold(ReadOnlySpan<double> samples, double fraction)
    {
        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;
        foreach (var sample in samples)
        {
            if (double.IsFinite(sample))
            {
                minimum = Math.Min(minimum, sample);
                maximum = Math.Max(maximum, sample);
            }
        }

        return minimum >= maximum ? double.PositiveInfinity : (maximum - minimum) * fraction;
    }

    private static long MillisecondsToNanoseconds(double milliseconds) => (long)(milliseconds * 1_000_000.0);
    private static ulong ElapsedNanoseconds(long later, long earlier) => unchecked((ulong)later - (ulong)earlier);
    private readonly record struct RateReport(long Timestamp, double Rate);
    private readonly record struct Sample(long Timestamp, double Value);

    private sealed class State
    {
        public Wave2BreathSettings? Settings { get; set; }
        public ExtremaWindow Range { get; } = new();
        public bool HasPreviousSample { get; set; }
        public bool HasPreviousPreviousSample { get; set; }
        public double PreviousSample { get; set; }
        public double PreviousPreviousSample { get; set; }
        public double PreviousRawSample { get; set; }
        public long PreviousSampleTimestamp { get; set; }
        public long? LastInputTimestamp { get; set; }
        public long? FirstTimestamp { get; set; }
        public long? LastReportTimestamp { get; set; }
        public long? LastBreathTimestamp { get; set; }
        public long? LastCoughTimestamp { get; set; }
        public double LastBreathRate { get; set; } = double.NaN;

        public void ResetDetector()
        {
            Range.Clear();
            HasPreviousSample = false;
            HasPreviousPreviousSample = false;
            LastBreathTimestamp = null;
            LastCoughTimestamp = null;
            LastBreathRate = double.NaN;
        }

        public void Reset()
        {
            ResetDetector();
            LastInputTimestamp = null;
            FirstTimestamp = null;
            LastReportTimestamp = null;
        }
    }

    internal sealed class ExtremaWindow
    {
        private readonly MonotonicQueue minimum = new(isMinimum: true);
        private readonly MonotonicQueue maximum = new(isMinimum: false);
        public double Minimum => minimum.First.Value;
        public double Maximum => maximum.First.Value;

        public void Add(long timestamp, double value, long duration)
        {
            var oldest = timestamp < long.MinValue + duration ? long.MinValue : timestamp - duration;
            minimum.Add(new Sample(timestamp, value), oldest);
            maximum.Add(new Sample(timestamp, value), oldest);
        }

        public void Clear()
        {
            minimum.Clear();
            maximum.Clear();
        }
    }

    private sealed class MonotonicQueue(bool isMinimum)
    {
        private Sample[] items = new Sample[64];
        private int head;
        private int count;
        public Sample First => items[head];

        public void Add(Sample sample, long oldest)
        {
            while (count > 0 && First.Timestamp < oldest)
            {
                head = (head + 1) % items.Length;
                count--;
            }

            while (count > 0)
            {
                var last = items[(head + count - 1) % items.Length];
                if (isMinimum ? last.Value < sample.Value : last.Value > sample.Value)
                {
                    break;
                }

                count--;
            }

            if (count == items.Length)
            {
                var expanded = new Sample[checked(items.Length * 2)];
                for (var index = 0; index < count; index++)
                {
                    expanded[index] = items[(head + index) % items.Length];
                }

                items = expanded;
                head = 0;
            }

            items[(head + count) % items.Length] = sample;
            count++;
        }

        public void Clear()
        {
            head = 0;
            count = 0;
        }
    }
}

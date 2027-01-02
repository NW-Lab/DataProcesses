using System.Globalization;
using System.Text;
using System.Text.Json;

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.TextOutput;

internal sealed class TextOutputProcessor(TextOutputSettings settings, bool writeFile)
{
    private TextOutputSessionState? state;
    private IInputSchemaAwareNodeContext? schemaContext;
    private bool ownsState;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        settings.Validate();
        schemaContext = context as IInputSchemaAwareNodeContext;
        if (context is IFlowSessionNodeContext sessionContext)
        {
            state = sessionContext.GetOrCreateSessionState(() => new TextOutputSessionState(settings, writeFile));
        }
        else
        {
            state = new TextOutputSessionState(settings, writeFile);
            ownsState = true;
        }

        state.ApplyInspectorSettings(settings);
        return ValueTask.CompletedTask;
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
        => OnPacketAsync(inputPortId, packet, string.Empty, string.Empty, cancellationToken);

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, string sourceNodeId, string sourcePortId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();
        var current = state ?? throw new InvalidOperationException("The node must be initialized before receiving packets.");

        if (inputPortId == TextOutputBlock.InputPortId && schemaContext is not null
            && !string.IsNullOrEmpty(sourceNodeId) && !string.IsNullOrEmpty(sourcePortId))
        {
            var schema = schemaContext.GetResolvedInputSchema(inputPortId, sourceNodeId, sourcePortId);
            if (schema == PortDataSchema.FixedRateTimeSeries1D
                && packet is not FastStreamFrame { SampleRateHertz: > 0 })
            {
                throw new ArgumentException("Fixed-rate Text Output input requires a positive sample rate.", nameof(packet));
            }

            if ((schema == PortDataSchema.TimeSeries1D && packet is not FastStreamFrame)
                || (schema == PortDataSchema.NumericVector1D && packet is not NumericVectorFrame))
            {
                throw new ArgumentException("The packet does not match the connected Text Output schema.", nameof(packet));
            }
        }

        return inputPortId switch
        {
            TextOutputBlock.InputPortId => current.WriteAsync(packet, sourceNodeId, sourcePortId, cancellationToken),
            TextOutputBlock.PayloadInputPortId when packet is JsonMessage message => current.ApplyPayloadAsync(message.Payload, cancellationToken),
            TextOutputBlock.PayloadInputPortId => throw new ArgumentException("Payload input requires a JSON Message.", nameof(packet)),
            _ => throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId)),
        };
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (state is null)
        {
            throw new InvalidOperationException("The node must be initialized before starting.");
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (ownsState)
        {
            state?.Dispose();
            state = null;
            ownsState = false;
        }

        return ValueTask.CompletedTask;
    }
}

/// <summary>Session-scoped diagnostic output state, shared across repeated execution steps.</summary>
public sealed class TextOutputSessionState : IDisposable
{
    private const int MaximumPreviewValues = 1024;
    private const int MaximumPreviewSamplesPerChannel = 512;
    private const int MaximumPendingSnapshots = 64;
    private const int MaximumPendingValues = 131_072;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Queue<TextOutputDashboardSnapshot> snapshots = new();
    private readonly bool writeFile;
    private readonly TimeProvider timeProvider;
    private TextOutputSettings inspectorSettings;
    private TextOutputSettings settings;
    private long startedAt;
    private long frameCount;
    private bool active;
    private bool firstFileFrame;
    private TextOutputDashboardSnapshot? dashboardSnapshot;
    private long revision;
    private int pendingValues;

    public TextOutputSessionState(TextOutputSettings settings, bool writeFile, TimeProvider? timeProvider = null)
    {
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        settings.Validate();
        inspectorSettings = settings;
        this.writeFile = writeFile;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        if (settings.StartOnFlowStart)
        {
            Start();
        }
    }

    public string LatestText
    {
        get
        {
            var snapshot = DashboardSnapshot;
            if (snapshot is null)
            {
                return string.Empty;
            }

            var text = FormatPreview(snapshot.Packet);
            return snapshot.IsTruncated ? text + Environment.NewLine + "..." : text;
        }
    }

    public TextOutputDashboardSnapshot? DashboardSnapshot => Volatile.Read(ref dashboardSnapshot);

    public IReadOnlyList<TextOutputDashboardSnapshot> GetSnapshotsAfter(long previousRevision)
    {
        gate.Wait();
        try
        {
            return snapshots.Where(snapshot => snapshot.Revision > previousRevision).ToArray();
        }
        finally
        {
            gate.Release();
        }
    }

    internal void ApplyInspectorSettings(TextOutputSettings updated)
    {
        gate.Wait();
        try
        {
            if (updated == inspectorSettings)
            {
                return;
            }

            var merged = settings with
            {
                StartOnFlowStart = updated.StartOnFlowStart != inspectorSettings.StartOnFlowStart
                    ? updated.StartOnFlowStart : settings.StartOnFlowStart,
                MaxFrames = updated.MaxFrames != inspectorSettings.MaxFrames ? updated.MaxFrames : settings.MaxFrames,
                DurationSeconds = updated.DurationSeconds != inspectorSettings.DurationSeconds
                    ? updated.DurationSeconds : settings.DurationSeconds,
                FilePath = updated.FilePath != inspectorSettings.FilePath ? updated.FilePath : settings.FilePath,
                WriteMode = updated.WriteMode != inspectorSettings.WriteMode ? updated.WriteMode : settings.WriteMode,
            };
            ApplySettings(merged);
            inspectorSettings = updated;
        }
        finally
        {
            gate.Release();
        }
    }

    internal async ValueTask ApplyPayloadAsync(JsonElement payload, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var updated = settings.ApplyPayload(payload);
            string? command = null;
            if (payload.TryGetProperty("command", out var value))
            {
                if (value.ValueKind != JsonValueKind.String)
                {
                    throw new ArgumentException("command must be Start or Stop.", nameof(payload));
                }

                command = value.GetString();
                if (!string.Equals(command, "Start", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(command, "Stop", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException("command must be Start or Stop.", nameof(payload));
                }
            }

            var stopping = string.Equals(command, "Stop", StringComparison.OrdinalIgnoreCase);
            if (stopping)
            {
                active = false;
            }

            ApplySettings(updated);
            if (string.Equals(command, "Start", StringComparison.OrdinalIgnoreCase))
            {
                Start();
            }
        }
        finally
        {
            gate.Release();
        }
    }

    internal async ValueTask WriteAsync(IDataPacket packet, string sourceNodeId, string sourcePortId, CancellationToken cancellationToken)
    {
        if (packet is not (FastStreamFrame or NumericVectorFrame))
        {
            throw new ArgumentException("Text Output accepts time-series or numeric-vector frames.", nameof(packet));
        }

        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!active || HasReachedTimeLimit() || (settings.MaxFrames > 0 && frameCount >= settings.MaxFrames))
            {
                active = false;
                return;
            }

            if (writeFile)
            {
                await WriteFileAsync(packet, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var snapshot = new TextOutputDashboardSnapshot(
                    ++revision, CopyPreviewPacket(packet), sourceNodeId, sourcePortId, IsPreviewTruncated(packet),
                    GetLatestSamples(packet));
                snapshots.Enqueue(snapshot);
                pendingValues += CountValues(snapshot.Packet);
                while (snapshots.Count > 1
                    && (snapshots.Count > MaximumPendingSnapshots || pendingValues > MaximumPendingValues))
                {
                    pendingValues -= CountValues(snapshots.Dequeue().Packet);
                }

                Volatile.Write(ref dashboardSnapshot, snapshot);
            }

            frameCount++;
            if (settings.MaxFrames > 0 && frameCount >= settings.MaxFrames)
            {
                active = false;
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();

    private void ApplySettings(TextOutputSettings updated)
    {
        updated.Validate();
        if (writeFile && active
            && (updated.FilePath != settings.FilePath || updated.WriteMode != settings.WriteMode))
        {
            throw new InvalidOperationException("Stop TextFileOutput before changing filePath or writeMode.");
        }

        settings = updated;
    }

    private void Start()
    {
        startedAt = timeProvider.GetTimestamp();
        frameCount = 0;
        firstFileFrame = true;
        active = true;
    }

    private bool HasReachedTimeLimit() => settings.DurationSeconds > 0
        && timeProvider.GetElapsedTime(startedAt).TotalSeconds >= settings.DurationSeconds;

    private async ValueTask WriteFileAsync(IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settings.FilePath);
        var directory = Path.GetDirectoryName(Path.GetFullPath(settings.FilePath));
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        var mode = firstFileFrame && settings.WriteMode == "New" ? FileMode.Create : FileMode.Append;
        await using var stream = new FileStream(settings.FilePath, mode, FileAccess.Write, FileShare.Read, 4096, useAsync: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        await writer.WriteLineAsync(Describe(packet).AsMemory(), cancellationToken).ConfigureAwait(false);
        if (packet is NumericVectorFrame vector)
        {
            await WriteValuesAsync(writer, vector.Values, cancellationToken).ConfigureAwait(false);
        }
        else if (packet is FastStreamFrame frame)
        {
            for (var channel = 0; channel < frame.ChannelCount; channel++)
            {
                var name = channel < frame.ChannelNames.Count ? frame.ChannelNames[channel] : $"channel-{channel}";
                await writer.WriteLineAsync(name.AsMemory(), cancellationToken).ConfigureAwait(false);
                await WriteValuesAsync(writer, frame.Samples[channel], cancellationToken).ConfigureAwait(false);
            }
        }

        await writer.FlushAsync(cancellationToken).ConfigureAwait(false);
        firstFileFrame = false;
    }

    private static async ValueTask WriteValuesAsync(StreamWriter writer, ReadOnlyMemory<double> values, CancellationToken cancellationToken)
    {
        for (var index = 0; index < values.Length; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var value = values.Span[index].ToString("G17", CultureInfo.InvariantCulture);
            await writer.WriteLineAsync(value.AsMemory(), cancellationToken).ConfigureAwait(false);
        }
    }

    private static string FormatPreview(IDataPacket packet)
    {
        var builder = new StringBuilder(Describe(packet));
        if (packet is NumericVectorFrame vector)
        {
            AppendValues(builder, vector.Values.Span, MaximumPreviewValues);
        }
        else if (packet is FastStreamFrame frame)
        {
            var remaining = MaximumPreviewValues;
            for (var channel = 0; channel < frame.ChannelCount && remaining > 0; channel++)
            {
                builder.AppendLine().Append(channel < frame.ChannelNames.Count ? frame.ChannelNames[channel] : $"channel-{channel}");
                AppendValues(builder, frame.Samples[channel].Span, remaining);
                remaining -= Math.Min(remaining, frame.Samples[channel].Length);
            }
        }

        return builder.ToString();
    }

    private static void AppendValues(StringBuilder builder, ReadOnlySpan<double> values, int limit)
    {
        var count = Math.Min(values.Length, limit);
        for (var index = 0; index < count; index++)
        {
            builder.AppendLine().Append(values[index].ToString("G17", CultureInfo.InvariantCulture));
        }

        if (count < values.Length)
        {
            builder.AppendLine().Append("...");
        }
    }

    private static string Describe(IDataPacket packet) => packet switch
    {
        NumericVectorFrame vector => $"Vector: {vector.Name}; sequence={vector.SequenceNumber}; timestamp={vector.Timestamp:O}; length={vector.Length}",
        FastStreamFrame frame => $"Time series: sequence={frame.SequenceNumber}; start_ns={frame.StartTimeUnixNanoseconds}; period_ns={frame.SamplePeriodNanoseconds}; rate_hz={frame.SampleRateHertz}; channels={frame.ChannelCount}; samples={frame.SampleCount}",
        _ => throw new ArgumentException("Unsupported frame.", nameof(packet)),
    };

    private static IDataPacket CopyPreviewPacket(IDataPacket packet)
    {
        if (packet is NumericVectorFrame vector)
        {
            var start = Math.Max(0, vector.Length - MaximumPreviewValues);
            return vector with { Values = vector.Values[start..].ToArray() };
        }

        var frame = (FastStreamFrame)packet;
        var samples = new ReadOnlyMemory<double>[frame.ChannelCount];
        var remaining = MaximumPendingValues;
        for (var index = 0; index < samples.Length; index++)
        {
            var count = Math.Min(remaining, Math.Min(frame.Samples[index].Length, MaximumPreviewSamplesPerChannel));
            samples[index] = frame.Samples[index][..count].ToArray();
            remaining -= count;
        }

        return frame with { ChannelNames = frame.ChannelNames.ToArray(), Samples = samples };
    }

    private static double[] GetLatestSamples(IDataPacket packet)
    {
        if (packet is not FastStreamFrame frame)
        {
            return [];
        }

        var latest = new double[frame.ChannelCount];
        for (var index = 0; index < latest.Length; index++)
        {
            var samples = frame.Samples[index].Span;
            latest[index] = samples.Length == 0 ? double.NaN : samples[^1];
        }

        return latest;
    }

    private static bool IsPreviewTruncated(IDataPacket packet)
    {
        if (packet is NumericVectorFrame vector)
        {
            return vector.Length > MaximumPreviewValues;
        }

        if (packet is FastStreamFrame frame)
        {
            long total = 0;
            for (var index = 0; index < frame.ChannelCount; index++)
            {
                if (frame.Samples[index].Length > MaximumPreviewSamplesPerChannel)
                {
                    return true;
                }

                total += frame.Samples[index].Length;
                if (total > MaximumPendingValues)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int CountValues(IDataPacket packet)
    {
        if (packet is NumericVectorFrame vector)
        {
            return vector.Length;
        }

        var frame = (FastStreamFrame)packet;
        var count = 0;
        foreach (var channel in frame.Samples)
        {
            count = checked(count + channel.Length);
        }

        return count;
    }
}

/// <param name="LatestSamples">
/// The last sample of each time-series channel in the received frame, or NaN for an empty channel. The preview
/// packet may be truncated, so this holds the current values. It is empty for vectors.
/// </param>
public sealed record TextOutputDashboardSnapshot(
    long Revision, IDataPacket Packet, string SourceNodeId, string SourcePortId, bool IsTruncated,
    IReadOnlyList<double> LatestSamples);

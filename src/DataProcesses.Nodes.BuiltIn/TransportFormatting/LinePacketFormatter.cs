using System.Globalization;
using System.Text;
using System.Text.Json;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.TransportFormatting;

internal sealed class LinePacketFormatter(bool includeTime)
{
    private long? firstTimestamp;

    internal string FormatSamples(FastStreamFrame frame, CancellationToken token)
    {
        if (!frame.HasValidTiming || frame.Samples.Any(channel => channel.Length != frame.SampleCount))
        {
            throw new ArgumentException("Output requires equal-length channels and valid sample timing.", nameof(frame));
        }

        if (frame.SampleCount == 0) return string.Empty;
        var origin = firstTimestamp ?? frame.StartTimeUnixNanoseconds;
        var text = new StringBuilder();
        for (var sample = 0; sample < frame.SampleCount; sample++)
        {
            token.ThrowIfCancellationRequested();
            if (includeTime)
            {
                var elapsed = ((decimal)frame.GetSampleTimestampUnixNanoseconds(sample) - origin) / 1_000_000m;
                text.Append(elapsed.ToString(CultureInfo.InvariantCulture)).Append(',');
            }

            for (var channel = 0; channel < frame.ChannelCount; channel++)
            {
                if (channel > 0) text.Append(',');
                var value = frame.Samples[channel].Span[sample];
                if (!double.IsFinite(value))
                {
                    throw new ArgumentException("Output cannot send non-finite numeric values.", nameof(frame));
                }
                text.Append(value.ToString("R", CultureInfo.InvariantCulture));
            }
            text.Append('\n');
        }
        firstTimestamp ??= origin;
        return text.ToString();
    }

    internal static string FormatVector(NumericVectorFrame vector) => WriteJson(writer =>
    {
        writer.WriteStartArray();
        foreach (var value in vector.Values.Span) writer.WriteNumberValue(value);
        writer.WriteEndArray();
    });

    internal static string FormatMatrix(NumericMatrixFrame matrix) => WriteJson(writer =>
    {
        writer.WriteStartArray();
        var values = matrix.ValuesRowMajor.Span;
        for (var row = 0; row < matrix.RowCount; row++)
        {
            writer.WriteStartArray();
            for (var column = 0; column < matrix.ColumnCount; column++)
                writer.WriteNumberValue(values[(row * matrix.ColumnCount) + column]);
            writer.WriteEndArray();
        }
        writer.WriteEndArray();
    });

    internal static string FormatMessage(JsonMessage message) => WriteJson(writer =>
    {
        writer.WriteStartObject();
        writer.WriteString("topic", message.Topic);
        writer.WritePropertyName("payload");
        message.Payload.WriteTo(writer);
        writer.WriteString("timestamp", message.Timestamp);
        if (message.CorrelationId is not null) writer.WriteString("correlationId", message.CorrelationId);
        writer.WriteEndObject();
    });

    private static string WriteJson(Action<Utf8JsonWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) write(writer);
        return Encoding.UTF8.GetString(stream.GetBuffer(), 0, checked((int)stream.Length)) + "\n";
    }
}

using System.Text.Json;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;

public sealed record MqttBrokerSettings(int Port = 1883, bool LocalOnly = false)
{
    public static MqttBrokerSettings Default { get; } = new();

    public static MqttBrokerSettings FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (string.IsNullOrWhiteSpace(json))
        {
            return Default;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new ArgumentException("MqttBroker settings must be a JSON object.", nameof(json));
        }

        var result = JsonSerializer.Deserialize<MqttBrokerSettings>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new ArgumentException("MqttBroker settings cannot be null.", nameof(json));
        result.Validate();
        return result;
    }

    public void Validate()
    {
        if (Port is < 1 or > 65535)
        {
            throw new ArgumentOutOfRangeException(nameof(Port), "MQTT broker port must be between 1 and 65535.");
        }
    }
}

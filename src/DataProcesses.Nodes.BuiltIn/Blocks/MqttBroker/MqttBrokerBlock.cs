using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MqttBroker;

public static class MqttBrokerBlock
{
    public const string TypeId = "dataprocesses.communication.mqtt-broker";
    public const string OutputPortId = "messages";

    public static NodeDefinition Definition { get; } = new(
        TypeId, "MqttBroker", "Communication", "0.1.0",
        [
            new PortDefinition(OutputPortId, "Messages", PortDirection.Output, PortDataKind.JsonMessage,
                IsRequired: false, DataSchema: PortDataSchema.JsonEnvelope,
                Description: "Received MQTT topic and debug payload including client ID, content, encoding, QoS and retain flag."),
        ],
        NodeType: NodeType.Input, Title: "MqttBroker", Subtitle: "Test MQTT broker",
        IconPath: "Blocks/Trigger/icon.png",
        Description: "Runs an unauthenticated test MQTT broker and emits received messages for debugging.");
}

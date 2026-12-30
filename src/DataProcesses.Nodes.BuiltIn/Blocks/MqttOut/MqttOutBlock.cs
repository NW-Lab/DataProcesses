using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MqttOut;

public static class MqttOutBlock
{
    public const string TypeId = "dataprocesses.output.mqtt-out";
    public const string InputPortId = "message";
    public const string IconPath = "Blocks/PayloadOutput/icon.png";

    public static readonly NodeDefinition Definition = new(
        TypeId: TypeId,
        DisplayName: "MqttOut",
        Category: "Output",
        Version: "0.1.0",
        Ports:
        [
            new PortDefinition(
                InputPortId,
                "JSON Message",
                PortDirection.Input,
                PortDataKind.JsonMessage,
                DataSchema: PortDataSchema.JsonEnvelope,
                Description: "JSON Message whose payload is published with the configured or message topic."),
        ],
        NodeType: NodeType.Output,
        Title: "MqttOut",
        Subtitle: "MQTT JSON output",
        IconPath: IconPath,
        Description: "Publishes JSON Message payloads to an MQTT broker.");
}
# MqttIn and MqttOut

MqttIn subscribes to an MQTT topic filter and emits JSON Messages containing the
received JSON payload, broker topic, and local receive timestamp. MqttOut publishes
the input JSON Message's payload; its topic can be configured or taken from the
message. QoS and TLS are configured in the Inspector, and MqttOut supports retain.
Passwords are currently stored in project settings as plain text.

The former default `MQTT_In` and `MQTT_Out` names migrate to `MqttIn` and `MqttOut`;
custom names, type IDs, port IDs, and settings are preserved.
See the [MqttIn reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/MqttIn/README.md)
and [MqttOut reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/MqttOut/README.md).

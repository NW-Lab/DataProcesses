# MqttBroker

Runs an MQTT broker for testing and emits each received publication as a JSON Message for debugging.

| Port | Direction | Family | Schema |
|---|---|---|---|
| `messages` | Output | JSON Message | Envelope with original MQTT topic and debug metadata |

`port` defaults to 1883 and `localOnly` defaults to false. When enabled, local-only binds loopback addresses. The debug payload contains `clientId`, `content`, `encoding` (`utf8` or `base64`), `qos` and `retain`. Connect the output to Payload Output for Dashboard text.

This is an unauthenticated, unencrypted test broker. Use only on trusted networks; do not expose it to the internet. Stopping the Flow stops the broker. See the [user guide](../../../../docs/mqtt-broker.md).

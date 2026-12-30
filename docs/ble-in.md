# BleIn

BleIn receives BLE GATT notifications and outputs typed Fast Stream data. Select the device, service UUID and notify characteristic UUID in the Inspector. Connecting a compatible receiver selects TS, FS or Numeric Vector for the output; different output schemas cannot be used simultaneously.

- TS receives UTF-8 CSV rows `millis,data1,...`, with 1–16 configured channels. `millis` is relative device time.
- Numeric Vector receives UTF-8 CSV rows `millis,x,y,z`.
- FS receives CSV or headerless binary. Set the sample rate and channel count; for binary also set the numeric type and byte order. The sample rate describes the received data and does not configure the device.

CSV is used only at the device boundary. Stopping unsubscribes from notifications; transport, parsing and timeout errors are reported. Physical BLE access currently requires Windows. See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/BleInput/README.md) for defaults and limits.

The former default name `BLE Input` is migrated to `BleIn`; custom names, type and port identifiers, settings and connections are preserved.

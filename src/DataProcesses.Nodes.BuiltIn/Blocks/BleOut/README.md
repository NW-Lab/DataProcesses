# BleOut

Writes TS/FS CSV rows, Vector/Matrix JSON arrays, and complete JSON Message envelopes as UTF-8 lines to a BLE UART-style writable GATT characteristic.

| Port | Direction | Family | Schema |
|---|---|---|---|
| `data` | Input | Fast Stream | TS, FS, Numeric Vector or Numeric Matrix |
| `message` | Input | JSON Message | JSON envelope |

Select a device, service UUID and write characteristic UUID. Defaults are the Nordic UART service and RX characteristic. `timeMode` selects milliseconds relative to the first sample or no time column; `inputSchema` selects the schema of a flexible source. Empty frames produce no output; images and non-finite numbers are rejected.

The node sends sequential writes of at most 20 bytes, preferring write-with-response and falling back to write-without-response if necessary. The device must reassemble the byte stream and newline-delimited records. A failed or canceled write can leave a partial record; no retry is attempted. This node is not suitable for arbitrary characteristics where each write is a complete binary command. BLE connectivity currently requires Windows. Separate BleIn/BleNotify nodes can select the same device, but concurrent use depends on the device and Windows BLE stack.

See the [user guide](../../../../docs/ble-out.md).

# SerialIn

Reads serial CSV rows and emits typed TS or Vector data through `stream`. Select the
output format in the Inspector. The `dataprocesses.input.serial-st` type ID is retained.

| Setting | Default | Description |
|---|---|---|
| `outputFormat` | `TS` | `TS` or `Vector` |
| `comPortName` | `COM3` | Serial port name |
| `baudRate` | `115200` | Positive baud rate |
| `channelCount` | `2` | TS channels, 1–16; unused in Vector mode |

TS reads `millis,data1,...` and emits one multi-channel `FastStreamFrame` per row.
Vector reads `millis,x,y,z` and emits a three-element `NumericVectorFrame`.
The first relative `millis` is anchored to the reception time. Timestamps may not
decrease, and all values must be finite. Blank lines are ignored; malformed rows fail.
Cancellation closes the serial port.

Old Serial Input TS flows retain their type and port IDs. Old Serial Input Vector
flows migrate to `outputFormat: Vector` and port `stream` when loaded.
Existing default `Serial Input` node and Dashboard widget titles migrate to `SerialIn`;
custom names remain unchanged.

# SerialOut

Writes TS, FS, Vector, Matrix and JSON Message data to a serial device as UTF-8 lines. It shares a connection with SerialIn or other SerialOut nodes using the same port and baud rate; mismatched baud rates fail.

| Port | Direction | Family | Schema |
|---|---|---|---|
| `data` | Input | Fast Stream | TS, FS, Numeric Vector or Numeric Matrix |
| `message` | Input | JSON Message | JSON envelope |

Inspector settings are `comPortName` (default `COM3`), `baudRate` (115200), `timeMode` (`relative` or `none`), and `inputSchema` for selecting a flexible source. TS/FS produce one CSV row per sample, with optional milliseconds relative to the first sample. Vector and Matrix produce JSON arrays; JSON Message produces its whole envelope. Images and non-finite numeric values are rejected. The connection is released after the last user stops.

See the [user guide](../../../../docs/serial-output.md).

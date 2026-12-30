# TestSignal

Generates synthetic TS, fixed-rate FS, Vector, or Image data, selected in the Inspector. Each format keeps its own settings. The existing per-format implementations perform generation.

| Port | Direction | Data | Description |
| --- | --- | --- | --- |
| `payload-in` | Input | JSON Message | TS settings; Vector and Image report supplied settings as status but do not change generation. FS does not accept Payload. |
| `stream` | Output | Fast Stream | The selected TS, FS, numeric vector, or image schema. Connections must match the selected format. |
| `payload-out` | Output | JSON Message | Status and optional Payload pass-through for TS, Vector, and Image; no output for FS. |

Previous FS, Vector, and Image type IDs and their stream schemas are migrated when a project is loaded. The TS type ID remains unchanged. See [the user guide](../../../../docs/test-signal-output.md) for settings, timing, and Payload details.

Existing default `TestSignal Output` node and Dashboard widget titles migrate to `TestSignal`; custom names are preserved. Ports and settings remain unchanged.

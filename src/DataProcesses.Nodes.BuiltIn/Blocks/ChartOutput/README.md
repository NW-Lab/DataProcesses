# ChartOutput

Charts TS series or one multi-channel FS stream on the Dashboard. See
[ChartOutput user guide](../../../../docs/chart-output.md) for connections,
selection, limits, and migration.

| Port | Family | Schema |
|---|---|---|
| `stream-1` | Fast Stream | TS or FS |
| `stream-2` ... `stream-16` | Fast Stream | TS |

Inputs are optional, accept one connection each, and must all use the same
schema. FS is accepted only at `stream-1`. There are no output ports.

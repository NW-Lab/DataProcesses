# TextOut Block

Displays the current value of TS, FS or Vector frames on the Dashboard. The Desktop-only
`displayMode` setting (Inspector Debug mode) switches to a bounded log of received frames.
Snapshots carry the last sample of each time-series channel because the preview packet may be truncated.

The `input`
Fast Stream port accepts the three named schemas; the optional `payload-in`
JSON Message port controls `command` (`Start` / `Stop`), `maxFrames`, and
`durationSeconds`. Start resets both counters, and zero means unlimited.
Inspector auto-start defaults to enabled. The node has no output ports.

See [TextOut / TextFileOut](../../../../docs/text-output-nodes.md) for
Inspector settings, Payload examples, timing, limits and compatibility.

# TextOutput Block

Displays a bounded Dashboard preview of TS, FS or Vector frames. The `input`
Fast Stream port accepts the three named schemas; the optional `payload-in`
JSON Message port controls `command` (`Start` / `Stop`), `maxFrames`, and
`durationSeconds`. Start resets both counters, and zero means unlimited.
Inspector auto-start defaults to enabled. The node has no output ports.

See [TextOutput / TextFileOutput](../../../../docs/text-output-nodes.md) for
Inspector settings, Payload examples, timing, limits and compatibility.

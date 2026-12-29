# TextFileOutput Block

Writes complete TS, FS or Vector frames as diagnostic UTF-8 text. The `input`
Fast Stream port accepts those schemas; optional `payload-in` accepts `command`
(`Start` / `Stop`), `maxFrames`, `durationSeconds`, `filePath`, and `writeMode`.
`Append` is the default; `New` overwrites an existing file on the first frame
after each Start. The node has no output ports.

See [TextOutput / TextFileOutput](../../../../docs/text-output-nodes.md) for
Inspector settings, Payload examples, timing, limits and compatibility.

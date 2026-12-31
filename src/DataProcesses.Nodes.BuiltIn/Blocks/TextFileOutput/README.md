# TextFileOut Block

TextFileOut writes complete TS, FS or Vector frames as diagnostic UTF-8 text, not CSV or JSON. The `input`
Fast Stream port accepts those schemas; optional `payload-in` accepts `command`
(`Start` / `Stop`), `maxFrames`, `durationSeconds`, `filePath`, and `writeMode`.
`Append` is the default; `New` overwrites an existing file on the first frame
after each Start. The node has no output ports.

See [TextOut / TextFileOut](../../../../docs/text-output-nodes.md) for
Inspector settings, Payload examples, timing, limits and compatibility.

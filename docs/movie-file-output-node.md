# MovieFileOut node

MovieFileOut (formerly Movie File Output) records incoming `ImageFrame` data using OpenCV `VideoWriter`.

## Ports

| Port | Direction | Family and schema | Required | Description |
|---|---|---|---:|---|
| `image` | Input | Fast Stream, `Image2D` | Yes | Gray8, RGB24, or RGBA32 frames to record. |
| `payload-in` | Input | JSON Message, `JsonEnvelope` | No | Optional writer configuration and Start/Stop commands. |

## Inspector settings

| Setting | Default | Description |
|---|---|---|
| Movie path and extension | Empty | Required before recording starts; for example `run.avi`. |
| Frames per second | `30` | Encoded playback rate, greater than 0 and no more than 240. |
| FourCC codec | `MJPG` | Exactly four printable ASCII characters. Codec availability depends on OpenCV. |
| Start recording when the Flow starts | Off | If enabled, set a movie path in the Inspector first. |
| Allow overwriting an existing movie file | Off | Existing files are protected unless explicitly enabled. |

The writer is opened on the first image after recording starts. Its dimensions are fixed by that image; a dimension change causes an error rather than silently resizing or corrupting the output. Frames arriving while recording is stopped are ignored.

## Payload configuration and control

With auto-start disabled, set the path and send `Start` from an upstream control node:

```json
{
  "topic": "movie-file-output/control",
  "payload": {
    "filePath": "C:/measurements/run.avi",
    "framesPerSecond": 30,
    "fourCc": "MJPG",
    "overwriteExisting": false,
    "command": "Start"
  },
  "timestamp": "2026-01-01T00:00:00Z"
}
```

To finalize and close the writer, send:

```json
{
  "topic": "movie-file-output/control",
  "payload": {
    "command": "Stop"
  },
  "timestamp": "2026-01-01T00:00:01Z"
}
```

Configuration fields `filePath`, `framesPerSecond`, `fourCc`, `startOnFlowStart`, and `overwriteExisting` are optional. `command` accepts `Start` or `Stop` (case-insensitive). Settings cannot change while the writer is open. Flow stop also disposes the writer. Existing output is rejected unless overwriting was explicitly selected.

Relative paths are resolved from the application's current working directory. Container and codec support is determined by the OpenCV runtime available on the target system.

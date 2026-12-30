# Movie File Output Block

Records incoming `ImageFrame` data with OpenCV `VideoWriter`.

## Presentation

| Field | Value |
|---|---|
| Title | `Movie File Output` |
| Subtitle | `OpenCV video file sink` |
| Icon | `icon.png`, using the ImageDisplay artwork. |

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `image` | Input | Fast Stream | Yes | `Image2D` (`ImageFrame`); Gray8, RGB24, or RGBA32. |
| `payload-in` | Input | JSON Message | No | `JsonEnvelope`; configures the writer and starts/stops recording. |

There are no output ports.

## Settings

Settings are saved with the Flow and can be changed through Payload before the writer opens.

| Field | Type | Default | Notes |
|---|---|---|---|
| `filePath` | string | `""` | Required to start recording; include a supported video extension such as `.avi`. |
| `framesPerSecond` | number | `30` | Greater than 0 and at most 240. This is the encoded playback rate, not a frame-rate measurement. |
| `fourCc` | string | `"MJPG"` | Exactly four printable ASCII characters; actual availability depends on the OpenCV build. |
| `startOnFlowStart` | boolean | `false` | When enabled, recording is requested at Flow start. The path must be configured in the Inspector. |
| `overwriteExisting` | boolean | `false` | Existing movie files are rejected unless explicitly enabled. |

The VideoWriter is opened lazily on the first frame after recording starts, using that frame's dimensions. Every later frame in the recording must have the same dimensions. The node does not resample or resize frames.

## Payload input

All settings may be supplied in a JSON Message payload. The `command` field accepts `Start` or `Stop` (case-insensitive); it is not saved as a setting. Setting changes are rejected while the writer is open.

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

```json
{
  "topic": "movie-file-output/control",
  "payload": {
    "command": "Stop"
  },
  "timestamp": "2026-01-01T00:00:01Z"
}
```

With auto-start disabled, a Flow can start without a file path so an upstream control node can configure the path and send `Start`. Image frames received while recording is stopped are ignored. Unknown fields are ignored; invalid values and commands are reported as execution errors.

## Lifecycle and failure behavior

`Stop` and Flow stop both dispose the OpenCV writer and finalize the movie. Starting is idempotent while recording is already requested. Starting an existing file without `overwriteExisting` fails rather than silently replacing it. OpenCV backend/codec support varies by platform and must be available at runtime.

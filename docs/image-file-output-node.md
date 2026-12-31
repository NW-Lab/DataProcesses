# ImageFileOut node

ImageFileOut (formerly Image File Output) saves each incoming `ImageFrame` with OpenCV `imwrite`.

## Ports

| Port | Direction | Family and schema | Required | Description |
|---|---|---|---:|---|
| `image` | Input | Fast Stream, `Image2D` | Yes | Gray8, RGB24, or RGBA32 image frames to encode. |
| `payload-in` | Input | JSON Message, `JsonEnvelope` | No | Optional runtime path and write-mode configuration. |

## Inspector settings

| Setting | Default | Description |
|---|---|---|
| Image path and extension | Empty | Required before an image arrives; examples include `capture.png` and `frame.jpg`. |
| Write mode | `Sequence` | Writes numbered files such as `capture_000001.png`, skipping names that already exist. |

`Overwrite` writes every frame to the exact configured path, replacing the previous image. Sequence mode treats the Inspector path as a name-and-extension template; it does not write an unsuffixed first image. Parent directories are created as needed.

## Payload configuration

Connect a JSON Message producer to `payload-in` to update settings while the Flow is running:

```json
{
  "topic": "image-file-output/config",
  "payload": {
    "filePath": "C:/measurements/frame.png",
    "writeMode": "Sequence"
  },
  "timestamp": "2026-01-01T00:00:00Z"
}
```

The payload fields are optional. `writeMode` accepts `Sequence` or `Overwrite` (case-insensitive). Unknown fields are ignored; invalid recognized values fail the node. Updates affect subsequent frames and do not rewrite the saved Inspector settings.

Relative paths are resolved from the application's current working directory. Encoding support depends on the OpenCV build and extension. RGB/RGBA frames are converted to BGR for `imwrite`; errors from OpenCV are surfaced rather than ignored.

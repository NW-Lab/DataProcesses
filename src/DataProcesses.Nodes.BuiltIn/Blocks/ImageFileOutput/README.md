# Image File Output Block

Writes each incoming `ImageFrame` to a file with OpenCV `imwrite`.

## Presentation

| Field | Value |
|---|---|
| Title | `Image File Output` |
| Subtitle | `OpenCV image file sink` |
| Icon | `icon.png`, using the Image Output artwork. |

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `image` | Input | Fast Stream | Yes | `Image2D` (`ImageFrame`); Gray8, RGB24, or RGBA32. |
| `payload-in` | Input | JSON Message | No | `JsonEnvelope`; updates `filePath` and `writeMode`. |

There are no output ports.

## Settings

Settings are saved with the Flow and can also be updated at runtime from the optional Payload input.

| Field | Type | Default | Notes |
|---|---|---|---|
| `filePath` | string | `""` | Required before the first image is written. Include the image extension, for example `capture.png`. |
| `writeMode` | string | `"Sequence"` | `Sequence` generates `capture_000001.png`, `capture_000002.png`, etc. Existing sequence files are skipped. `Overwrite` writes every frame to exactly `filePath`, replacing the prior image. |

In sequence mode the file path is a name-and-extension template; its original file is not written. Parent directories are created as needed. Supported image encodings depend on the OpenCV build and file extension.

## Payload input

Send a JSON Message with an object payload. Fields are optional and changes apply to later images. Unknown fields are ignored; known fields with invalid types or values are rejected.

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

`writeMode` accepts only `Sequence` or `Overwrite` (case-insensitive). Relative paths are resolved from the application's current working directory. Image bytes are converted to OpenCV BGR before writing.

## Lifecycle and failure behavior

The node writes each received image immediately; Flow start does not create a file. Missing paths, missing image extensions, unsupported pixel formats, invalid dimensions, and OpenCV write failures are surfaced as execution errors. The sequence counter begins at `000001` for each node run and skips sequence names that already exist.

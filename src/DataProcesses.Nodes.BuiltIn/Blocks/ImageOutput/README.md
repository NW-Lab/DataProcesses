# ImageOut Block

Displays incoming image frames in an OpenCV HighGUI window and keeps a bounded image preview on the Dashboard.

## Presentation

| Field | Value |
|---|---|
| Title | `ImageOut` |
| Subtitle | `OpenCV image window` |
| Icon | `icon.png`, 64 x 64 PNG source rendered at 32 x 32 in the Node Library and 28 x 28 on the canvas. |

## Dashboard

The ImageOut Block is shown on the Dashboard by default, with a 3 x 2 grid-cell widget. The widget keeps the latest image preview independently of the OpenCV window.

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `input` | Input | Fast Stream | Yes | `Image2D` (`ImageFrame`) |
| `payload-in` | Input | JSON Message | No | `JsonEnvelope`; optional window settings for subsequent images |

The Block has no output ports.

## Settings

Inspector settings are saved with the Flow and are used as the defaults when a run starts.

| Field | Type | Default | Notes |
|---|---|---|---|
| `windowName` | string | `""` | Empty uses a unique OpenCV window name derived from this node's ID. Maximum 256 characters. |
| `windowMode` | string | `"AutoSize"` | `"AutoSize"` follows the image dimensions; `"Normal"` creates a resizable window. |
| `windowWidth` | integer | `640` | Initial window width in Normal mode; range 1-8192. |
| `windowHeight` | integer | `480` | Initial window height in Normal mode; range 1-8192. |

## Payload input

Connect a JSON Message to `payload-in` to change window settings while the Flow is running. The Payload must be a JSON object; supplied values are validated and take effect on the next image. Fields not listed below are ignored.

```json
{
  "topic": "image-output/config",
  "payload": {
    "windowName": "Measurement",
    "windowMode": "Normal",
    "windowWidth": 1280,
    "windowHeight": 720
  },
  "timestamp": "2026-01-01T00:00:00Z"
}
```

Changing the window name, mode, or size closes the existing window and re-creates it when the next image arrives. Payload changes affect only the current run; they do not overwrite saved Inspector settings.

## Image display behavior

`ImageFrame` pixels are passed to OpenCV `imshow`. `Gray8` is displayed directly; `Rgb24` and `Rgba32` are converted to OpenCV's BGR/BGRA channel order. The node pumps HighGUI events with `waitKey(1)` after displaying each frame and closes its window when the Flow stops.

The Dashboard preview retains the original frame and is independent of the native OpenCV window. Empty-dimension images and non-image packets are rejected. OpenCV/HighGUI errors are surfaced as Flow execution errors; a working GUI backend is required.

## Compatibility

The Block keeps the existing TypeId `dataprocesses.output.image`, ports and settings, so saved connections remain intact. Existing default `Image Output` and `ImageDisplay` node and Dashboard widget titles are migrated to `ImageOut`; custom titles and configured window names are preserved. The internal Block implementation remains named `ImageOutput`.

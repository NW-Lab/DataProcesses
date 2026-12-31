# ImageOut node

ImageOut (formerly ImageDisplay) displays incoming `ImageFrame` data in an OpenCV HighGUI window. It also keeps a Dashboard preview, so the preview remains available in the app independently of the native OpenCV window.

## Ports

| Port | Direction | Family and schema | Required | Description |
|---|---|---|---:|---|
| `input` | Input | Fast Stream, `Image2D` | Yes | Image frames shown in the OpenCV window. |
| `payload-in` | Input | JSON Message, `JsonEnvelope` | No | Optional runtime window configuration. |

## Inspector settings

| Setting | Default | Description |
|---|---|---|
| Window name | Empty | Empty uses a unique name derived from the node ID. A supplied name is used as the OpenCV window title. |
| Window mode | `AutoSize` | `AutoSize` follows image dimensions. `Normal` creates a resizable window. |
| Window width | `640` | Initial width for `Normal` mode; 1-8192 pixels. |
| Window height | `480` | Initial height for `Normal` mode; 1-8192 pixels. |

Inspector settings are saved in the Flow and act as the next run's defaults.

## Runtime configuration through Payload

Send a JSON Message whose `payload` is an object containing any of these fields:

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

Recognized fields are validated. Unknown fields are ignored. Updates take effect on the next image frame and do not change the Inspector's saved defaults. Changing window settings closes the currently open window and creates the new configuration when another image arrives.

## Image and window behavior

The node displays Gray8, RGB24, and RGBA32 images with OpenCV `imshow`; RGB/RGBA channel ordering is converted to BGR/BGRA for display. It calls `waitKey(1)` after showing a frame so the HighGUI window can process events. The window is closed when the Flow stops. Image frames continue to populate the app's Dashboard preview.

OpenCV HighGUI requires a usable GUI backend. If window creation or display fails, the error is surfaced by Flow execution rather than silently ignored.

## Compatibility

The saved Block TypeId (`dataprocesses.output.image`), ports and settings are unchanged. Existing default `Image Output` and `ImageDisplay` node and Dashboard widget titles migrate to `ImageOut`; custom titles are preserved. An empty window name defaults to `ImageDisplay (node ID)`; explicitly configured window names are unchanged. `ImageOutput` remains the internal implementation name.

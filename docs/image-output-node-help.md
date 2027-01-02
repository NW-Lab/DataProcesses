# ImageOut node

ImageOut (formerly ImageDisplay) shows incoming `ImageFrame` data as an image preview on the Dashboard. It does not open a separate window.

## Ports

| Port | Direction | Family and schema | Required | Description |
|---|---|---|---:|---|
| `input` | Input | Fast Stream, `Image2D` | Yes | Image frames; the latest frame is shown on the Dashboard. |

## Settings

ImageOut has no Inspector settings.

## Image behavior

The node accepts Gray8, RGB24, and RGBA32 images and keeps a bounded preview of the latest frame for its Dashboard widget. Images with an empty dimension and non-image packets are rejected as Flow execution errors.

While the Flow runs, frames go to the Dashboard widget directly in memory, so a camera can be shown at its configured rate. The image is written into the saved Dashboard settings when the run stops. Pause keeps the current image and ignores new frames. Refreshes are limited by the Dashboard FPS setting, so set it at least as high as the camera FPS.

## Compatibility

The saved Block TypeId (`dataprocesses.output.image`) and the `input` port are unchanged. Earlier versions opened an OpenCV window configured by `windowName`, `windowMode`, `windowWidth`, and `windowHeight` and had a `payload-in` JSON Message port. Saved window settings are now ignored, and connections to `payload-in` are removed when a project is loaded (see ADR 0013). Existing default `Image Output` and `ImageDisplay` node and Dashboard widget titles migrate to `ImageOut`; custom titles are preserved. `ImageOutput` remains the internal implementation name.

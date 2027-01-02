# ImageOut Block

Shows incoming image frames as a bounded image preview on the Dashboard. It does not open a separate window.

## Presentation

| Field | Value |
|---|---|
| Title | `ImageOut` |
| Subtitle | `Dashboard image` |
| Icon | `icon.png`, 64 x 64 PNG source rendered at 32 x 32 in the Node Library and 28 x 28 on the canvas. |

## Dashboard

The ImageOut Block is shown on the Dashboard by default, with a 3 x 2 grid-cell widget that displays the latest image.

While a flow runs, the desktop application hands each frame to the widget in memory and draws it directly, so the display is not slowed by JSON or base64 encoding. During the run the widget's saved settings hold only the image size and pixel format. When the run stops, the last frame's pixels are written into the Dashboard settings so it is saved with the project. Pause keeps the current frame on screen and ignores new frames. Dashboard refreshes follow the Dashboard FPS setting. A pass that arrives within 25% of the refresh period is still shown, so a camera running at the Dashboard rate is not halved by timer jitter.

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `input` | Input | Fast Stream | Yes | `Image2D` (`ImageFrame`) |

The Block has no output ports and no settings.

## Image behavior

`Gray8`, `Rgb24`, and `Rgba32` frames are accepted. The node keeps the latest frame's metadata and at most `MaximumPreviewBytes` of its pixels for the Dashboard. Empty-dimension images and non-image packets are rejected.

## Compatibility

The Block keeps TypeId `dataprocesses.output.image` and the `input` port, so saved image connections remain intact. Version `0.3.0` removed the OpenCV window, its `windowName`/`windowMode`/`windowWidth`/`windowHeight` settings, and the `payload-in` port (ADR 0013). Saved window settings are ignored and connections to `payload-in` are dropped when a project is loaded. Existing default `Image Output` and `ImageDisplay` node and Dashboard widget titles are migrated to `ImageOut`; custom titles are preserved. The internal Block implementation remains named `ImageOutput`.

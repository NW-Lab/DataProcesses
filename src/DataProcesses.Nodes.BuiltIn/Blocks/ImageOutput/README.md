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

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `input` | Input | Fast Stream | Yes | `Image2D` (`ImageFrame`) |

The Block has no output ports and no settings.

## Image behavior

`Gray8`, `Rgb24`, and `Rgba32` frames are accepted. The node keeps the latest frame's metadata and at most `MaximumPreviewBytes` of its pixels for the Dashboard. Empty-dimension images and non-image packets are rejected.

## Compatibility

The Block keeps TypeId `dataprocesses.output.image` and the `input` port, so saved image connections remain intact. Version `0.3.0` removed the OpenCV window, its `windowName`/`windowMode`/`windowWidth`/`windowHeight` settings, and the `payload-in` port (ADR 0013). Saved window settings are ignored and connections to `payload-in` are dropped when a project is loaded. Existing default `Image Output` and `ImageDisplay` node and Dashboard widget titles are migrated to `ImageOut`; custom titles are preserved. The internal Block implementation remains named `ImageOutput`.

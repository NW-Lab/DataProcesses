# ADR 0013: ImageOut shows images on the Dashboard only

## Status

Accepted. Supersedes [ADR 0008](0008-image-output-opencv-window.md).

## Context

ADR 0008 made ImageOut open a native OpenCV HighGUI window for every run. Users experienced this as an unexpected extra window appearing when a camera Flow ran, separate from the application. The Dashboard widget already shows the latest image.

## Decision

- ImageOut no longer opens an OpenCV window. It only keeps a bounded preview of the latest image for its Dashboard widget.
- Remove the window settings (`windowName`, `windowMode`, `windowWidth`, `windowHeight`) and the optional JSON Message `payload-in` port.
- Keep TypeId `dataprocesses.output.image` and the image input port `input`. The Block definition version advances to `0.3.0`.

## Consequences

Saved image connections remain valid. Saved window settings are ignored. Connections to the removed `payload-in` port are dropped when a project is loaded, so existing Flows stay valid. Displaying images no longer requires an OpenCV HighGUI backend.

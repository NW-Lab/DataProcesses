# ADR 0008: Image Output OpenCV window and runtime settings

## Status

Superseded by [ADR 0013](0013-image-output-dashboard-only.md)

## Context

The existing `StreamOutputImage` Block only retained an image snapshot for Dashboard display. It did not provide the requested OpenCV HighGUI `imshow` window or a way to configure that window. The application is still pre-alpha and the old implementation name has not been published.

## Decision

- Rename the built-in implementation and visible label to `Image Output`.
- Keep TypeId `dataprocesses.output.image` and the existing image input port ID `input` to preserve saved Flow connections.
- Add an optional JSON Message input port `payload-in` for runtime window configuration.
- Support `windowName`, `windowMode` (`AutoSize` or `Normal`), `windowWidth`, and `windowHeight` in both saved Inspector settings and JSON Message payloads.
- Display Gray8, RGB24, and RGBA32 frames through OpenCV HighGUI, converting RGB channel ordering to BGR/BGRA for display. Continue maintaining the Dashboard preview independently.
- Close the native window when the Flow stops. Apply runtime Payload changes on the next image; do not mutate saved Inspector defaults.

## Consequences

Existing saved image connections remain valid. The Block definition version advances to `0.2.0`, and the built-in plugin version advances to `0.4.0`. OpenCV HighGUI errors remain visible as Flow execution failures; displaying images requires a working GUI backend.

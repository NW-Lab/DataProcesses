# ADR 0009: Add OpenCV image and movie file output Blocks

- **Status:** Accepted
- **Date:** 2026-08-03

## Context

The Flow Editor already has an OpenCV image display sink but does not provide direct image or movie file output. Image acquisition and image-processing Blocks produce typed `ImageFrame` packets; serializing these frames as CSV or JSON would violate the typed Fast Stream contract.

## Decision

Add separate built-in `Image File Output` and `Movie File Output` Blocks. Both consume `ImageFrame` through a required `Image2D` Fast Stream port and optionally accept a JSON Message Payload input for runtime configuration.

Image File Output uses OpenCV `imwrite`. Its default mode writes a numbered sequence and skips existing sequence paths; explicit `Overwrite` mode replaces one configured path on every frame.

Movie File Output uses OpenCV `VideoWriter`, opens lazily on the first frame, and fixes the recording dimensions to that frame. The default does not auto-start, allowing a Payload producer to set the path and issue `Start`. Inspector auto-start is opt-in. `Start` and `Stop` Payload commands control recording, the writer is disposed on stop, and existing movie files are protected unless overwrite is explicitly enabled.

These are additive built-in Block identities. The public plugin and packet contracts do not change, and no existing saved Block type or port ID is renamed.

## Consequences

Users can save image sequences or encoded movies without converting Fast Stream data to a textual format. File encodings, movie containers, and codecs depend on the OpenCV runtime available on each platform; movie recordings also require a consistent frame size.

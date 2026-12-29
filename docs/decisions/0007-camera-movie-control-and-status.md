# ADR 0007: Camera/Movie source controls and status

**Status:** Accepted  
**Date:** 2026-10-25

## Context

`CameraInputImage` previously captured a single camera frame from a `Trigger` JSON Message or Dashboard action. Movie playback was available as a separate Block, and the camera Block did not provide JSON status. Users need one camera/movie source that can be configured in the Inspector and controlled by other nodes in a Flow, while retaining the existing one-shot trigger.

## Decision

- Keep the `dataprocesses.input.camera-image` type ID, `trigger` input ID, and `image` output ID.
- Extend the existing optional JSON input with `mode` (`Camera` or `Movie`), `play` (`Play` or `Stop`), `command` (`getCameraInfo` or `setCameraNo`), `cameraNo` for `setCameraNo`, `autoGain`/`WB` (`On` or `Off`), and a bounded `whiteBalanceTemperature` override.
- Preserve `Trigger: true` as a one-shot capture from the currently selected source, regardless of play state.
- Add an optional `status` JSON Message output. It reports `isMode`, `isPlay`, `cameraNo`, configured dimensions and FPS, and requested camera-control values including white-balance temperature. `getCameraInfo` reports configuration rather than probing device capabilities. Status responses preserve an input correlation ID.
- Add Inspector defaults for mode, play state, camera/movie dimensions and path, AutoGain, and WB. Flow control overrides apply only to that execution; Inspector settings remain the defaults for later executions.
- Use OpenCV `VideoCapture` properties only. Map `autoGain` to OpenCV `AutoExposure` because OpenCV has no portable automatic-gain property. Turning it off requests manual exposure mode but does not set an independent manual gain value. Camera/backend support is not guaranteed. `WB=Off` requests the configured manual white-balance temperature.
- Keep the standalone `MovieInputImage` and `UVCameraInputImage` Blocks for existing Flows and separate use cases.

## Compatibility

The change is additive to the saved settings and node ports. Existing `Trigger: true` messages, existing port IDs, and legacy `continuousCapture` settings remain supported; when older settings have no `isPlay`, `continuousCapture` initializes play state. The new status output is optional for consumers, so existing saved connections need no migration and Flow document schema version remains unchanged. CameraInputImage Block version advances to `0.2.0`; built-in plugin version advances to `0.3.0`.

## Consequences

One node can select a local camera or movie and expose JSON state to other nodes. Requested camera-control values must not be interpreted as verified hardware state: OpenCV backends may ignore unsupported properties, and automatic exposure can combine gain and exposure behavior. The Block help and documentation state these limits explicitly.

# CameraIn Block

Selects a local camera or movie source, accepts JSON control commands, and emits RGB24 images with JSON status.

## Presentation

| Field | Value |
|---|---|
| Title | `CameraIn` |
| Subtitle | `Camera / Movie source` |
| Icon | `icon.png`, 64 x 64 PNG source rendered in the Node Library and canvas. |

## Dashboard

The Block is shown by default. Its `Capture` button requests one frame from the currently selected source during the next Flow execution.

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `trigger` | Input | JSON Message | No | Optional source controls and one-shot `Trigger` command. |
| `status` | Output | JSON Message | No | Current source mode, play state, selected camera, requested dimensions, FPS, and requested automatic controls. |
| `image` | Output | Fast Stream | Yes | RGB24 `ImageFrame` from the selected local camera or movie source. |

## Settings

```json
{
  "mode": "Camera",
  "isPlay": false,
  "deviceIndex": 0,
  "width": 1920,
  "height": 1080,
  "moviePath": "",
  "movieWidth": 640,
  "movieHeight": 480,
  "fps": 10.0,
  "autoGain": true,
  "isWhiteBalanceAuto": true,
  "whiteBalanceTemperature": 4500
}
```

| Field | Type | Default | Notes |
|---|---|---:|---|
| `mode` | string | `Camera` | `Camera` or `Movie`. |
| `isPlay` | boolean | false | Starts or stops repeated frames at the configured FPS. |
| `deviceIndex` | integer | 0 | Zero-based local camera device index. |
| `width` / `height` | integer | 1920 / 1080 | Requested camera dimensions; width 1-3840 and height 1-2160. |
| `moviePath` | string | empty | Movie file path used in `Movie` mode. |
| `movieWidth` / `movieHeight` | integer | 640 / 480 | Resized movie output dimensions, each 1-3840. |
| `fps` | number | 10 | Playback/capture rate from 0.1 through 60 FPS. |
| `autoGain` | boolean | true | Requests OpenCV automatic exposure (`AutoExposure`); driver support and behavior vary. |
| `isWhiteBalanceAuto` | boolean | true | Requests automatic white balance from the camera driver. |
| `whiteBalanceTemperature` | number | 4500 | Requested manual white-balance temperature from 2000 through 10000 K when auto WB is off. |

`continuousCapture` is still read for older saved Flows. When `isPlay` is absent, its value initializes playback state.

## JSON Message input / output

All commands use the existing `JsonMessage` envelope. Its `payload` may contain any of these fields:

| Payload field | Type / values | Behavior |
|---|---|---|
| `Trigger` | boolean | The case-sensitive JSON boolean `true` captures one frame from the active source, regardless of play state. |
| `mode` | `Camera` or `Movie` | Changes the active source for this Flow execution. |
| `play` | `Play` or `Stop` | Starts/stops repeated frames. |
| `command` | `getCameraInfo` | Emits current status on the `status` output. |
| `command` + `cameraNo` | `setCameraNo` + non-negative integer | Changes the active camera index for this Flow execution and emits status. |
| `autoGain` | `On` or `Off` | Requests OpenCV automatic exposure on/off for camera frames. |
| `WB` | `On` or `Off` | Requests automatic white balance on/off for camera frames. |
| `whiteBalanceTemperature` | number, 2000-10000 K | Overrides the manual white-balance temperature for this Flow execution. |

Recognized fields with invalid types or values fail the packet with an actionable error. Unknown fields are ignored. Status is emitted when a control changes or `getCameraInfo`/`setCameraNo` is received. The `status` message topic is `dataprocesses.input.camera-image.status`; its payload contains `isMode` (the `Camera`/`Movie` string), `isPlay` (boolean), `cameraNo`, selected-source `width`/`height`, `fps`, requested `autoGain`/`WB` values, and `whiteBalanceTemperature`. A status response preserves the input `correlationId`.

While a Flow is running, the camera or movie file stays open between frames and is released when the Flow stops. `Movie` mode plays a file and therefore requires `moviePath` (the Inspector provides a file picker); for live video from a camera, use `Camera` mode with `play` set to `Play`.

The Inspector labels the `Camera` and `Movie` modes as "Live camera" and "Movie file". Starting a Flow with `Movie` mode, `Play`, no file and no connected control input is rejected with an entry under Validation Issues.

The camera number and control commands are runtime overrides; Inspector settings remain the defaults for later Flow executions. `getCameraInfo` reports configured/requested values, not a hardware capability query.

## OpenCV camera controls

Camera capture uses OpenCV `VideoCapture` properties for device index, requested frame dimensions and FPS, automatic exposure, automatic white balance, and manual white-balance temperature. `autoGain` maps to OpenCV `AutoExposure` because OpenCV does not provide a portable automatic-gain control. OpenCV and the camera driver may ignore unsupported properties; the status output reports requested values, not confirmed hardware state. Automatic exposure can couple exposure and gain and is not equivalent to an independently controlled gain setting. Movie mode does not apply camera controls.

## Frame pacing

While `isPlay` is true, frames are scheduled against a fixed deadline of one `1/fps` period per frame, shared with UVCameraIn and MovieIn. A frame is emitted when at least 75% of the period has elapsed since its scheduled time, and the schedule then advances by exactly one period, so timer jitter does not lower the average rate. After a stall longer than one period, the schedule restarts from the current time instead of emitting a burst. The desktop run loop subtracts the pass duration from its wait. If camera read plus downstream processing takes longer than one period, the achievable rate is lower than `fps`.
## Fast Stream output / processing

Camera frames are read from the selected device; movie frames are read at the requested frame index and resized to the configured movie dimensions. Both sources convert BGR input to RGB24 and emit an `ImageFrame`. Camera dimensions are those returned by the device and may differ from the requested dimensions. The frame owns its copied pixel buffer after the OpenCV handle is released.

## Compatibility

The type ID, ports, status topic and settings are unchanged. Existing default `CameraInputImage` and `Camera2Image` node and Dashboard widget titles migrate to `CameraIn`; custom names are preserved. The internal implementation retains the `CameraInputImage` name.

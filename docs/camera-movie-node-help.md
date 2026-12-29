# Camera / Movie source node

The CameraInputImage node selects a local camera or movie source, accepts JSON Message controls, and emits RGB24 images with JSON status. In the application, open **Help** in the top toolbar for the same guide; the node's information icon also shows its concise input/output contract.

## Inspector settings

| Setting | Default | Description |
|---|---:|---|
| Source mode | `Camera` | Select `Camera` or `Movie`. |
| Playback | `Stop` | `Play` emits frames repeatedly at the configured FPS; `Stop` pauses. |
| Camera number | 0 | Zero-based local camera device index. |
| Camera width / height | 1920 / 1080 | Requested camera dimensions; actual output dimensions are reported by the camera. |
| Movie file path | empty | Source file used in `Movie` mode. |
| Movie output width / height | 640 / 480 | Dimensions used for resized movie frames. |
| FPS | 10 | Playback/capture rate from 0.1 to 60 FPS. |
| AutoGain / exposure | On | Requests OpenCV automatic exposure; see [OpenCV limits](#opencv-limits). |
| Auto white balance | On | Requests automatic white balance. Turn this off to use the configured white-balance temperature. |
| White-balance temperature | 4500 K | Requested manual temperature from 2000 to 10000 K when auto WB is off. |

Inspector values are defaults for future Flow executions. JSON commands may override mode, playback, selected camera, AutoGain, WB, and manual white-balance temperature during the current execution.

## Input: JSON Message (`trigger`)

All fields are in the `payload` of the existing JSON Message envelope. Fields are optional.

| Field | Accepted value | Effect |
|---|---|---|
| `Trigger` | JSON boolean `true` | Captures one frame from the active source even while stopped. This preserves the original one-shot camera behavior. |
| `mode` | `Camera` or `Movie` | Changes the active source. |
| `play` | `Play` or `Stop` | Starts or stops repeated frames. |
| `command` | `getCameraInfo` | Emits current state on the `status` output. |
| `command` with `cameraNo` | `setCameraNo` and non-negative integer | Changes the camera index for this execution and emits status. |
| `autoGain` | `On` or `Off` | Requests automatic exposure on/off for camera frames. |
| `WB` | `On` or `Off` | Requests automatic white balance on/off for camera frames. |
| `whiteBalanceTemperature` | number, 2000-10000 K | Overrides the manual white-balance temperature for this execution. |

Example:

```json
{
  "mode": "Camera",
  "play": "Stop",
  "command": "getCameraInfo",
  "autoGain": "Off",
  "WB": "Off",
  "whiteBalanceTemperature": 5200
}
```

Select a device at runtime:

```json
{
  "command": "setCameraNo",
  "cameraNo": 1
}
```

Recognized fields with invalid types or values fail with an actionable error. Unknown fields are ignored. The legacy `continuousCapture` setting is still read when an older Flow has no `isPlay` setting.

## Output: JSON Message (`status`)

The status topic is `dataprocesses.input.camera-image.status`. Its `payload` contains:

| Field | Type | Meaning |
|---|---|---|
| `isMode` | string | Current source mode: `Camera` or `Movie`. |
| `isPlay` | boolean | Whether repeated output is enabled. |
| `cameraNo` | integer | Current runtime camera index. |
| `width`, `height` | integer | Requested/configured dimensions for the selected source. |
| `fps` | number | Configured rate. |
| `autoGain`, `WB` | string | Requested values: `On` or `Off`. |
| `whiteBalanceTemperature` | number | Requested manual temperature in Kelvin. |

Status is emitted after a control changes and in response to `getCameraInfo` or `setCameraNo`. It preserves the input `correlationId`. `getCameraInfo` reports configured values; it does not enumerate hardware capabilities.

## Output: Fast Stream (`image`)

The `image` output carries RGB24 `ImageFrame` data. Camera frames use the dimensions actually returned by the device; movie frames are resized to the configured movie output dimensions. Both sources convert OpenCV BGR frames to RGB24. `Trigger=true` emits one frame independent of play state.

## OpenCV limits

Camera settings are requests to OpenCV `VideoCapture` and the installed camera backend/driver. Unsupported properties may be ignored. OpenCV has no portable automatic-gain property, so the node's `autoGain` toggle maps to OpenCV `AutoExposure`; this can couple exposure and gain and is not an independent gain control. Turning it off requests manual exposure mode but does not set a manual gain value. Auto WB can be turned off and a white-balance temperature requested, but actual support depends on the device and driver. Status reports requested values, not verified hardware state.

## Compatibility

The `dataprocesses.input.camera-image` type ID and existing `trigger` input and `image` output IDs are unchanged. Existing `{ "Trigger": true }` messages and saved camera settings continue to work. A non-required `status` JSON output and additive settings were introduced in Block version 0.2.0. Standalone `MovieInputImage` and `UVCameraInputImage` Blocks remain available for existing Flows and separate use cases.

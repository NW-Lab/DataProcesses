# Image2Breath

Image2Breath (formerly BreathImage) experimentally estimates respiration from image color changes. It is not intended for medical diagnosis.
The image-based rate estimation pipeline is inspired by `NW-Lab/face_breath`.

| Port | Family | Meaning |
| --- | --- | --- |
| `image-in` | Fast Stream / Image2D | RGB, RGBA or Gray image frames; Cg extraction requires color. |
| `breath-rate` | Fast Stream / TimeSeries1D | Selected five-second breath rate or per-image filtered Cg waveform. |
| `breath-json` | JSON Message | Selected five-second rate as `payload.breathRateBpm` (null when unavailable). |

The Inspector selects exactly one of JSON rate (`rate-json`), Stream rate (`rate-stream`, the default), or Stream waveform (`waveform`). Connect only the selected output. The original type ID and Stream port ID remain unchanged. The former Stream rate was emitted on every image; it now emits at five-second intervals.

`regionScale` (default 0.55), `minimumSampleCount` (90), `windowSeconds` (20), `minimumBreathRateBpm` (6), `maximumBreathRateBpm` (30), and `defaultFrameRateHertz` (30) retain their previous settings. See [the user guide](../../../../docs/image2breath.md) for timing, filter, limitations, and compatibility.

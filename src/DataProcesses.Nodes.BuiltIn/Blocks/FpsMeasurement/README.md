# FpsMeasurement Block

| Item | Value |
| --- | --- |
| Type ID | `dataprocesses.analysis.fps-measurement` |
| Title | `FpsMeasurement` |
| Node Library group | Image Analysis |
| Input | `image-in`: Fast Stream `ImageFrame` (any pixel format) |
| Output | `fps`: Fast Stream one-sample time series, channel `fps`; the start time is the image timestamp and the sample period is the interval since the previous image |
| Settings | None |

Measures the rate at which image frames arrive and emits the frames per second
once per received image after the first. Arrivals older than one second are
discarded, but the previous arrival is always kept: the value is the average over
the last second, or the rate from the interval since the previous image when none
arrived within that second (for example, 4 seconds apart gives 0.25 FPS).
Arrival times come from an injectable `TimeProvider`; the arrival history is
cleared on start and stop.

See [FpsMeasurement](../../../../docs/fps-measurement.md) for user-facing help.

# Wave2HeartRate Block

The user-facing name is Wave2HeartRate (formerly HeartRateTS). New desktop nodes select a five-second JSON or Stream rate in Inspector. Existing saved Flows retain the legacy per-input-sample Stream. The type and input/output IDs remain stable. See [heart rate](../../../../docs/heart-rate.md).

Detects heart-beat peaks from a Fast Stream time-series signal and emits a Fast Stream BPM series.

## Presentation

| Field | Value |
|---|---|
| Title | `Wave2HeartRate` |
| Subtitle | `Heart rate` |
| Icon | `icon.png`, 64 x 64 PNG source rendered at 32 x 32 in the Node Library and 28 x 28 on the canvas. |

## Dashboard

HeartRateTS is not shown on the dashboard by default. Connect `heart-rate` to a StreamChartTS or compatible Fast Stream output Block to inspect the detected BPM series.

The type ID is `dataprocesses.analysis.heart-rate-st`. Flows saved with the earlier misspelled ID `dataprocesses.analysis.hart-rate-st` are migrated when the project is loaded.

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `stream-in` | Input | Fast Stream | Yes | Time-series signal. The first channel is used for peak detection. |
| `heart-rate` | Output | Fast Stream | No | One-channel time series named `heart-rate-bpm`, containing BPM estimates. |
| `heart-rate-json` | Output | JSON Message | No | Selected five-second `heartRateBpm` value; null when unavailable. |

## Settings

`outputMode` is `legacy-stream`, `rate-stream`, or `rate-json`. The legacy mode uses the existing per-frame threshold and output shape. The five-second modes use a rolling two-second amplitude range so single-sample frames can be analyzed across a Flow session. Detection uses a 60% threshold, a 300 ms refractory interval, and a 2,000 ms maximum interval for accepted BPM estimates.

## Fast Stream output / processing

In legacy mode, the output frame preserves the input frame start time, sample period, and sequence number and has the input sample count. Five-second mode emits one sample with the report timestamp and 5-second period; JSON uses topic `dataprocesses.wave2heartrate.rate`. Values are `NaN` or JSON `null` until two valid peaks are accepted; five-second mode also invalidates stale estimates and resets on time discontinuities.

Non-finite input samples break the local peak window. Multi-channel input is accepted, but only the first channel is analyzed in this initial Block contract.
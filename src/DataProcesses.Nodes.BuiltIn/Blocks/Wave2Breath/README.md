# Wave2Breath Block

Wave2Breath (formerly BreathTS) experimentally estimates breaths per minute from the first channel of a respiratory waveform. It is not for medical diagnosis.

| Port ID | Direction | Family | Meaning |
|---|---|---|---|
| `stream-in` | Input | Fast Stream, TimeSeries1D | Timed waveform; only the first channel is analyzed. |
| `breath-rate` | Output | Fast Stream, TimeSeries1D | Selected Stream rate in `breath-rate-brpm`; `NaN` means unavailable. |
| `breath-json` | Output | JSON Message | Selected rate as `breathRateBpm`; `null` means unavailable. |
| `events` | Output | JSON Message | Optional signal-derived cough-like spikes, independent of the rate mode. |

Inspector selects `outputMode` (`rate-stream`, the default, or `rate-json`) and detection `method` (`breathBelt` or `ledOxygen`) and enables events. Only the selected rate port may be connected. The JSON rate topic is `dataprocesses.wave2breath.rate`.

The first rate is emitted on the first input sample at least five seconds after the first sample; subsequent reports follow the same rule relative to the preceding report. There is no interpolation or output while input is absent. Stream reports contain one sample with a nominal five-second sample period. Insufficient or stale estimates are `NaN` or `null`. The rate is calculated from accepted peak intervals (troughs for LED oxygen). The threshold uses the minimum and maximum of finite samples in the preceding maximum-breath-interval window. Input timestamps that repeat, go backwards, or have a gap greater than that interval reset the history and reporting clock; nonfinite samples reset detection history.

Existing settings remain available in saved settings: `peakThresholdFraction` (default 0.55), `coughSpikeThresholdFraction` (0.75), `minimumBreathIntervalMilliseconds` (1500), `maximumBreathIntervalMilliseconds` (10000), and `coughRefractoryMilliseconds` (1000).

Events retain topic `dataprocesses.breath-st.anomaly` and payload fields `eventType`, `method`, `channel`, `sequenceNumber`, `sampleIndex`, `timestampUnixNanoseconds`, and `delta`. The event threshold uses the current input frame's finite amplitude range; a single-sample or flat frame cannot trigger an event. Events indicate signal changes, not a medical diagnosis.

The old type ID and existing port IDs remain compatible, but rate output changes from one value per input sample to a report about every five seconds. See [Wave2Breath](../../../../docs/wave2breath.md) for user documentation.

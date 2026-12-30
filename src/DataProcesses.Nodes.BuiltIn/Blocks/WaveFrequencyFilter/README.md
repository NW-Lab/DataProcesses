# WaveFrequencyFilter

Filters each TS or fixed-rate FS waveform channel using cascaded one-pole sections.
Input and output use the same schema; no resampling or implicit conversion occurs.
The output preserves frame timing, channel names, sequence number, and sample rate.

The Inspector selects `lowPass`, `highPass`, `bandPass`, `bandStop`, or `notch`,
the cutoff frequency or band bounds, and order (2–10). Notch uses the center
frequency and `notchBandwidthHertz` to construct band-stop bounds. Frequencies
must be below the input Nyquist frequency. State persists across frames and
resets when the node stops or the channel count changes.

The previous FilterTS type ID and port IDs are retained. FilterFS projects
migrate to the unified ID with their settings and FS connections preserved.

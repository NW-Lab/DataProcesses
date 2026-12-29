# FFT Block

FFT combines the former FFT_TS and FFT nodes. Inspector selects a timed Wave, 1D numeric vector, or 2D numeric matrix.

| Port | Schema | Behavior |
|---|---|---|
| `stream-in` | TimeSeries1D / NumericVector1D / NumericMatrix2D | Input schema must match the selected mode. |
| `fft-vector` | NumericVector1D | One-sided magnitude of the first Wave data channel or vector. |
| `spectrum` | Spectrum1D | One-sided Wave spectra for all data channels, with timing and frequency resolution. |
| `fft-matrix` | NumericMatrix2D | Full 2D magnitude, DC at row 0, column 0. |

Wave uses non-overlapping windows of 256, 512, 1024, or 2048 samples. A leading `millis` channel is metadata and is not transformed. Timestamps come from the Fast Stream frame, including source `millis` where available. Strict timing requires positive, equally spaced timestamps (1 ns tolerance). Linear interpolation instead uses the Inspector's positive millisecond interval; it does not extrapolate or apply an anti-alias filter. An input gap spanning more than 65,536 interpolation intervals is rejected. Timing and sample history last for the Flow session; incomplete windows do not emit.

Vector and Wave magnitudes are normalized by sample count and doubled for non-DC, non-Nyquist bins. Matrix magnitudes are normalized by row count times column count, with both axes in standard unshifted order. Vector and matrix packets do not contain sampling spacing, so their bin indices are not hertz. Empty vectors/matrices yield empty outputs. Values must be finite.

The old FFT and FFT_TS type and port IDs are migrated on project load. Wave output changes from one result per input frame to one per completed analysis window; check old Flow consumers. FFT_FS remains separate. See [FFT](../../../../docs/fft.md).

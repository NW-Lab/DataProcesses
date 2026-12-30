# Wavelet Block

Haar discrete wavelet transform of a timed Wave, fixed-rate FS, 1D numeric vector, or 2D numeric matrix.

The Wavelet icon depicts the Haar wavelet and is distinct from the FFT icon.

| Port | Schema | Behavior |
|---|---|---|
| `stream-in` | TimeSeries1D / FixedRateTimeSeries1D / NumericVector1D / NumericMatrix2D | Input selected in Inspector. |
| `wavelet-vector` | NumericVector1D | Packed signed coefficients from the first Wave or FS channel, or the input vector. |
| `wavelet-matrix` | NumericMatrix2D | Packed signed 2D coefficients. |

Settings: `inputMode` (`wave`, `fs`, `vector`, `matrix`; default `wave`), `levels` (1–11, default 1), `sampleCount` (256/512/1024/2048, default 256), `timingMode` (`strict`/`resample`, default `strict`), and `resampleIntervalMilliseconds` (default 1). Wave windows and timing match [FFT](../FftTS/README.md); only the first data channel is output. A leading `millis` channel is skipped when at least one other channel exists. FS requires a positive sample rate and transforms the first channel of each frame independently; its vector retains the frame start and sequence but not the sample rate or original length. Wave window and timing settings do not apply to FS. The vector timestamp is the window start; vector and matrix timestamps and sequence numbers are otherwise preserved.

The orthonormal Haar pair is `(a+b)/sqrt(2)` and `(a-b)/sqrt(2)`. At each level only the approximation is decomposed. Vector order is `[A_L, D_L, ..., D_1]`. In matrices, the top-left quadrant is the approximation; top-right, bottom-left and bottom-right are low/high, high/low and high/high (row transform first). Each axis is padded by repeating its final value to a multiple of `2^levels`. The resulting dimensions may exceed the original; packets do not retain the original shape or level metadata. Empty inputs stay empty. A level is rejected if the original length of any transformed axis is less than `2^(levels-1)`. Values must be finite.

Wave uses the FFT timing checks, non-overlapping windows and flow-session state. Linear interpolation does not apply an anti-alias filter. Matrix sources and consumers require a compatible Add-in; standard nodes do not currently provide them. See [Wavelet](../../../../docs/wavelet.md).

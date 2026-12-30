# WaveMovingAverage

Smooths each TS or fixed-rate FS waveform channel over a sample-count or elapsed-time
window. Input and output use the same schema; no resampling or implicit conversion
occurs. Output frames retain timing, channel names, sequence number, and sample rate.

Settings are `windowMode` (`samples` or `duration`), positive `windowSize`, and
positive `windowDurationMilliseconds`. The time window includes samples at its
lower boundary. State persists between frames and resets on stop, a channel-count
change, or timestamps moving backwards. FS frames require a positive sample rate.
The existing Moving Average type and port IDs and settings remain unchanged.

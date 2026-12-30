# Waveform filters

**WaveFrequencyFilter** combines the former FilterTS and FilterFS nodes. Its
Inspector selects low-pass, high-pass, band-pass, band-stop, or notch; notch uses
a center frequency and bandwidth. Choose a cutoff below the Nyquist frequency
of the input. Order is the number of cascaded one-pole sections (2–10).

**WaveMovingAverage** smooths each waveform channel over a sample-count or
elapsed-time window. State persists across frames and is cleared on stop, a
change in channel count, or backward timestamps.

Both accept timestamped waves and fixed-rate waves. Input and output retain the
same detailed schema and timing; they do not convert between the two. A
fixed-rate frame must include a positive sample rate. Existing Flow settings and
connections are retained when the old FilterTS, FilterFS, or Moving Average
nodes are opened.

## Add-in compatibility

`PortDefinition.MatchingInputPortId` is an optional additive contract member.
Existing Add-ins need no changes: without it, port schemas remain independent.
An Add-in may set it on a flexible output to name the input whose connected
schema must match. Hosts predating this member do not enforce that constraint;
Add-ins using it require an updated host. No project schema version change is
needed. Older applications cannot interpret a newly saved unified Flow as the
former FilterFS node.

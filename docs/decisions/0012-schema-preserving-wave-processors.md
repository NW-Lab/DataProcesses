# ADR 0012: Schema-preserving wave processors

**Status:** Accepted  
**Date:** 2026-12-30

## Context

ADR 0005 separates timed TS from fixed-rate FS and originally kept MovingAverage
TS-only. Separate FilterTS and FilterFS entries expose the same filtering
responsibility as different Blocks. Users need one waveform filter and one
moving average without silently converting between the two schemas.

## Decision

WaveFrequencyFilter and WaveMovingAverage accept either TS or FS and preserve
the connected input schema on their output. FS frames require a positive exact
sample rate. This supplements ADR 0005's TS-only MovingAverage decision; its
prohibition on implicit TS/FS conversion remains in force.

The optional additive `PortDefinition.MatchingInputPortId` identifies an input
whose connected schema must match an output. Flow validation checks this
relationship, and the Flow Editor carries input schema changes through matched
outputs. Existing Add-ins that do not set it retain independent port behavior.
Hosts must be updated before they can enforce the new constraint.

WaveFrequencyFilter retains the former FilterTS type and port IDs. The former
FilterFS type ID is migrated on project load, preserving its settings and FS
connections. WaveMovingAverage retains the former Moving Average ID, ports, and
settings. Saving after migration writes the unified representation. Older
application versions cannot reliably read unified FS Flows.

## Consequences

One palette entry represents each waveform-processing responsibility. Schema
selection and validation remain explicit in the graph; no resampling is implied.
The existing processing implementations remain available internally so saved
Flows retain their numerical behavior.

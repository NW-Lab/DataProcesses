# ADR 0011: Unified chart inputs

**Status:** Accepted

ChartOutput replaces StreamChartTS and StreamChartFS. Its sixteen input ports
form one schema group: a Flow may connect time-series (TS) sources or a
fixed-rate (FS) source, but not mix them. Each input accepts at most one
connection. The input-schema group and connection limit are optional metadata
on `PortDefinition`; existing Add-ins and ports remain unrestricted. The
built-in Add-in advances to 0.6.0; the Flow schema stays at version 1.

ChartOutput retains the StreamChartTS type and `stream-N` port IDs. The old
StreamChartFS type and `input` port migrate to that type and `stream-1`,
preserving FS connection schema. Existing TS settings remain readable.
Saved Flows use the unified type on the next save.

# ADR 0006: Target-selected output schemas and unified BLE Input

**Status:** Accepted  
**Date:** 2026-10-25

## Context

The Node Library grouped Blocks by `NodeType` but also exposed data-schema filters. This made a Flow appear divided by transport details even though schema compatibility belongs to connections. BLE Input was also presented as three separate Blocks for TS, FS, and Numeric Vector despite sharing device discovery and GATT notification settings.

## Decision

- Keep the Node Library organized by its existing `NodeType` groups and remove data-family/schema filters. Do not classify or display Flows by data family.
- Show an information button on each Node Library entry and placed canvas node. Its accessible help text includes the Block description and the data family, detailed schema, and description for each input and output.
- Allow an output port to declare `SupportedDataSchemas`. When connected, the target input selects the schema recorded on the connection. Graph validation rejects unsupported schemas and rejects fan-out from one flexible output to different schemas.
- Add optional `Description` metadata to node and port definitions, and the optional `IOutputSchemaAwareNodeContext` contract for runtime nodes that need to resolve the connected output schema. Existing nodes and Add-ins that do not use these optional members retain their behavior.
- Present one built-in BLE Input Block with one `data` output supporting `TimeSeries1D`, `FixedRateTimeSeries1D`, or `NumericVector1D`. The connected receiver selects one mode; the unified node reuses the established typed runtime implementations.

## Compatibility

The public abstractions are additive: new record parameters are optional, and the schema-aware context is an optional interface. The built-in plugin version advances to `0.2.0`. Flow document schema version remains `1`; loading translates the three retired BLE type IDs to `dataprocesses.input.ble`, maps their old output port IDs to `data`, and records the schema implied by each old type ID. Existing BLE settings keys are preserved. On the next save, the migrated Flow uses the unified type and port identifiers.

The old BLE type IDs remain load aliases, not separate palette entries or registered factories. TS and FS remain distinct schemas as established in ADR 0005; this decision changes selection and presentation, not compatibility rules.

## Consequences

Users choose the data format by connecting the desired receiver rather than by choosing a separate BLE source Block. Flexible outputs cannot simultaneously feed receivers with different schemas. Unconnected BLE Input uses TS as its inspector default until a target is connected. Node Library search and the INPUT, Basic Process, OUTPUT, and DEBUG groups remain available.

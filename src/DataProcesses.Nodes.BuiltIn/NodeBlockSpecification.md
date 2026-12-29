# Node Block specification

This document describes the user-facing contract for built-in Node Blocks. A Block is one processing unit placed on the Flow Editor canvas. Runtime code still implements the public `INode` contract, but product documentation and UI should use **Block** for the user-visible unit.

## Terms

| Term | Meaning |
|---|---|
| Block | User-visible processing unit placed on the Flow Editor canvas. |
| Node | Runtime implementation of a Block through `INode`. |
| Port | Typed input or output endpoint on a Block. |
| Fast Stream | Generic high-throughput numeric data path for regularly sampled channels and derived numeric frames; not audio-specific. |
| Payload | User-facing name for the JSON Message data path. Internally this uses the existing `JsonMessage` contract. |

In this document, use `Payload` for user-facing text, `JSON Message` for the data-family contract name,
and `JsonMessage` for the C# type name.

## Detailed schemas

Detailed schema compatibility is declared with `PortDataSchema`. Current schema values are:

| Schema | Intended use |
|---|---|
| `Unspecified` | Family-level compatibility only; used for backward compatibility and broad adapters. |
| `TimeSeries1D` | **TS**: time series timed by source timestamps or a nominal `SamplePeriodNanoseconds`, such as Arduino-style `millis,data` serial/BLE input (`FastStreamFrame`). `SampleRateHertz` is optional. |
| `FixedRateTimeSeries1D` | **FS**: fixed-rate time series such as 44.1 kHz audio (`FastStreamFrame`). Every frame must set `SampleRateHertz`. Not interchangeable with `TimeSeries1D` (ADR 0005). |
| `Spectrum1D` | Frequency-domain one-sided magnitudes (`SpectrumFrame`). |
| `NumericVector1D` | Dense one-dimensional numeric vectors (`NumericVectorFrame`). |
| `NumericMatrix2D` | Dense row-major two-dimensional numeric matrices (`NumericMatrixFrame`). |
| `Image2D` | Interleaved HxWxC images (`ImageFrame`). |
| `JsonEnvelope` | Topic/payload/timestamp/correlation JSON envelope (`JsonMessage`). |

Fast Stream currently includes these concrete packet contracts:

1. `FastStreamFrame` for time-series channels.
2. `SpectrumFrame` for FFT-like spectral outputs.
3. `NumericVectorFrame` for dense 1D numeric data.
4. `NumericMatrixFrame` for dense 2D numeric data.
5. `ImageFrame` for interleaved image bytes (HxWxC).

If both ports declare non-`Unspecified` schemas, those schemas must match exactly. When one side uses
`Unspecified`, the connection is treated as schema-compatible for migration and adapter scenarios. An output may
declare multiple supported schemas; its connected input selects one of them, and all connections from that output
must use the same schema.

## Placed Block settings

Every Block instance placed on a Flow has common settings. Block implementations may define additional settings in their own directory.

| Setting | Type | Required | Behavior |
|---|---|---:|---|
| Name | string | Yes | Display name for this placed Block instance. Defaults to the Block definition display name. |
| Description | string | No | Free text note for the user. Does not affect runtime behavior. |
| Enabled | boolean | Yes | When `false`, the Block is not executed and emits no data. Connections remain in the Flow document. |
| Show on Dashboard | boolean | Yes | When `true`, the Flow Editor keeps a dashboard widget for this placed Block. |
| Dashboard width | integer | Yes | Widget width in dashboard grid cells. Minimum is 1. |
| Dashboard height | integer | Yes | Widget height in dashboard grid cells. Minimum is 1. |

Block-specific settings are stored as JSON and are interpreted by the Block. Settings must use culture-invariant numbers and stable property names.

## Block presentation

Each Block definition may provide a title, subtitle, description, and icon path. The title and subtitle describe the
Block type in the Node Library. The description and port descriptions are available from the information button on
the Node Library entry and placed canvas Block. They are definition metadata, not per-instance settings.

| Field | Display rule |
|---|---|
| Title | Shown in the Node Library. Used as the default placed-Block name when a Block is added to the canvas. |
| Subtitle | Shown only in the Node Library. Do not show it on placed canvas Blocks. |
| Description | Shown in the Block information help with port family, schema, and port descriptions. |
| Icon | Shown in the Node Library and on placed canvas Blocks. |

Icon source files should be PNG images named `icon.png` in the Block directory. Use a 64 x 64 pixel source image. The Flow Editor should render it at 32 x 32 pixels in the Node Library and 28 x 28 pixels on placed canvas Blocks.

Placed canvas Blocks show the instance Name only. If Name is empty, the canvas falls back to the Block title.

## Dashboard widgets

Each Block definition may provide dashboard defaults in code: visible or hidden by default, plus widget width and height in grid cells. A placed Block can override these values from the settings panel.

When dashboard display is enabled, the Flow Editor creates or updates one widget on the first dashboard. New widgets are placed at the first free grid position that does not overlap existing widgets. If no dashboard exists yet, a default dashboard is created. If dashboard display is disabled or the placed Block is deleted, its generated widget is removed.

Generated Block widgets display a title and typed content. The title follows the placed Block Name and falls back to the Block title. The content is Block-specific and is not limited to text. Widget settings must include a stable `contentKind` such as `text`, `time-series`, `xy`, or a future Block-defined kind, plus structured `displayData` for that kind. Keep the legacy `content` string only as a text-display compatibility field. If the placed Block is disabled, the dashboard widget title background is shown in gray.

The Dashboard toolbar exposes an app-wide FPS limit with presets `1, 5, 10, 15, 30, 60` and a default of `10`. This caps widget updates independently of data acquisition and flow execution; the latest state is rendered at the next allowed update. Fast Stream diagnostic output should downsample values to this rate.
## Ports
A Block may define multiple Fast Stream inputs, multiple Payload inputs, multiple Fast Stream outputs, and multiple Payload outputs. Each port has a stable ID, display name, direction, data family, required/optional flag, and a documented payload or frame schema.

Port IDs are stable compatibility identifiers. Do not reuse the same ID for different meanings. Prefer distinct IDs for input and output ports, such as `payload-in` and `payload-out`, even when both are Payload ports. Port descriptions should explain the data or role beyond the port name where needed.

The Node Library has no data-family or detailed-schema filters. Its `NodeType` groups remain the primary organization; port badges and Block information explain data compatibility.

## Data families

### Fast Stream

Fast Stream is the internal high-throughput numeric path for regular numeric streams, including sensors, audio, and other signals; it is not audio-specific or a file format. The public frame contract stores timing metadata once per frame and sample values as channel-major `double` buffers. This avoids per-sample JSON or CSV allocation in the processing graph.

For a fixed integer sample rate, producers set `SampleRateHertz` (for example, `44100`). Timing-aware processors calculate each sample timestamp from the frame origin and sample index, avoiding accumulated rounding from an integer nanosecond period. `SamplePeriodNanoseconds` remains the legacy fallback for TS producers such as Serial Input TS. A rate change starts a new frame. FS producers must set `SampleRateHertz` on every frame, and FS consumers reject frames without it. The Flow Editor's `TS` and `FS` palette filters match `TimeSeries1D` and `FixedRateTimeSeries1D` ports respectively; `VEC` and `IMG` remain detailed-schema filters.

The human and external interchange shape for simple time-series data may be described as:

```csv
millis,ch1,ch2,...
0,0.0,1.0
1,0.1,0.9
```

`millis` is relative to the frame or recording start unless a Block explicitly documents otherwise. This CSV-like shape is for import, export, examples, and user documentation; it is not the internal transport between Blocks.

### Payload

Payload is the user-facing name for the JSON Message path. Internally it uses the current `JsonMessage` envelope:

```json
{
  "topic": "block/status",
  "payload": {
    "enabled": true
  },
  "timestamp": "2026-07-18T00:00:00Z",
  "correlationId": "optional-request-id"
}
```

Block documentation must define the expected `payload` object fields, required fields, optional fields, accepted unknown-field behavior, and output topics.

By default, Blocks that accept Payload input should be able to pass the incoming `JsonMessage` through to a Payload output when that behavior is appropriate for the Block. This must be configurable per Block, either in code or in Block settings. A Block README must state whether Payload pass-through is enabled and how to change it.

Image and movie file output Blocks keep image samples on the typed `Image2D` Fast Stream path. Use the `Image File Output` Block for image sequences or a deliberately overwritten single image. Use `Movie File Output` with a stable frame size and a configured OpenCV codec for video recording; use its JSON Message Payload port for runtime settings and Start/Stop commands. See ADR 0009.

## Visual rules

Fast Stream and Payload must be distinguishable without relying only on color.

| Family | Port color | Port shape | Label | Connection line |
|---|---|---|---|---|
| Fast Stream | Blue | Circle | `S` | Solid |
| JSON Message (user-facing Payload) | Orange | Diamond | `J` | Dashed |

Tooltips should include the port name, direction, data family, and schema summary when available.

Each Node Library item and placed canvas Block has an information button. It is keyboard accessible and displays the Block description plus each input and output's data family, detailed schema, and description.

## Connection rules

Connections are directed from an output port to an input port. Fast Stream ports can connect only to Fast Stream ports. Payload ports can connect only to Payload ports.

One output may fan out to multiple input ports on multiple downstream Blocks. A flexible output may fan out only when every connection selects the same supported schema. The runtime delivers each emitted packet to every matching outgoing connection.

The MVP Flow remains a directed acyclic graph. Cycles are rejected during validation.

## Block-local documentation

Create a `README.md` in a Block directory when the Block has any non-trivial port schema, settings, timing behavior, numerical behavior, or Payload contract. The README should include:

1. Responsibility in one sentence.
2. Port table with IDs, directions, data families, required flags, and schemas.
3. Common and Block-specific settings.
4. Runtime behavior and lifecycle notes.
5. Payload input and output examples when applicable.
6. Fast Stream timing, units, and channel behavior when applicable.
7. Validation and test expectations.

See `Blocks/TestSignalTS/README.md` for the first template-style Block specification.
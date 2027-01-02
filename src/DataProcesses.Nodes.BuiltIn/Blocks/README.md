# Built-in Block layout

Human-facing Block behavior, common placed-Block settings, port appearance, and connection rules are defined in [../NodeBlockSpecification.md](../NodeBlockSpecification.md). Keep this layout guide focused on repository organization and per-Block ownership.

Each built-in Block has one self-contained directory under `Blocks/<BlockName>/`. A Block is one user-visible processing unit in the Flow Editor; its runtime implementation continues to use the public `INode` contract.

| File or directory | Required | Responsibility |
|---|---:|---|
| `<BlockName>Block.cs` | Yes | Stable type ID, port IDs, display metadata, category, and port contract. |
| `<BlockName>Node.cs` | Yes | Runtime processing logic; implement `INode`. |
| `<BlockName>NodeFactory.cs` | Yes | Create runtime instances and expose the Block definition. |
| `<BlockName>Settings.cs` | When needed | Immutable settings model and validation. |
| `icon.png` | Recommended | 64 x 64 PNG icon shown in the Node Library and on placed canvas Blocks. |
| `README.md` | Yes | Document port schema, settings, signal-processing, Payload, and interoperability behavior. See template below. |
| `Resources/` | When needed | Block-local localization keys or non-code assets. |

Mirror the same structure under `tests/DataProcesses.Nodes.BuiltIn.Tests/Blocks/<BlockName>/`. Keep tests deterministic and use synthetic data only.

When adding or changing a Block, write a user-facing Block description and a specific description for every port. Verify these descriptions appear in the Node Library tooltip and information button and on the placed node's information button. Add localized, detailed instructions to the application's Help view and a matching page under `docs/`; keep the Block-local README synchronized and cover the contract/help content in tests.

For single-schema time-series Blocks, use the `TS` suffix for `TimeSeries1D` (timestamp or nominal-period timing, such as Arduino `millis,data` input) and the `FS` suffix for `FixedRateTimeSeries1D` (exact `SampleRateHertz`, such as 44.1 kHz audio). Unified schema-preserving wave processors use descriptive names instead; see ADR 0012. TS and FS ports do not connect to each other; see ADR 0005. Keep existing type IDs such as `dataprocesses.filter.filter-st` unchanged when renaming. If a persisted type ID itself must change, such as the spelling fix from `hart-rate` to `heart-rate`, keep the old ID as a `LegacyTypeId` constant and register it in `BuiltInNodePlugin.LegacyTypeIdAliases`; `ProjectFileService` rewrites aliased IDs when a project is loaded, and the next save persists the current ID.

## README Template

Create a Block-local `README.md` for every Block. For simple Blocks, keep sections concise; for complex Blocks, include full details for ports, schema, settings, timing, numerical behavior, and interoperability. Use [TestSignalTS/README.md](TestSignalTS/README.md) as the reference template.

```markdown
# <BlockName> Block

<One-sentence summary of what this Block does.>

## Presentation

| Field | Value |
|---|---|
| Title | `<TypeId short name>` |
| Subtitle | `<Optional short descriptor>` |
| Icon | `icon.png`, 64 x 64 PNG source rendered at 32 x 32 in the Node Library and 28 x 28 on the canvas. |

## Dashboard

<If this Block supports dashboard display, describe default settings and output format.>

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `<port-id>` | Input/Output | Fast Stream/JSON Message | Yes/No | <Brief description of data schema>. |

## Settings

Block-specific settings use this JSON shape:

```json
{ ... }
```

| Field | Type | Default | Notes |
|---|---|---|---|
| `field` | type | value | Description. |

## Payload input / output

<If applicable, describe JsonMessage envelope structure and field semantics.>

## Fast Stream output / processing

<If applicable, describe frame structure, schema, channel names, and timing semantics.>
```

## Initial catalog

`BuiltInNodePlugin` explicitly registers the initial catalog below. The entries are contract-level runtime implementations; they do not imply that a corresponding Flow Editor or Dashboard visual component is already available.

| Directory | Type ID | Current role |
|---|---|---|
| `CsvInput/` | `dataprocesses.input.csv` | CsvIn: CSV source that reads `millis,CH1...` records from file or COM input and emits per-channel Fast Stream outputs as `millis,value`. |
| `SerialInput/` | `dataprocesses.input.serial-st` | Unified serial CSV source with Inspector-selected TS or Vector output. |
| `SerialOut/` | `dataprocesses.output.serial` | Serial output for numeric CSV rows, JSON arrays, and JSON Message envelopes; shares a COM connection with SerialIn. |
| `BleInput/` | `dataprocesses.input.ble` | Single BLE GATT source. The connected receiver selects TS, fixed-rate FS, or Numeric Vector output; the Block retains common device settings and the selected mode's format settings. |
| `BleNotify/` | `dataprocesses.input.ble-notify` | BLE notification receiver with Payload-controlled start and stop. |
| `BleOut/` | `dataprocesses.output.ble` | Writes numeric and JSON lines to a BLE UART-style writable characteristic. |
| `CameraInputImage/` | `dataprocesses.input.camera-image` | CameraIn: Camera/Movie source with JSON `mode`, `play`, `getCameraInfo`, `setCameraNo`, AutoGain/WB controls, status JSON, and RGB24 image output. |
| `MovieInputImage/` | `dataprocesses.input.movie-image` | MovieIn: standalone movie source emitting RGB24 frames at a configured FPS while JSON `isPlay` is true. |
| `UVCameraInputImage/` | `dataprocesses.input.uv-camera-image` | UVCameraIn: UV camera source emitting RGB24 frames while JSON `isPlay` is true. |
| `MicInputFS/` | `dataprocesses.input.mic-fs` | MicIn: Windows default microphone source with configurable sample rate and Stereo/Left/Right Fast Stream output. |
| `AudioOutFS/` | `dataprocesses.output.audio-fs` | AudioOut: WASAPI fixed-rate audio playback with Dashboard mute/record controls and Inspector-selected WAV folder/prefix. |
| `MqttIn/` | `dataprocesses.input.mqtt-in` | MqttIn: MQTT subscription source that parses broker payloads as JSON and emits `JsonMessage` packets. |
| `MqttOut/` | `dataprocesses.output.mqtt-out` | MqttOut: publishes JSON Message payloads to an MQTT broker with configurable topic, QoS, and retain behavior. |
| `MqttBroker/` | `dataprocesses.communication.mqtt-broker` | Unauthenticated test MQTT broker with JSON Message debug output. |
| `TestSignalOutput/` | `dataprocesses.test-signal` | TestSignal: test signal source with Inspector-selectable TS, FS, Vector and Image output. |
| `Trigger/` | `dataprocesses.trigger` | Payload source that emits configured values on manual action, execution start, and periodic timing. |
| `WaveFrequencyFilter/` | `dataprocesses.filter.filter-st` | TS/FS frequency filter; the former FilterFS ID migrates to this Block. |
| `WaveMovingAverage/` | `dataprocesses.filter.moving-average` | TS/FS moving average with a sample-count or elapsed-time window. |
| `FastFourierTransform/` | `dataprocesses.analysis.fft` | Legacy implementation; saved FFT nodes migrate to unified FFT. Its direct transform is also used for non-power-of-two vectors. |
| `FftFS/` | `dataprocesses.analysis.fft-fs` | Legacy implementation; saved FFT_FS nodes migrate to unified FFT in FS mode. |
| `FftTS/` | `dataprocesses.analysis.fft-st` | Unified `FFT`: Wave, fixed-rate FS, numeric vector, or numeric matrix magnitude analysis. |
| `Wavelet/` | `dataprocesses.analysis.wavelet` | Haar DWT of a Wave, fixed-rate FS, numeric vector, or numeric matrix. |
| `CdTimeResolvedMethodTS/` | `dataprocesses.analysis.cd-time-resolved-method-st` | Fast Stream central-difference processor that emits a time-resolved numeric vector. |
| `HeartRateTS/` | `dataprocesses.analysis.heart-rate-st` (legacy alias `hart-rate-st`) | Wave2HeartRate: waveform peak detector with selectable JSON or Stream BPM output. |
| `HeartRateImage/` | `dataprocesses.analysis.heart-rate-image` (legacy alias `hart-rate-image`) | Image2HeartRate: image rPPG with selectable JSON/Stream BPM or POS waveform. |
| `HumansImage/` | `dataprocesses.analysis.humans-image` | Image2FaceCount: experimental skin-color face-candidate count from image frames. |
| `FpsMeasurement/` | `dataprocesses.analysis.fps-measurement` | FpsMeasurement: frames per second at which image frames arrive, averaged over the last second or taken from the previous-image interval for slower rates. |
| `Image2Breath/` | `dataprocesses.analysis.breath-image` | Experimental image-to-respiration estimator with Inspector-selected JSON rate, TS rate, or filtered TS waveform. |
| `Wave2Breath/` | `dataprocesses.analysis.breath-st` | Experimental waveform respiration estimator with selected JSON or Stream rate and optional JSON anomaly events. |
| `TextOutput/` | `dataprocesses.output.stream` | TextOut: unified TS, FS, or Vector Dashboard sink showing the current value (Debug mode: frame log) with Payload-controlled output limits. |
| `TextFileOutput/` | `dataprocesses.output.text-file` | TextFileOut: diagnostic UTF-8 text file sink with Append/New and Payload-controlled output limits. |
| `HeatmapOutput/` | `dataprocesses.output.vector-chart` | Fast Stream vector heatmap with a Dashboard display and RGB24 image output. |
| `ChartOutput/` | `dataprocesses.output.stream-chart-st` | ChartOut: unified TS/FS chart with up to 16 series, selectable in the Inspector and optionally on the Dashboard. |
| `ImageOutput/` | `dataprocesses.output.image` | ImageOut: Dashboard image preview sink; no separate window. |
| `ImageFileOutput/` | `dataprocesses.output.image-file` | ImageFileOut: OpenCV `imwrite` sink with numbered image-sequence output or explicit single-file overwrite mode. |
| `MovieFileOutput/` | `dataprocesses.output.movie-file` | MovieFileOut: OpenCV `VideoWriter` sink with Inspector auto-start, Payload Start/Stop control, and explicit overwrite protection. |
| `PythonOutput/` | `dataprocesses.output.python` | PythonOut: typed Fast Stream/JSON boundary that emits deferred-delivery status; it does not launch Python yet. |
| `PayloadOutput/` | `dataprocesses.output.payload` | Debug-oriented Payload sink that appends timestamped entries for dashboard inspection. |
| `CsvOutput/` | `dataprocesses.output.csv` | CsvOut: Fast Stream CSV sink that writes configured spans and tagged channels. |

`BleInputTS/`, `BleInputFS/`, and `BleInputVector/` contain the established typed runtime adapters reused internally by the unified `BleInput` node. Their retired type IDs are migrated when a saved project is loaded and are not registered as separate Node Library entries.

`SerialInputTS/` and `SerialInputVector/` are typed adapters reused by Serial Input.
The former Vector type ID and port are migrated on project load.

The retired `StreamOutputFS` and `StreamOutputVector` type IDs migrate to
`TextOutput`; its retained type ID was previously used by StreamOutputTS.

The retired `StreamChartFS` type ID migrates to `ChartOutput`; the former
`StreamChartTS` type ID is retained by ChartOutput.

MovieIn and UVCameraIn remain separate selectable Blocks for existing Flows and direct use. CameraIn (`CameraInputImage/`) additionally offers camera and movie source modes through one node.

## Adding a Block

1. Create `Blocks/<BlockName>/` using a PascalCase name such as `LowPassFilter`, `FastFourierTransform`, or `PythonOutput`.
2. Define the stable `TypeId` and typed ports in `<BlockName>Block.cs` before writing processing logic.
3. Implement the runtime node and factory within the same directory.
4. Add the factory to `BuiltInNodePlugin` so the Block is discoverable.
5. Add mirrored tests, documentation, and localization resources as applicable.
6. Run the Release build and complete test suite.

Do not place implementation files directly under `DataProcesses.Nodes.BuiltIn`. That project root is reserved for the built-in plugin catalog and project-level composition.

# BleIn Block

Reads BLE GATT notifications and emits typed Fast Stream data. The connected receiver selects timestamped time series (TS), fixed-rate time series (FS), or Numeric Vector output.

## Presentation

| Field | Value |
|---|---|
| Title | `BleIn` |
| Subtitle | `BLE GATT` |
| Icon | Reuses the existing BLE input icon. |

BleIn is not shown on the Dashboard by default. Choose a compatible receiver to select the output schema.

## Ports

| ID | Direction | Family | Required | Schema |
|---|---|---|---:|---|
| `data` | Output | Fast Stream | No | `TimeSeries1D`, `FixedRateTimeSeries1D`, or `NumericVector1D`; the connected input selects one schema for this output. |

## Settings

Settings are persisted on the placed node and take effect on the next run.

| Field | Type | Default | Notes |
|---|---|---|---|
| `deviceId` | string | empty | BLE device identifier. |
| `deviceName` | string | empty | Display name for the selected device. |
| `autoConnect` | boolean | `true` | Reconnect preference for the selected device. |
| `serviceUuid` | UUID | Nordic UART Service UUID | GATT service to subscribe to. |
| `notifyCharacteristicUuid` | UUID | Nordic UART TX notify characteristic UUID | Notification characteristic. |
| `channelCount` | integer | `2` | TS/FS numeric channel count; valid range 1-16. |
| `timeoutMilliseconds` | integer | `5000` | Notification inactivity timeout; valid range 1-600000. |
| `sampleRateHertz` | integer | `1000` | FS rate metadata; valid range 1-1000000. It does not configure the peripheral. |
| `format` | `Csv` / `Binary` | `Csv` | FS notification format. |
| `numericType` | enum | `Float32` | Binary FS encoding: `Int16`, `Int32`, `Float32`, or `Float64`. |
| `byteOrder` | enum | `LittleEndian` | Binary FS byte order. |

The Inspector scans and selects BLE devices, persists the device identifier and name, and can restore the Nordic UART UUIDs. FS-only settings are used when an FS receiver is connected; binary controls are shown only for Binary format.

## Output behavior

- **TS:** Receives UTF-8 CSV notifications in `millis,data1,data2,...` form. `millis` is relative device time; the first row anchors to host receipt time. Channel names are `data1` through `dataN`.
- **FS:** Receives CSV or headerless binary notifications and emits fixed-rate frames. The configured integer rate is authoritative. CSV timestamps and binary sample-index timing follow the established BLE FS parsing rules; no resampling or missing-value insertion occurs.
- **Numeric Vector:** Receives UTF-8 CSV notifications in `millis,x,y,z` form and emits one timestamped `[x,y,z]` vector per row.

CSV is accepted only at this device boundary. Between processing nodes, output remains typed Fast Stream data; it is not serialized as CSV or JSON.

Each run resets parser and timing state. Stopping or cancellation unsubscribes from BLE notifications; parsing, timeout, and transport failures are reported rather than converted to successful completion. Physical BLE access currently requires the Windows target.

## Compatibility

The previous `dataprocesses.input.ble-st`, `dataprocesses.input.ble-fs`, and `dataprocesses.input.ble-vector` IDs are migrated to `dataprocesses.input.ble` when loading a saved project. The migration maps the old output port to `data` and preserves the corresponding schema on each connection. Existing settings keys are retained.

The default name `BLE Input` is migrated to `BleIn`; custom names, settings, and connections are preserved.

See the [BleIn user guide](../../../../docs/ble-in.md) for setup and usage.

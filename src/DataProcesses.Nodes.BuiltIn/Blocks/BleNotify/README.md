# BleNotify

Receives BLE GATT notifications using the same device settings and TS/FS/Vector decoders as BleIn, with JSON Message Start/Stop control.

| Port | Direction | Family | Schema |
|---|---|---|---|
| `payload` | Input | JSON Message | Object with `command`: `Start` or `Stop` |
| `data` | Output | Fast Stream | TS, FS or Numeric Vector selected by the connected input |

`startOnFlowStart` defaults to true. Stop unsubscribes; Start creates a new receiver and resets decoder and timing state. Repeated commands are idempotent. Runtime errors are reported by the Flow. BLE hardware access currently requires Windows.

See the [user guide](../../../../docs/ble-notify.md) and [BleIn reference](../BleInput/README.md) for shared settings.

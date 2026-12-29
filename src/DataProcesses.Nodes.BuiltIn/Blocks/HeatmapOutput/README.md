# HeatmapOutput

Displays a numeric vector as an intensity-over-time heatmap and emits its image.
The existing StreamChartVector renderer and persisted type ID are retained.

| Port | Direction | Family | Schema |
|---|---|---|---|
| `input` | Input | Fast Stream | `NumericVector1D`; one vector per time slice |
| `image` | Output | Fast Stream | `Image2D`; RGB24 rendered heatmap after each input |

Image width is 640 pixels and height is the number of displayed vector elements,
up to 512. Image sequence number and timestamp are taken from the input vector.
The Dashboard pause control freezes only the display; it does not stop image output.
The color map, intensity range, interpolation and time window settings are the
same as [StreamChartVector](../StreamChartVector/README.md).

Saved StreamChartVector nodes keep their type ID, input port and settings; the
new image port is additive.

The renderer's history lasts for one FlowRunner execution. The Dashboard maintains
its own history across desktop run iterations, so output and Dashboard histories
may differ. Each input produces a full RGB image; FlowRunner currently retains
emitted packets until execution ends, which can use substantial memory for long
or high-rate runs.

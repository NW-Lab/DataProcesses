# HeatmapOutput node

HeatmapOutput renders numeric vectors as a time-varying heatmap. Time runs
horizontally, the vector element index runs vertically, and color represents
the value. The Inspector controls the color map, range, interpolation and visible
time span.

| Port | Direction | Data |
|---|---|---|
| Vector | Input | `NumericVectorFrame` |
| Image | Output | RGB24 `ImageFrame` after each vector |

Find HeatmapOutput under Basic Process / Signal Analysis. Connect Image to ImageOut
for a separate window, or to ImageFileOut or MovieFileOut to save rendered frames. The image is 640 pixels wide and
has up to 512 rows. Dashboard pause does not stop image output.

Existing StreamChartVector nodes retain their saved type ID, input connection,
and settings; the image output is additive.

The image output history is reset for each FlowRunner execution. The Dashboard
maintains its own display history, so in the current repeated-run desktop model
the image output may show a shorter history than the Dashboard. Each input
generates a full RGB image and the current FlowRunner retains emitted packets
until the execution ends; long or high-rate runs can therefore use substantial
memory.

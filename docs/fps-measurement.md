# FpsMeasurement

FpsMeasurement measures how many image frames per second reach the node and
outputs that rate as a Fast Stream. It appears in the Node Library under
**Image Analysis**.

## Typical use

To check why a continuous CameraIn preview looks slow, connect the CameraIn
image output to both ImageOut and FpsMeasurement. Then connect the FPS output to
ChartOut or TextOut and run the Flow.

## Ports

| Port | Direction | Data | Description |
| --- | --- | --- | --- |
| `image-in` (Image In) | Input | Fast Stream, `ImageFrame` | Frames to measure. Any pixel format is accepted; only the arrival time is used. |
| `fps` (FPS) | Output | Fast Stream, time series | One sample per received image, containing the frames per second over the last second, or from the interval since the previous image when none arrived within that second. The channel is named `fps`. |

## Behavior

- The node records a monotonic arrival time for each image. The output is
  `(retained arrivals - 1) / (newest arrival - oldest retained arrival)`.
- Arrivals older than one second are discarded, but the previous arrival is
  always kept. At 1 FPS or faster the value is therefore the average over the
  last second. When no earlier image arrived within that second, the value is
  calculated from the interval since the previous image, so slower rates are
  still measured. For example, images 4 seconds apart give 0.25 FPS.
- The first frame after the Flow starts produces no output.
- The output frame uses the image timestamp, or the image sequence number as
  nanoseconds when no timestamp is supplied.
- Measurement restarts whenever the Flow starts or stops.

The value is the arrival rate at this node. It includes the camera frame rate
and any upstream processing delays, but it does not measure how often the
Dashboard repaints the image.

The node has no settings.

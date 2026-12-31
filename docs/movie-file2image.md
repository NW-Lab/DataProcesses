# MovieIn

MovieIn reads a local movie and outputs resized RGB24 ImageFrames at the configured FPS, looping at the end. Set the path, dimensions and FPS in the Inspector. An optional JSON Message with boolean `isPlay` starts or stops playback.

Existing `MovieInputImage` type and port IDs and settings remain unchanged. Default `MovieInputImage` and `MovieFile2Image` node and Dashboard widget titles migrate to `MovieIn`; custom names are preserved.

See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/MovieInputImage/README.md) for details.

# MovieFile2Image

MovieFile2Image reads a local movie and outputs resized RGB24 ImageFrames at the configured FPS, looping at the end. Set the path, dimensions and FPS in the Inspector. An optional JSON Message with boolean `isPlay` starts or stops playback.

Existing `MovieInputImage` type and port IDs and settings remain unchanged. Default node and Dashboard widget titles migrate to `MovieFile2Image`; custom names are preserved.

See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/MovieInputImage/README.md) for details.

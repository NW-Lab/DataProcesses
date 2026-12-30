# UVCamera2Image

UVCamera2Image captures RGB24 ImageFrames from a UV camera accessible by camera index. An optional JSON Message with boolean `isPlay` starts or stops capture. Requested and actual dimensions can differ; cameras without a UVC interface may not be accessible this way.

Existing `UVCameraInputImage` type and port IDs and settings remain unchanged. Default node and Dashboard widget titles migrate to `UVCamera2Image`; custom names are preserved.

See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/UVCameraInputImage/README.md) for details.

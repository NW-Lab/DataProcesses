# UVCameraIn

UVCameraIn captures RGB24 ImageFrames from a UV camera accessible by camera index. An optional JSON Message with boolean `isPlay` starts or stops capture. Requested and actual dimensions can differ; cameras without a UVC interface may not be accessible this way.

Existing `UVCameraInputImage` type and port IDs and settings remain unchanged. Default `UVCameraInputImage` and `UVCamera2Image` node and Dashboard widget titles migrate to `UVCameraIn`; custom names are preserved.

See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/UVCameraInputImage/README.md) for details.

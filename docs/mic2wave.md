# MicIn

MicIn captures audio from the Windows default recording device via WASAPI. It has no inputs and outputs 4096-sample fixed-rate Fast Stream frames with timing and sample-rate metadata. The Inspector selects an 8,000–192,000 Hz sample rate and Stereo, Left or Right; a mono device produces one mono channel.

Existing `MicInputFS` type and port IDs and settings remain unchanged. Default `MicInputFS` and `Mic2Wave` node and widget titles migrate to `MicIn`; custom names are preserved.

See the [Block reference](../src/DataProcesses.Nodes.BuiltIn/Blocks/MicInputFS/README.md) for details.

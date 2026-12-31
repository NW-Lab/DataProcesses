# AudioOut

AudioOut (formerly Wave2Audio) plays fixed-rate mono or stereo Fast Stream frames through the Windows
default audio output and can record them as WAV. Each frame requires an integer
sample rate between 8,000 and 192,000 Hz and equal-length channels. Timed TS
input is not supported or automatically resampled.

The Dashboard controls playback mute and recording start/stop; muting does not
stop recording. Set the WAV folder and file-name prefix in the Inspector.

Existing AudioOutFS Flows retain their type ID, input port, and settings. Default
node and associated dashboard widget names migrate on load; custom names remain.

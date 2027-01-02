# Image2FaceCount

Image2FaceCount appears in the Node Library under **Image Analysis**.

Image2FaceCount counts skin-colored connected regions that meet size, aspect-ratio,
and fill-ratio thresholds. It is an experimental heuristic, not a validated face
detector: results can include false positives and missed faces.

Input is an RGB24 or RGBA32 image; Gray8 produces zero. Each image yields a
one-sample time-series frame with the candidate count. The frame uses the image
timestamp, or its sequence number as nanoseconds when no timestamp is supplied.

Existing HumansImage Flows retain their type ID, ports, `humans-count` output
channel, and settings. The default node name is updated on load; custom names
remain unchanged.

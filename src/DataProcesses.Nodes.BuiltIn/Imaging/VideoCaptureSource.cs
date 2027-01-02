using OpenCvSharp;

namespace DataProcesses.Nodes.BuiltIn.Imaging;

/// <summary>
/// Keeps a camera or movie file open between frames. Reopening a camera takes far longer than one frame,
/// and seeking a compressed movie for every frame is similarly slow.
/// </summary>
internal sealed class VideoCaptureSource : IDisposable
{
    private readonly object gate = new();
    private VideoCapture? capture;
    private object? openKey;
    private long nextFrameIndex;

    /// <param name="key">Reopens the device when the requested settings differ from the open ones.</param>
    public bool TryReadCamera(int deviceIndex, object key, Action<VideoCapture> configure, Mat frame)
    {
        lock (gate)
        {
            if (!TryOpen(key, () => new VideoCapture(deviceIndex), configure))
            {
                return false;
            }

            return TryRead(frame);
        }
    }

    public bool TryReadFileFrame(string path, long frameIndex, Mat frame)
    {
        lock (gate)
        {
            if (!TryOpen(path, () => new VideoCapture(path), configure: null))
            {
                throw new InvalidOperationException($"Unable to open movie file '{path}'.");
            }

            if (frameIndex != nextFrameIndex)
            {
                capture!.Set(VideoCaptureProperties.PosFrames, frameIndex);
            }

            nextFrameIndex = frameIndex + 1;
            return TryRead(frame);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            Close();
        }
    }

    private bool TryOpen(object key, Func<VideoCapture> open, Action<VideoCapture>? configure)
    {
        if (capture is not null && key.Equals(openKey))
        {
            return true;
        }

        Close();
        var opened = open();
        if (!opened.IsOpened())
        {
            opened.Dispose();
            return false;
        }

        configure?.Invoke(opened);
        capture = opened;
        openKey = key;
        return true;
    }

    private bool TryRead(Mat frame)
    {
        if (capture!.Read(frame) && !frame.Empty())
        {
            return true;
        }

        // End of file or a disconnected device: the next read starts from a fresh handle.
        Close();
        return false;
    }

    private void Close()
    {
        capture?.Dispose();
        capture = null;
        openKey = null;
        nextFrameIndex = 0;
    }
}

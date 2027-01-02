using DataProcesses.Nodes.BuiltIn.Imaging;

using OpenCvSharp;

namespace DataProcesses.Nodes.BuiltIn.Tests;

public sealed class VideoCaptureSourceTests
{
    [Fact]
    public void TryReadFileFrame_ReadsSequentialAndRepositionedFrames()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dataprocesses-{Guid.NewGuid():N}.avi");
        try
        {
            using (var writer = new VideoWriter(path, FourCC.MJPG, 10, new Size(32, 32)))
            {
                foreach (var level in new[] { 20, 100, 180 })
                {
                    using var image = new Mat(32, 32, MatType.CV_8UC3, Scalar.All(level));
                    writer.Write(image);
                }
            }

            using var source = new VideoCaptureSource();
            using var frame = new Mat();
            foreach (var (index, level) in new[] { (0, 20), (1, 100), (2, 180), (0, 20) })
            {
                Assert.True(source.TryReadFileFrame(path, index, frame));
                Assert.InRange(Cv2.Mean(frame).Val0, level - 8, level + 8);
            }

            Assert.False(source.TryReadFileFrame(path, 3, frame));
        }
        finally
        {
            File.Delete(path);
        }
    }
}

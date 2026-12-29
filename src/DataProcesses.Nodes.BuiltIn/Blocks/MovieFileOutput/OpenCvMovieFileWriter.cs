using OpenCvSharp;

using DataProcesses.Nodes.BuiltIn.Imaging;
using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Blocks.MovieFileOutput;

internal sealed class OpenCvMovieFileWriter : IMovieFileWriter
{
    private readonly VideoWriter writer;

    private OpenCvMovieFileWriter(VideoWriter writer)
    {
        this.writer = writer;
    }

    public static IMovieFileWriter Create(MovieFileOutputSettings settings, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate(requireFilePath: true);
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Movie frame dimensions must be positive.");
        }

        var writer = new VideoWriter(
            settings.FilePath,
            FourCC.FromString(settings.FourCc),
            settings.FramesPerSecond,
            new Size(width, height),
            isColor: true);

        if (!writer.IsOpened())
        {
            writer.Dispose();
            throw new IOException($"OpenCV could not open movie file '{settings.FilePath}' with FourCC '{settings.FourCc}'.");
        }

        return new OpenCvMovieFileWriter(writer);
    }

    public void Write(ImageFrame image)
    {
        ArgumentNullException.ThrowIfNull(image);
        using var bgr = OpenCvImageFrameConverter.ToBgrMat(image);
        writer.Write(bgr);
    }

    public void Dispose()
    {
        writer.Dispose();
    }
}

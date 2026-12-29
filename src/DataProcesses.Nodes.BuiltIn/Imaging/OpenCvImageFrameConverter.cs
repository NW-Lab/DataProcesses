using OpenCvSharp;

using DataProcesses.Plugin.Abstractions;

namespace DataProcesses.Nodes.BuiltIn.Imaging;

internal static class OpenCvImageFrameConverter
{
    public static Mat ToBgrMat(ImageFrame image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Width <= 0 || image.Height <= 0)
        {
            throw new ArgumentException("OpenCV image conversion requires non-zero dimensions.", nameof(image));
        }

        var (matType, conversionCode) = image.PixelFormat switch
        {
            ImagePixelFormat.Gray8 => (MatType.CV_8UC1, ColorConversionCodes.GRAY2BGR),
            ImagePixelFormat.Rgb24 => (MatType.CV_8UC3, ColorConversionCodes.RGB2BGR),
            ImagePixelFormat.Rgba32 => (MatType.CV_8UC4, ColorConversionCodes.RGBA2BGR),
            _ => throw new ArgumentOutOfRangeException(nameof(image), image.PixelFormat, "Unsupported image pixel format."),
        };

        using var source = Mat.FromPixelData(
            image.Height,
            image.Width,
            matType,
            image.PixelsInterleaved.ToArray());
        var bgr = new Mat();
        try
        {
            Cv2.CvtColor(source, bgr, conversionCode);
            return bgr;
        }
        catch
        {
            bgr.Dispose();
            throw;
        }
    }
}

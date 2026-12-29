using OpenCvSharp;

using DataProcesses.Plugin.Abstractions;
using DataProcesses.Nodes.BuiltIn.Imaging;

namespace DataProcesses.Nodes.BuiltIn.Blocks.ImageOutput;

/// <summary>
/// Displays incoming images in an OpenCV window and retains a bounded Dashboard preview.
/// </summary>
public sealed class ImageOutputNode : INode
{
    public const int MaximumPreviewBytes = 262_144;

    private readonly object gate = new();
    private readonly string nodeId;
    private readonly Action<string, ImageFrame, ImageOutputSettings, bool> showImage;
    private readonly Action<string>? destroyWindow;
    private ImageOutputSettings settings;
    private bool isInitialized;
    private string? openedWindowName;
    private ImageOutputSettings? openedWindowSettings;

    public ImageOutputNode(
        string nodeId,
        ImageOutputSettings settings,
        Action<string, ImageFrame, ImageOutputSettings, bool>? showImage = null,
        Action<string>? destroyWindow = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        this.nodeId = nodeId;
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.settings.Validate();
        this.showImage = showImage ?? ShowWithOpenCv;
        this.destroyWindow = destroyWindow ?? (showImage is null ? DestroyOpenCvWindow : null);
    }

    public NodeDefinition Definition => ImageOutputBlock.Definition;

    public ImageOutputSettings Settings
    {
        get
        {
            lock (gate)
            {
                return settings;
            }
        }
    }

    public ImageOutputSnapshot? LatestSnapshot { get; private set; }

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(context);
        isInitialized = true;
        return ValueTask.CompletedTask;
    }

    public ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);
        cancellationToken.ThrowIfCancellationRequested();

        if (!isInitialized)
        {
            throw new InvalidOperationException("The node must be initialized before it receives packets.");
        }

        if (string.Equals(inputPortId, ImageOutputBlock.PayloadInputPortId, StringComparison.Ordinal))
        {
            if (packet is not JsonMessage message)
            {
                throw new ArgumentException("Image Output Payload input accepts JSON Message packets only.", nameof(packet));
            }

            ApplyPayload(message.Payload);
            return ValueTask.CompletedTask;
        }

        if (!string.Equals(inputPortId, ImageOutputBlock.InputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not ImageFrame image)
        {
            throw new ArgumentException("Image Output accepts ImageFrame packets only.", nameof(packet));
        }

        if (image.Width == 0 || image.Height == 0)
        {
            throw new ArgumentException("Image Output requires images with non-zero width and height.", nameof(packet));
        }

        lock (gate)
        {
            var windowName = ResolveWindowName(settings);
            if (openedWindowName is not null
                && (!string.Equals(openedWindowName, windowName, StringComparison.Ordinal)
                    || openedWindowSettings != settings))
            {
                CloseWindow();
            }

            showImage(windowName, image, settings, openedWindowName is null);
            openedWindowName = windowName;
            openedWindowSettings = settings;

            LatestSnapshot = new ImageOutputSnapshot(
                image.Name,
                image.Width,
                image.Height,
                image.PixelFormat,
                image.PixelsInterleaved.Length,
                BuildPreview(image.PixelsInterleaved),
                image.SequenceNumber,
                image.Timestamp);
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            CloseWindow();
        }

        return ValueTask.CompletedTask;
    }

    private void ApplyPayload(System.Text.Json.JsonElement payload)
    {
        lock (gate)
        {
            var updatedSettings = settings.ApplyPayload(payload);
            if (updatedSettings == settings)
            {
                return;
            }

            settings = updatedSettings;
            CloseWindow();
        }
    }

    private string ResolveWindowName(ImageOutputSettings currentSettings)
    {
        return string.IsNullOrWhiteSpace(currentSettings.WindowName)
            ? $"Image Output ({nodeId})"
            : currentSettings.WindowName;
    }

    private void CloseWindow()
    {
        if (openedWindowName is not null)
        {
            destroyWindow?.Invoke(openedWindowName);
            openedWindowName = null;
            openedWindowSettings = null;
        }
    }

    private static ReadOnlyMemory<byte> BuildPreview(ReadOnlyMemory<byte> source)
    {
        if (source.Length <= MaximumPreviewBytes)
        {
            return source;
        }

        return source.Span[..MaximumPreviewBytes].ToArray();
    }

    private static void ShowWithOpenCv(
        string windowName,
        ImageFrame image,
        ImageOutputSettings settings,
        bool configureWindow)
    {
        if (configureWindow)
        {
            var flags = settings.WindowMode == ImageOutputWindowMode.Normal
                ? WindowFlags.Normal
                : WindowFlags.AutoSize;
            Cv2.NamedWindow(windowName, flags);
            if (settings.WindowMode == ImageOutputWindowMode.Normal)
            {
                Cv2.ResizeWindow(windowName, settings.WindowWidth, settings.WindowHeight);
            }
        }

        using var bgr = OpenCvImageFrameConverter.ToBgrMat(image);
        Cv2.ImShow(windowName, bgr);
        _ = Cv2.WaitKey(1);
    }

    private static void DestroyOpenCvWindow(string windowName)
    {
        Cv2.DestroyWindow(windowName);
        _ = Cv2.WaitKey(1);
    }
}



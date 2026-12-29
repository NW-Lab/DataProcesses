using System.Collections.Concurrent;
using System.Text.Json;

using DataProcesses.Plugin.Abstractions;

using OpenCvSharp;

namespace DataProcesses.Nodes.BuiltIn.Blocks.CameraInputImage;

public sealed class CameraInputImageNode : INode
{
    private static readonly ConcurrentDictionary<string, CameraRuntimeState> RuntimeStateByNodeId = new(StringComparer.Ordinal);

    private readonly string nodeId;
    private readonly CameraInputImageSettings settings;
    private readonly Func<DateTimeOffset> getTimestamp;
    private readonly Func<int, int, int, double, bool, bool, double, CancellationToken, ImageFrame> captureImage;
    private readonly Func<string, long, int, int, CancellationToken, ImageFrame?> readMovieFrame;
    private INodeContext? context;

    public CameraInputImageNode(
        string nodeId,
        CameraInputImageSettings settings,
        Func<int, int, int, double, bool, bool, double, CancellationToken, ImageFrame>? captureImage = null,
        Func<DateTimeOffset>? getTimestamp = null,
        Func<string, long, int, int, CancellationToken, ImageFrame?>? readMovieFrame = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        this.nodeId = nodeId;
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.settings.Validate();
        this.captureImage = captureImage ?? CaptureImage;
        this.getTimestamp = getTimestamp ?? (() => DateTimeOffset.UtcNow);
        this.readMovieFrame = readMovieFrame ?? ReadMovieFrame;
    }

    public NodeDefinition Definition => CameraInputImageBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        _ = GetRuntimeState();
        return ValueTask.CompletedTask;
    }

    public async ValueTask OnPacketAsync(string inputPortId, IDataPacket packet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(inputPortId);
        ArgumentNullException.ThrowIfNull(packet);

        if (!string.Equals(inputPortId, CameraInputImageBlock.TriggerInputPortId, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Unknown input port '{inputPortId}'.", nameof(inputPortId));
        }

        if (packet is not JsonMessage message)
        {
            throw new ArgumentException("CameraInputImage control input accepts JsonMessage packets only.", nameof(packet));
        }

        if (message.Payload.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var payload = message.Payload;
        var requestedMode = ReadOptionalString(payload, "mode");
        if (requestedMode is not null
            && requestedMode is not CameraInputImageBlock.CameraMode and not CameraInputImageBlock.MovieMode)
        {
            throw new ArgumentException("CameraInputImage payload field 'mode' must be Camera or Movie.", nameof(packet));
        }

        var requestedPlay = ReadOptionalString(payload, "play");
        if (requestedPlay is not null && requestedPlay is not "Play" and not "Stop")
        {
            throw new ArgumentException("CameraInputImage payload field 'play' must be Play or Stop.", nameof(packet));
        }

        var requestedAutoGain = ReadOptionalOnOff(payload, "autoGain");
        var requestedWhiteBalance = ReadOptionalOnOff(payload, "WB");
        var requestedWhiteBalanceTemperature = ReadOptionalDouble(payload, "whiteBalanceTemperature");
        if (requestedWhiteBalanceTemperature is < CameraInputImageSettings.MinimumWhiteBalanceTemperature
            or > CameraInputImageSettings.MaximumWhiteBalanceTemperature
            || requestedWhiteBalanceTemperature.HasValue && !double.IsFinite(requestedWhiteBalanceTemperature.Value))
        {
            throw new ArgumentOutOfRangeException(
                "whiteBalanceTemperature",
                requestedWhiteBalanceTemperature,
                $"CameraInputImage payload field 'whiteBalanceTemperature' must be between {CameraInputImageSettings.MinimumWhiteBalanceTemperature} and {CameraInputImageSettings.MaximumWhiteBalanceTemperature} K.");
        }

        var command = ReadOptionalString(payload, "command");
        int? requestedCameraNo = null;
        if (command is not null)
        {
            if (command is not "getCameraInfo" and not "setCameraNo")
            {
                throw new ArgumentException("CameraInputImage payload field 'command' must be getCameraInfo or setCameraNo.", nameof(packet));
            }

            if (command == "setCameraNo")
            {
                if (!payload.TryGetProperty("cameraNo", out var cameraNo)
                    || cameraNo.ValueKind != JsonValueKind.Number
                    || !cameraNo.TryGetInt32(out var parsedCameraNo)
                    || parsedCameraNo < 0)
                {
                    throw new ArgumentException("CameraInputImage setCameraNo requires a non-negative integer payload field 'cameraNo'.", nameof(packet));
                }

                requestedCameraNo = parsedCameraNo;
            }
        }

        var captureRequested = IsTriggerRequested(payload);
        var state = GetRuntimeState();
        var shouldEmitStatus = command is not null;
        lock (state)
        {
            if (requestedMode is not null && state.Mode != requestedMode)
            {
                state.Mode = requestedMode;
                state.NextMovieFrameIndex = 0;
                state.LastCaptureTimestamp = null;
                shouldEmitStatus = true;
            }

            if (requestedPlay is not null)
            {
                var isPlay = requestedPlay == "Play";
                if (state.IsPlay != isPlay)
                {
                    state.IsPlay = isPlay;
                    shouldEmitStatus = true;
                }
            }

            if (requestedCameraNo.HasValue && state.DeviceIndex != requestedCameraNo.Value)
            {
                state.DeviceIndex = requestedCameraNo.Value;
                shouldEmitStatus = true;
            }

            if (requestedAutoGain.HasValue && state.IsAutoGain != requestedAutoGain.Value)
            {
                state.IsAutoGain = requestedAutoGain.Value;
                shouldEmitStatus = true;
            }

            if (requestedWhiteBalance.HasValue && state.IsWhiteBalanceAuto != requestedWhiteBalance.Value)
            {
                state.IsWhiteBalanceAuto = requestedWhiteBalance.Value;
                shouldEmitStatus = true;
            }

            if (requestedWhiteBalanceTemperature.HasValue
                && state.WhiteBalanceTemperature != requestedWhiteBalanceTemperature.Value)
            {
                state.WhiteBalanceTemperature = requestedWhiteBalanceTemperature.Value;
                shouldEmitStatus = true;
            }
        }

        if (shouldEmitStatus)
        {
            await EmitStatusAsync(state, message.CorrelationId, cancellationToken).ConfigureAwait(false);
        }

        if (captureRequested)
        {
            var snapshot = GetSnapshot(state);
            await EmitSelectedImageAsync(snapshot, getTimestamp(), cancellationToken).ConfigureAwait(false);
        }
    }

    public async ValueTask StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = context ?? throw new InvalidOperationException("The node must be initialized before it starts.");

        var state = GetRuntimeState();
        var timestamp = getTimestamp();
        var shouldCapture = false;
        lock (state)
        {
            if (settings.ManualTriggerNonce > state.LastManualTriggerNonce)
            {
                state.LastManualTriggerNonce = settings.ManualTriggerNonce;
                shouldCapture = true;
            }

            if (state.IsPlay
                && (state.LastCaptureTimestamp is null
                    || timestamp - state.LastCaptureTimestamp.Value >= TimeSpan.FromSeconds(1.0 / settings.FramesPerSecond)))
            {
                shouldCapture = true;
            }
        }

        if (shouldCapture)
        {
            await EmitSelectedImageAsync(GetSnapshot(state), timestamp, cancellationToken).ConfigureAwait(false);
        }
    }

    public ValueTask StopAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    private CameraRuntimeState GetRuntimeState()
    {
        var state = RuntimeStateByNodeId.GetOrAdd(nodeId, static _ => new CameraRuntimeState());
        lock (state)
        {
            if (state.ExecutionSessionId != settings.ExecutionSessionId)
            {
                state.ExecutionSessionId = settings.ExecutionSessionId;
                state.Mode = settings.Mode;
                state.IsPlay = settings.IsPlay;
                state.DeviceIndex = settings.DeviceIndex;
                state.IsAutoGain = settings.IsAutoGain;
                state.IsWhiteBalanceAuto = settings.IsWhiteBalanceAuto;
                state.WhiteBalanceTemperature = settings.WhiteBalanceTemperature;
                state.NextMovieFrameIndex = 0;
                state.LastManualTriggerNonce = 0;
                state.LastCaptureTimestamp = null;
            }
        }

        return state;
    }

    private async ValueTask EmitSelectedImageAsync(
        CameraRuntimeSnapshot snapshot,
        DateTimeOffset timestamp,
        CancellationToken cancellationToken)
    {
        var initializedContext = context ?? throw new InvalidOperationException("The node must be initialized before it captures an image.");
        ImageFrame? image;
        if (snapshot.Mode == CameraInputImageBlock.MovieMode)
        {
            image = await Task.Run(
                () => readMovieFrame(
                    settings.MoviePath,
                    snapshot.NextMovieFrameIndex,
                    settings.MovieOutputWidth,
                    settings.MovieOutputHeight,
                    cancellationToken),
                cancellationToken).ConfigureAwait(false);
            if (image is null)
            {
                var state = GetRuntimeState();
                lock (state)
                {
                    state.NextMovieFrameIndex = 0;
                }

                return;
            }
        }
        else
        {
            image = await Task.Run(
                () => captureImage(
                    snapshot.DeviceIndex,
                    settings.RequestedWidth,
                    settings.RequestedHeight,
                    settings.FramesPerSecond,
                    snapshot.IsAutoGain,
                    snapshot.IsWhiteBalanceAuto,
                    snapshot.WhiteBalanceTemperature,
                    cancellationToken),
                cancellationToken).ConfigureAwait(false);
        }

        var stateForSequence = GetRuntimeState();
        var sequenceNumber = snapshot.Mode == CameraInputImageBlock.MovieMode
            ? snapshot.NextMovieFrameIndex
            : image.SequenceNumber;
        var output = new ImageFrame(
            image.Name,
            image.Width,
            image.Height,
            image.PixelFormat,
            image.PixelsInterleaved,
            sequenceNumber,
            image.Timestamp ?? timestamp);
        await initializedContext.EmitAsync(CameraInputImageBlock.ImageOutputPortId, output, cancellationToken).ConfigureAwait(false);

        lock (stateForSequence)
        {
            if (snapshot.Mode == CameraInputImageBlock.MovieMode)
            {
                stateForSequence.NextMovieFrameIndex = snapshot.NextMovieFrameIndex + 1;
            }

            stateForSequence.LastCaptureTimestamp = timestamp;
        }
    }

    private async ValueTask EmitStatusAsync(
        CameraRuntimeState state,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var initializedContext = context ?? throw new InvalidOperationException("The node must be initialized before it emits status.");
        var snapshot = GetSnapshot(state);
        var isMovie = snapshot.Mode == CameraInputImageBlock.MovieMode;
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            isMode = snapshot.Mode,
            isPlay = snapshot.IsPlay,
            cameraNo = snapshot.DeviceIndex,
            width = isMovie ? settings.MovieOutputWidth : settings.RequestedWidth,
            height = isMovie ? settings.MovieOutputHeight : settings.RequestedHeight,
            fps = settings.FramesPerSecond,
            autoGain = snapshot.IsAutoGain ? "On" : "Off",
            WB = snapshot.IsWhiteBalanceAuto ? "On" : "Off",
            whiteBalanceTemperature = snapshot.WhiteBalanceTemperature,
        }));
        var status = new JsonMessage(
            "dataprocesses.input.camera-image.status",
            document.RootElement.Clone(),
            getTimestamp(),
            correlationId);
        await initializedContext.EmitAsync(CameraInputImageBlock.StatusOutputPortId, status, cancellationToken).ConfigureAwait(false);
    }

    private static CameraRuntimeSnapshot GetSnapshot(CameraRuntimeState state)
    {
        lock (state)
        {
            return new CameraRuntimeSnapshot(
                state.Mode,
                state.IsPlay,
                state.DeviceIndex,
                state.IsAutoGain,
                state.IsWhiteBalanceAuto,
                state.WhiteBalanceTemperature,
                state.NextMovieFrameIndex);
        }
    }

    private static string? ReadOptionalString(JsonElement payload, string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind != JsonValueKind.String)
        {
            throw new ArgumentException($"CameraInputImage payload field '{propertyName}' must be a string.", nameof(payload));
        }

        return property.GetString();
    }

    private static bool? ReadOptionalOnOff(JsonElement payload, string propertyName)
    {
        var value = ReadOptionalString(payload, propertyName);
        return value switch
        {
            null => null,
            "On" => true,
            "Off" => false,
            _ => throw new ArgumentException($"CameraInputImage payload field '{propertyName}' must be On or Off.", nameof(payload)),
        };
    }

    private static double? ReadOptionalDouble(JsonElement payload, string propertyName)
    {
        if (!payload.TryGetProperty(propertyName, out var property))
        {
            return null;
        }

        if (property.ValueKind != JsonValueKind.Number || !property.TryGetDouble(out var value))
        {
            throw new ArgumentException($"CameraInputImage payload field '{propertyName}' must be a number.", nameof(payload));
        }

        return value;
    }

    private static bool IsTriggerRequested(JsonElement payload)
    {
        return payload.TryGetProperty("Trigger", out var trigger)
            && trigger.ValueKind == JsonValueKind.True;
    }

    private static ImageFrame CaptureImage(
        int deviceIndex,
        int requestedWidth,
        int requestedHeight,
        double framesPerSecond,
        bool isAutoGain,
        bool isWhiteBalanceAuto,
        double whiteBalanceTemperature,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var capture = new VideoCapture(deviceIndex);
        if (!capture.IsOpened())
        {
            throw new InvalidOperationException($"Unable to open camera device {deviceIndex}.");
        }

        capture.Set(VideoCaptureProperties.FrameWidth, requestedWidth);
        capture.Set(VideoCaptureProperties.FrameHeight, requestedHeight);
        capture.Set(VideoCaptureProperties.Fps, framesPerSecond);
        capture.Set(VideoCaptureProperties.AutoExposure, isAutoGain ? 0.75 : 0.25);
        capture.Set(VideoCaptureProperties.AutoWB, isWhiteBalanceAuto ? 1 : 0);
        if (!isWhiteBalanceAuto)
        {
            capture.Set(VideoCaptureProperties.WBTemperature, whiteBalanceTemperature);
        }

        using var frame = new Mat();
        if (!capture.Read(frame) || frame.Empty())
        {
            throw new InvalidOperationException($"Camera device {deviceIndex} did not return an image.");
        }

        using var rgbFrame = new Mat();
        Cv2.CvtColor(frame, rgbFrame, ColorConversionCodes.BGR2RGB);
        var pixelCount = checked(rgbFrame.Rows * rgbFrame.Cols * rgbFrame.Channels());
        var pixels = new byte[pixelCount];
        System.Runtime.InteropServices.Marshal.Copy(rgbFrame.Data, pixels, 0, pixels.Length);

        return new ImageFrame(
            name: "camera",
            width: rgbFrame.Cols,
            height: rgbFrame.Rows,
            pixelFormat: ImagePixelFormat.Rgb24,
            pixelsInterleaved: pixels,
            sequenceNumber: 0);
    }

    private static ImageFrame? ReadMovieFrame(
        string moviePath,
        long frameIndex,
        int outputWidth,
        int outputHeight,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(moviePath))
        {
            throw new InvalidOperationException("CameraInputImage requires a movie file path when mode is Movie.");
        }

        using var capture = new VideoCapture(moviePath);
        if (!capture.IsOpened())
        {
            throw new InvalidOperationException($"Unable to open movie file '{moviePath}'.");
        }

        capture.Set(VideoCaptureProperties.PosFrames, frameIndex);
        using var bgrFrame = new Mat();
        if (!capture.Read(bgrFrame) || bgrFrame.Empty())
        {
            return null;
        }

        using var rgbFrame = new Mat();
        Cv2.CvtColor(bgrFrame, rgbFrame, ColorConversionCodes.BGR2RGB);
        using var resizedFrame = new Mat();
        Cv2.Resize(rgbFrame, resizedFrame, new Size(outputWidth, outputHeight), interpolation: InterpolationFlags.Area);
        var pixels = new byte[checked(resizedFrame.Rows * resizedFrame.Cols * resizedFrame.Channels())];
        System.Runtime.InteropServices.Marshal.Copy(resizedFrame.Data, pixels, 0, pixels.Length);
        return new ImageFrame("movie", resizedFrame.Cols, resizedFrame.Rows, ImagePixelFormat.Rgb24, pixels, frameIndex);
    }

    private sealed class CameraRuntimeState
    {
        public long ExecutionSessionId { get; set; } = long.MinValue;

        public string Mode { get; set; } = CameraInputImageBlock.CameraMode;

        public bool IsPlay { get; set; }

        public int DeviceIndex { get; set; }

        public bool IsAutoGain { get; set; }

        public bool IsWhiteBalanceAuto { get; set; }

        public double WhiteBalanceTemperature { get; set; }

        public long NextMovieFrameIndex { get; set; }

        public long LastManualTriggerNonce { get; set; }

        public DateTimeOffset? LastCaptureTimestamp { get; set; }
    }

    private sealed record CameraRuntimeSnapshot(
        string Mode,
        bool IsPlay,
        int DeviceIndex,
        bool IsAutoGain,
        bool IsWhiteBalanceAuto,
        double WhiteBalanceTemperature,
        long NextMovieFrameIndex);
}

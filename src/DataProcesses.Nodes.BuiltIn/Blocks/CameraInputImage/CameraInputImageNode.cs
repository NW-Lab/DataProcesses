using System.Collections.Concurrent;
using System.Text.Json;

using DataProcesses.Nodes.BuiltIn.Imaging;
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
    private INodeContext? context;
    private VideoCaptureSource videoSource = new();
    private bool ownsVideoSource = true;

    public CameraInputImageNode(
        string nodeId,
        CameraInputImageSettings settings,
        Func<int, int, int, double, bool, bool, double, CancellationToken, ImageFrame>? captureImage = null,
        Func<DateTimeOffset>? getTimestamp = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId);
        this.nodeId = nodeId;
        this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
        this.settings.Validate();
        this.captureImage = captureImage ?? CaptureImage;
        this.getTimestamp = getTimestamp ?? (() => DateTimeOffset.UtcNow);
    }

    public NodeDefinition Definition => CameraInputImageBlock.Definition;

    public ValueTask InitializeAsync(INodeContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        if (context is IFlowSessionNodeContext session)
        {
            videoSource = session.GetOrCreateSessionState(static () => new VideoCaptureSource());
            ownsVideoSource = false;
        }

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
            throw new ArgumentException("Camera2Image control input accepts JsonMessage packets only.", nameof(packet));
        }

        if (message.Payload.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var payload = message.Payload;
        var requestedPlay = ReadOptionalString(payload, "play");
        if (requestedPlay is not null && requestedPlay is not "Play" and not "Stop")
        {
            throw new ArgumentException("Camera2Image payload field 'play' must be Play or Stop.", nameof(packet));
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
                $"Camera2Image payload field 'whiteBalanceTemperature' must be between {CameraInputImageSettings.MinimumWhiteBalanceTemperature} and {CameraInputImageSettings.MaximumWhiteBalanceTemperature} K.");
        }

        var command = ReadOptionalString(payload, "command");
        int? requestedCameraNo = null;
        if (command is not null)
        {
            if (command is not "getCameraInfo" and not "setCameraNo")
            {
                throw new ArgumentException("Camera2Image payload field 'command' must be getCameraInfo or setCameraNo.", nameof(packet));
            }

            if (command == "setCameraNo")
            {
                if (!payload.TryGetProperty("cameraNo", out var cameraNo)
                    || cameraNo.ValueKind != JsonValueKind.Number
                    || !cameraNo.TryGetInt32(out var parsedCameraNo)
                    || parsedCameraNo < 0)
                {
                    throw new ArgumentException("Camera2Image setCameraNo requires a non-negative integer payload field 'cameraNo'.", nameof(packet));
                }

                requestedCameraNo = parsedCameraNo;
            }
        }

        var captureRequested = IsTriggerRequested(payload);
        var state = GetRuntimeState();
        var shouldEmitStatus = command is not null;
        lock (state)
        {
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
                && FramePacing.IsFrameDue(timestamp, state.LastCaptureTimestamp, settings.FramesPerSecond))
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
        if (ownsVideoSource)
        {
            videoSource.Dispose();
        }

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
                state.IsPlay = settings.IsPlay;
                state.DeviceIndex = settings.DeviceIndex;
                state.IsAutoGain = settings.IsAutoGain;
                state.IsWhiteBalanceAuto = settings.IsWhiteBalanceAuto;
                state.WhiteBalanceTemperature = settings.WhiteBalanceTemperature;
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
        var image = await Task.Run(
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
        if (!snapshot.IsPlay)
        {
            // An idle camera buffers frames, so a later one-shot would return an outdated image.
            videoSource.Dispose();
        }

        var output = new ImageFrame(
            image.Name,
            image.Width,
            image.Height,
            image.PixelFormat,
            image.PixelsInterleaved,
            image.SequenceNumber,
            image.Timestamp ?? timestamp);
        await initializedContext.EmitAsync(CameraInputImageBlock.ImageOutputPortId, output, cancellationToken).ConfigureAwait(false);

        var state = GetRuntimeState();
        lock (state)
        {
            state.LastCaptureTimestamp = FramePacing.AdvanceSchedule(timestamp, state.LastCaptureTimestamp, settings.FramesPerSecond);
        }
    }

    private async ValueTask EmitStatusAsync(
        CameraRuntimeState state,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var initializedContext = context ?? throw new InvalidOperationException("The node must be initialized before it emits status.");
        var snapshot = GetSnapshot(state);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            isPlay = snapshot.IsPlay,
            cameraNo = snapshot.DeviceIndex,
            width = settings.RequestedWidth,
            height = settings.RequestedHeight,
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
                state.IsPlay,
                state.DeviceIndex,
                state.IsAutoGain,
                state.IsWhiteBalanceAuto,
                state.WhiteBalanceTemperature);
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
            throw new ArgumentException($"Camera2Image payload field '{propertyName}' must be a string.", nameof(payload));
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
            _ => throw new ArgumentException($"Camera2Image payload field '{propertyName}' must be On or Off.", nameof(payload)),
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
            throw new ArgumentException($"Camera2Image payload field '{propertyName}' must be a number.", nameof(payload));
        }

        return value;
    }

    private static bool IsTriggerRequested(JsonElement payload)
    {
        return payload.TryGetProperty("Trigger", out var trigger)
            && trigger.ValueKind == JsonValueKind.True;
    }

    private ImageFrame CaptureImage(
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

        using var frame = new Mat();
        var key = (deviceIndex, requestedWidth, requestedHeight, framesPerSecond, isAutoGain, isWhiteBalanceAuto, whiteBalanceTemperature);
        var read = videoSource.TryReadCamera(
            deviceIndex,
            key,
            capture =>
            {
                capture.Set(VideoCaptureProperties.FrameWidth, requestedWidth);
                capture.Set(VideoCaptureProperties.FrameHeight, requestedHeight);
                capture.Set(VideoCaptureProperties.Fps, framesPerSecond);
                capture.Set(VideoCaptureProperties.AutoExposure, isAutoGain ? 0.75 : 0.25);
                capture.Set(VideoCaptureProperties.AutoWB, isWhiteBalanceAuto ? 1 : 0);
                if (!isWhiteBalanceAuto)
                {
                    capture.Set(VideoCaptureProperties.WBTemperature, whiteBalanceTemperature);
                }
            },
            frame);
        if (!read)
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

    private sealed class CameraRuntimeState
    {
        public long ExecutionSessionId { get; set; } = long.MinValue;

        public bool IsPlay { get; set; }

        public int DeviceIndex { get; set; }

        public bool IsAutoGain { get; set; }

        public bool IsWhiteBalanceAuto { get; set; }

        public double WhiteBalanceTemperature { get; set; }

        public long LastManualTriggerNonce { get; set; }

        public DateTimeOffset? LastCaptureTimestamp { get; set; }
    }

    private sealed record CameraRuntimeSnapshot(
        bool IsPlay,
        int DeviceIndex,
        bool IsAutoGain,
        bool IsWhiteBalanceAuto,
        double WhiteBalanceTemperature);
}

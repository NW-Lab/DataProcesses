namespace DataProcesses.Nodes.BuiltIn.Imaging;

/// <summary>
/// Paces image sources that are polled once per Flow run so they emit at the configured frame rate.
/// </summary>
/// <remarks>
/// Runs start with a few milliseconds of jitter. A strict "period elapsed" check would skip a frame
/// whenever a run starts slightly early and lose a whole run period. Instead, a frame is due within a
/// tolerance of its scheduled time, and the schedule advances by exactly one period so the tolerance
/// does not raise the average rate.
/// </remarks>
internal static class FramePacing
{
    private const double ToleranceFraction = 0.25;

    public static bool IsFrameDue(DateTimeOffset now, DateTimeOffset? scheduledFrameTime, double framesPerSecond)
    {
        if (scheduledFrameTime is not { } previous)
        {
            return true;
        }

        var period = GetPeriod(framesPerSecond);
        return now - previous >= period - period * ToleranceFraction;
    }

    public static DateTimeOffset AdvanceSchedule(DateTimeOffset now, DateTimeOffset? scheduledFrameTime, double framesPerSecond)
    {
        if (scheduledFrameTime is not { } previous)
        {
            return now;
        }

        var next = previous + GetPeriod(framesPerSecond);

        // After a stall, restart the schedule instead of emitting a burst of catch-up frames.
        return now - next >= GetPeriod(framesPerSecond) || next - now > GetPeriod(framesPerSecond) ? now : next;
    }

    private static TimeSpan GetPeriod(double framesPerSecond)
    {
        if (!double.IsFinite(framesPerSecond) || framesPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(framesPerSecond), framesPerSecond, "Frame rate must be positive.");
        }

        return TimeSpan.FromSeconds(1.0 / framesPerSecond);
    }
}

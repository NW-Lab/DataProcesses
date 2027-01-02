using DataProcesses.Nodes.BuiltIn.Imaging;

namespace DataProcesses.Nodes.BuiltIn.Tests.Imaging;

public sealed class FramePacingTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddSeconds(100);

    [Fact]
    public void IsFrameDue_AcceptsARunThatStartsSlightlyBeforeThePeriod()
    {
        var scheduled = FramePacing.AdvanceSchedule(Start, null, 10);

        Assert.True(FramePacing.IsFrameDue(Start.AddMilliseconds(95), scheduled, 10));
        Assert.False(FramePacing.IsFrameDue(Start.AddMilliseconds(50), scheduled, 10));
    }

    [Fact]
    public void FastPolling_KeepsTheConfiguredAverageRate()
    {
        DateTimeOffset? scheduled = null;
        var frames = 0;
        for (var millisecond = 0; millisecond < 10_000; millisecond++)
        {
            var now = Start.AddMilliseconds(millisecond);
            if (FramePacing.IsFrameDue(now, scheduled, 10))
            {
                scheduled = FramePacing.AdvanceSchedule(now, scheduled, 10);
                frames++;
            }
        }

        Assert.InRange(frames, 100, 101);
    }

    [Fact]
    public void AdvanceSchedule_RestartsAfterAStallInsteadOfBursting()
    {
        var scheduled = FramePacing.AdvanceSchedule(Start, null, 10);
        var afterStall = Start.AddSeconds(2);

        scheduled = FramePacing.AdvanceSchedule(afterStall, scheduled, 10);

        Assert.Equal(afterStall, scheduled);
        Assert.False(FramePacing.IsFrameDue(afterStall.AddMilliseconds(10), scheduled, 10));
    }
}

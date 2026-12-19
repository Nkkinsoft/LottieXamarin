using Xunit;

namespace Lottie.Maui.Tests;

public class RepeatPlanTests
{
    [Theory]
    [InlineData(RepeatMode.Restart, 0, false, 0)]
    [InlineData(RepeatMode.Restart, 2, false, 2)]
    [InlineData(RepeatMode.Reverse, 3, true, 3)]
    [InlineData(RepeatMode.Restart, AnimationView.RepeatForever, false, AnimationView.RepeatForever)]
    [InlineData(RepeatMode.Reverse, AnimationView.RepeatForever, true, AnimationView.RepeatForever)]
    [InlineData(RepeatMode.Restart, -5, false, AnimationView.RepeatForever)]
    public void From_maps_mode_and_count(RepeatMode mode, int count, bool reverse, int expectedCount)
    {
        var plan = RepeatPlan.From(mode, count);

        Assert.Equal(reverse, plan.Reverse);
        Assert.Equal(expectedCount, plan.Count);
        Assert.Equal(expectedCount < 0, plan.IsForever);
    }

    [Fact]
    public void Obsolete_Infinite_means_restart_forever_whatever_the_count()
    {
#pragma warning disable CS0618 // testing the obsolete value on purpose
        var plan = RepeatPlan.From(RepeatMode.Infinite, 0);
#pragma warning restore CS0618

        Assert.False(plan.Reverse);
        Assert.True(plan.IsForever);
    }
}

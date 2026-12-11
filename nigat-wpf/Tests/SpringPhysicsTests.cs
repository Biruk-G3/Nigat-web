using System;
using Nigat.Core;
using Xunit;

namespace Nigat.Tests;

public sealed class SpringPhysicsTests
{
    [Fact]
    public void ExpandAndCollapse_SettlesToExactTargetsAndStopsAnimating()
    {
        var controller = new NotchSpringController();
        Assert.False(controller.IsAnimating);

        controller.Expand();
        Assert.True(controller.IsAnimating);

        // Simulate ~1.5 seconds at 60 Hz; spring must settle well before 90 frames.
        bool active = true;
        for (int i = 0; i < 120 && active; i++)
        {
            active = controller.Step(1.0 / 60.0);
        }

        Assert.False(active);
        Assert.False(controller.IsAnimating);
        Assert.Equal(NotchSpringController.ExpandedWidth, controller.Width.Current);
        Assert.Equal(NotchSpringController.ExpandedHeight, controller.Height.Current);
        Assert.Equal(NotchSpringController.ExpandedCornerRadius, controller.CornerRadius.Current);
        Assert.Equal(1.0, controller.ContentReveal.Current);

        controller.Collapse();
        Assert.True(controller.IsAnimating);

        active = true;
        for (int i = 0; i < 120 && active; i++)
        {
            active = controller.Step(1.0 / 60.0);
        }

        Assert.False(active);
        Assert.Equal(NotchSpringController.CollapsedWidth, controller.Width.Current);
        Assert.Equal(NotchSpringController.CollapsedHeight, controller.Height.Current);
        Assert.Equal(NotchSpringController.CollapsedCornerRadius, controller.CornerRadius.Current);
        Assert.Equal(0.0, controller.ContentReveal.Current);
    }

    [Fact]
    public void Expand_StaggersContentRevealBy60Milliseconds()
    {
        var controller = new NotchSpringController();
        controller.Expand();

        // Step 30 ms: shell has started expanding, but staggered content reveal should remain 0.
        controller.Step(0.030);
        Assert.True(controller.Width.Current > NotchSpringController.CollapsedWidth);
        Assert.Equal(0.0, controller.ContentReveal.Current);

        // Step another 40 ms (total 70 ms > 60 ms): content reveal begins animating.
        controller.Step(0.040);
        Assert.True(controller.ContentReveal.Current > 0.0);
    }

    [Fact]
    public void Step_ClampsLargeFrameSpikesWithoutDiverging()
    {
        var spring = new SpringValue(120.0);
        spring.SetTarget(420.0);

        spring.Step(10.0); // 10-second debugger/sleep stall

        Assert.False(double.IsNaN(spring.Current));
        Assert.False(double.IsInfinity(spring.Current));
        Assert.InRange(spring.Current, 120.0, 500.0);
    }

    [Fact]
    public void HoverTracker_Waits250MsBeforeCollapsing()
    {
        var tracker = new HoverTracker();
        var t0 = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Cursor enters pill bounds -> expands immediately.
        bool changed = tracker.Update(960, 10, 900, 0, 1020, 28, 1.0, t0);
        Assert.True(changed);
        Assert.True(tracker.IsExpanded);

        // Cursor leaves -> remains expanded at +150 ms.
        changed = tracker.Update(500, 300, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(150));
        Assert.False(changed);
        Assert.True(tracker.IsExpanded);
        Assert.False(tracker.IsCursorInside);

        // Still outside at +260 ms -> collapses.
        changed = tracker.Update(500, 300, 900, 0, 1020, 28, 1.0, t0.AddMilliseconds(260));
        Assert.True(changed);
        Assert.False(tracker.IsExpanded);
    }
}

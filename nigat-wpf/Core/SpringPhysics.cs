using System;

namespace Nigat.Core;

/// <summary>
/// Single scalar damped harmonic oscillator (semi-implicit Euler with fixed sub-stepping).
/// Designed to run without any WPF UI dependencies so spring behavior is unit-testable.
/// </summary>
public sealed class SpringValue
{
    public double Current { get; private set; }
    public double Target { get; private set; }
    public double Velocity { get; private set; }

    public double Stiffness { get; set; }
    public double Damping { get; set; }
    public double Mass { get; set; }
    public double SettleEpsilon { get; set; }

    public bool IsSettled { get; private set; } = true;

    public SpringValue(
        double initialValue,
        double stiffness = 340.0,
        double damping = 30.0,
        double mass = 1.0,
        double settleEpsilon = 0.05)
    {
        Current = initialValue;
        Target = initialValue;
        Stiffness = stiffness;
        Damping = damping;
        Mass = Math.Max(0.01, mass);
        SettleEpsilon = settleEpsilon;
    }

    public void SetTarget(double target)
    {
        if (Math.Abs(Target - target) < 1e-6 && IsSettled)
        {
            return;
        }

        Target = target;
        IsSettled = false;
    }

    public void SnapTo(double value)
    {
        Current = value;
        Target = value;
        Velocity = 0.0;
        IsSettled = true;
    }

    /// <summary>
    /// Advances the spring by elapsedSeconds using small fixed sub-steps (max 1/120s)
    /// so frame drops or sleep/resume spikes never destabilize the integrator.
    /// </summary>
    public bool Step(double elapsedSeconds)
    {
        if (IsSettled)
        {
            return false;
        }

        if (double.IsNaN(elapsedSeconds) || elapsedSeconds <= 0.0)
        {
            return true;
        }

        // Clamp total frame delta to 50ms to prevent giant jumps after debugger pauses or sleep.
        double remaining = Math.Min(elapsedSeconds, 0.05);
        const double maxSubStep = 1.0 / 120.0;

        while (remaining > 1e-6)
        {
            double dt = Math.Min(remaining, maxSubStep);
            double displacement = Current - Target;
            double springForce = -Stiffness * displacement;
            double dampingForce = -Damping * Velocity;
            double acceleration = (springForce + dampingForce) / Mass;

            Velocity += acceleration * dt;
            Current += Velocity * dt;
            remaining -= dt;
        }

        if (Math.Abs(Target - Current) <= SettleEpsilon && Math.Abs(Velocity) <= SettleEpsilon)
        {
            Current = Target;
            Velocity = 0.0;
            IsSettled = true;
            return false;
        }

        return true;
    }
}

/// <summary>
/// Coordinates the 4 animated notch shell channels (width, height, corner radius, content reveal)
/// with a 60 ms stagger on expansion and automatic idle sleep when all channels settle.
/// </summary>
public sealed class NotchSpringController
{
    public const double CollapsedWidth = 120.0;
    public const double CollapsedHeight = 28.0;
    public const double CollapsedCornerRadius = 14.0;

    public const double ExpandedWidth = 660.0;
    public const double ExpandedHeight = 370.0;
    public const double ExpandedCornerRadius = 22.0;

    private const double ContentStaggerSeconds = 0.060;

    private double _expandElapsedSeconds;
    private bool _isExpanding;
    private bool _contentTriggered;

    public SpringValue Width { get; } = new(CollapsedWidth, stiffness: 340.0, damping: 30.0, mass: 1.0, settleEpsilon: 0.05);
    public SpringValue Height { get; } = new(CollapsedHeight, stiffness: 340.0, damping: 30.0, mass: 1.0, settleEpsilon: 0.05);
    public SpringValue CornerRadius { get; } = new(CollapsedCornerRadius, stiffness: 340.0, damping: 30.0, mass: 1.0, settleEpsilon: 0.02);
    public SpringValue ContentReveal { get; } = new(0.0, stiffness: 300.0, damping: 28.0, mass: 1.0, settleEpsilon: 0.005);

    public bool IsAnimating =>
        !Width.IsSettled ||
        !Height.IsSettled ||
        !CornerRadius.IsSettled ||
        !ContentReveal.IsSettled ||
        (_isExpanding && !_contentTriggered);

    public void Expand(double targetWidth = ExpandedWidth, double targetHeight = ExpandedHeight, double targetCornerRadius = ExpandedCornerRadius)
    {
        _isExpanding = true;
        _expandElapsedSeconds = 0.0;
        _contentTriggered = false;

        Width.SetTarget(targetWidth);
        Height.SetTarget(targetHeight);
        CornerRadius.SetTarget(targetCornerRadius);
    }

    public void Collapse()
    {
        _isExpanding = false;
        _contentTriggered = true;

        // Content fades out immediately so it never clips during collapse.
        ContentReveal.SetTarget(0.0);
        Width.SetTarget(CollapsedWidth);
        Height.SetTarget(CollapsedHeight);
        CornerRadius.SetTarget(CollapsedCornerRadius);
    }

    public void SnapCollapsed()
    {
        _isExpanding = false;
        _contentTriggered = true;
        Width.SnapTo(CollapsedWidth);
        Height.SnapTo(CollapsedHeight);
        CornerRadius.SnapTo(CollapsedCornerRadius);
        ContentReveal.SnapTo(0.0);
    }

    /// <summary>
    /// Advances all channels by elapsedSeconds. Returns true while animation remains active;
    /// returns false once every channel is settled so the caller can detach its render loop.
    /// </summary>
    public bool Step(double elapsedSeconds)
    {
        if (_isExpanding && !_contentTriggered)
        {
            _expandElapsedSeconds += Math.Max(0.0, Math.Min(elapsedSeconds, 0.05));
            if (_expandElapsedSeconds >= ContentStaggerSeconds)
            {
                _contentTriggered = true;
                ContentReveal.SetTarget(1.0);
            }
        }

        bool w = Width.Step(elapsedSeconds);
        bool h = Height.Step(elapsedSeconds);
        bool r = CornerRadius.Step(elapsedSeconds);
        bool c = ContentReveal.Step(elapsedSeconds);

        return w || h || r || c || (_isExpanding && !_contentTriggered);
    }
}

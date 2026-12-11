using System;

namespace Nigat.Core;

/// <summary>
/// Tracks cursor entry and exit against the notch pill screen bounds with a configurable collapse debounce,
/// plus pinned-open mode for global hotkey toggles.
/// </summary>
public sealed class HoverTracker
{
    public const int DefaultCollapseDelayMs = 250;
    public const int HitPaddingDip = 6;

    private DateTime? _lastInsideUtc;
    private int _collapseDelayMs = DefaultCollapseDelayMs;
    private bool _pinnedHasSeenCursorInside;

    public int CollapseDelayMs
    {
        get => _collapseDelayMs;
        set => _collapseDelayMs = Math.Clamp(value, 100, 1000);
    }

    public bool IsExpanded { get; private set; }
    public bool IsCursorInside { get; private set; }
    public bool IsPinnedOpen { get; private set; }

    /// <summary>
    /// Evaluates cursor position (in physical pixels) against the current pill rectangle (in physical pixels).
    /// Returns true if expanded state changed.
    /// </summary>
    public bool Update(
        int cursorX,
        int cursorY,
        double pillLeftPx,
        double pillTopPx,
        double pillRightPx,
        double pillBottomPx,
        double dpiScale,
        DateTime utcNow)
    {
        double padPx = HitPaddingDip * Math.Max(1.0, dpiScale);

        bool inside = cursorX >= (pillLeftPx - padPx) &&
                      cursorX <= (pillRightPx + padPx) &&
                      cursorY >= (pillTopPx - padPx) &&
                      cursorY <= (pillBottomPx + padPx);

        IsCursorInside = inside;

        if (inside)
        {
            _lastInsideUtc = utcNow;
            if (IsPinnedOpen)
            {
                _pinnedHasSeenCursorInside = true;
            }

            if (!IsExpanded)
            {
                IsExpanded = true;
                return true;
            }

            return false;
        }

        // If opened via global hotkey, remain pinned open until either toggled again
        // or after the user moves the cursor onto the notch and then leaves.
        if (IsPinnedOpen)
        {
            if (!_pinnedHasSeenCursorInside)
            {
                return false;
            }

            _lastInsideUtc ??= utcNow;
            if ((utcNow - _lastInsideUtc.Value).TotalMilliseconds >= _collapseDelayMs)
            {
                IsExpanded = false;
                IsPinnedOpen = false;
                _pinnedHasSeenCursorInside = false;
                _lastInsideUtc = null;
                return true;
            }

            return false;
        }

        if (IsExpanded)
        {
            _lastInsideUtc ??= utcNow;
            if ((utcNow - _lastInsideUtc.Value).TotalMilliseconds >= _collapseDelayMs)
            {
                IsExpanded = false;
                _lastInsideUtc = null;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Toggles notch expansion from the global hotkey even when the cursor is elsewhere.
    /// Returns true if expanded state changed.
    /// </summary>
    public bool TogglePinnedOpen()
    {
        if (IsExpanded)
        {
            ForceCollapse();
            return true;
        }

        IsExpanded = true;
        IsPinnedOpen = true;
        _pinnedHasSeenCursorInside = IsCursorInside;
        _lastInsideUtc = null;
        return true;
    }

    public void ForceCollapse()
    {
        IsExpanded = false;
        IsCursorInside = false;
        IsPinnedOpen = false;
        _pinnedHasSeenCursorInside = false;
        _lastInsideUtc = null;
    }
}

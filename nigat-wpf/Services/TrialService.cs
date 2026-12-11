using System;

namespace Nigat.Services;

public enum LicenseState
{
    Trial,
    Licensed,
    Grace,
    TrialExpired
}

public sealed record TrialRecord(
    DateTime TrialStartUtc,
    DateTime LatestSeenUtc,
    bool ClockTampered);

public sealed record TrialStatus(
    bool IsExpired,
    bool IsClockTampered,
    int DaysUsed,
    int DaysRemaining,
    bool ShouldShowGentleReminder,
    DateTime TrialStartUtc);

public interface ITrialStore
{
    TrialRecord? Load();
    void Save(TrialRecord record);
}

public interface ITrialService
{
    TrialStatus Evaluate(DateTime utcNow);
}

/// <summary>
/// Manages Nigat's offline 7-day trial using two redundant stores and clock-rollback detection.
/// Separated behind ITrialService with pure .NET 8 logic for deterministic unit testing.
/// </summary>
public sealed class TrialService : ITrialService
{
    public const int TrialDurationDays = 7;
    public static readonly TimeSpan ClockRollbackTolerance = TimeSpan.FromDays(1);

    private readonly ITrialStore _primaryStore;
    private readonly ITrialStore _secondaryStore;

    public TrialService(ITrialStore primaryStore, ITrialStore secondaryStore)
    {
        _primaryStore = primaryStore ?? throw new ArgumentNullException(nameof(primaryStore));
        _secondaryStore = secondaryStore ?? throw new ArgumentNullException(nameof(secondaryStore));
    }

    public TrialStatus Evaluate(DateTime utcNow)
    {
        DateTime now = utcNow.Kind == DateTimeKind.Utc ? utcNow : utcNow.ToUniversalTime();

        TrialRecord? a = _primaryStore.Load();
        TrialRecord? b = _secondaryStore.Load();

        if (a is null && b is null)
        {
            var initial = new TrialRecord(now, now, false);
            _primaryStore.Save(initial);
            _secondaryStore.Save(initial);

            return new TrialStatus(
                IsExpired: false,
                IsClockTampered: false,
                DaysUsed: 0,
                DaysRemaining: TrialDurationDays,
                ShouldShowGentleReminder: false,
                TrialStartUtc: now);
        }

        // If copies disagree (for instance, one deleted or altered), always pick the earliest start time.
        DateTime earliestStart;
        if (a is not null && b is not null)
        {
            earliestStart = a.TrialStartUtc <= b.TrialStartUtc ? a.TrialStartUtc : b.TrialStartUtc;
        }
        else
        {
            earliestStart = (a ?? b)!.TrialStartUtc;
        }

        DateTime greatestSeen = earliestStart;
        if (a is not null && a.LatestSeenUtc > greatestSeen) greatestSeen = a.LatestSeenUtc;
        if (b is not null && b.LatestSeenUtc > greatestSeen) greatestSeen = b.LatestSeenUtc;

        bool tampered = (a?.ClockTampered ?? false) || (b?.ClockTampered ?? false);
        if (now < greatestSeen - ClockRollbackTolerance)
        {
            tampered = true;
        }

        DateTime nextLatestSeen = now > greatestSeen ? now : greatestSeen;
        var merged = new TrialRecord(earliestStart, nextLatestSeen, tampered);

        if (!RecordsEqual(a, merged))
        {
            _primaryStore.Save(merged);
        }

        if (!RecordsEqual(b, merged))
        {
            _secondaryStore.Save(merged);
        }

        TimeSpan elapsed = now > earliestStart ? (now - earliestStart) : TimeSpan.Zero;
        bool timeExpired = elapsed.TotalDays >= TrialDurationDays;
        bool isExpired = tampered || timeExpired;

        int daysUsed = isExpired
            ? TrialDurationDays
            : Math.Clamp((int)Math.Floor(elapsed.TotalDays), 0, TrialDurationDays);
        int daysRemaining = isExpired
            ? 0
            : Math.Max(0, TrialDurationDays - daysUsed);

        // Gentle once-per-day reminder during the last 2 days of trial.
        bool gentleReminder = !isExpired && daysRemaining <= 2;

        return new TrialStatus(
            IsExpired: isExpired,
            IsClockTampered: tampered,
            DaysUsed: daysUsed,
            DaysRemaining: daysRemaining,
            ShouldShowGentleReminder: gentleReminder,
            TrialStartUtc: earliestStart);
    }

    private static bool RecordsEqual(TrialRecord? left, TrialRecord right)
    {
        if (left is null)
        {
            return false;
        }

        return left.TrialStartUtc == right.TrialStartUtc &&
               left.LatestSeenUtc == right.LatestSeenUtc &&
               left.ClockTampered == right.ClockTampered;
    }
}

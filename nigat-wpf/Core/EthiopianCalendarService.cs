using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;

namespace Nigat.Core;

public enum EthiopianTimeMode
{
    Standard24h,
    Standard12h,
    EthiopianTime
}

public readonly record struct EthiopianDate(int Year, int Month, int Day, DayOfWeek DayOfWeek);

public sealed record HolidayOccurrence(
    string Id,
    string NameEn,
    string NameAm,
    DateTime GregorianDate,
    EthiopianDate EthiopianDate,
    bool IsFasting,
    bool Verified);

/// <summary>
/// Self-contained Ethiopian calendar & time converter using a Julian Day Number (JDN) algorithm.
/// Supports all 13 months (12×30 + Pagume 5/6), 3 clock modes, and holidays.json lookup.
/// </summary>
public sealed class EthiopianCalendarService
{
    // JDN of Meskerem 1, 1 Amete Mihret (Ethiopian Era).
    private const int EthiopicEpochJdn = 1724221;

    private static readonly string[] AmharicMonths =
    [
        "መስከረም", "ጥቅምት", "ኅዳር", "ታኅሣሥ", "ጥር", "የካቲት",
        "መጋቢት", "ሚያዝያ", "ግንቦት", "ሰኔ", "ሐምሌ", "ነሐሴ", "ጳጉሜን"
    ];

    private static readonly string[] EnglishMonths =
    [
        "Meskerem", "Tikimt", "Hidar", "Tahsas", "Tir", "Yekatit",
        "Megabit", "Miazia", "Ginbot", "Sene", "Hamle", "Nehase", "Pagumen"
    ];

    // Indexed by System.DayOfWeek (0 = Sunday .. 6 = Saturday).
    private static readonly string[] AmharicWeekdays =
    [
        "እሑድ", "ሰኞ", "ማክሰኞ", "ረቡዕ", "ሐሙስ", "ዓርብ", "ቅዳሜ"
    ];

    private static readonly string[] EnglishWeekdays =
    [
        "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"
    ];

    private readonly HolidayDocument? _holidayData;

    public EthiopianCalendarService()
        : this(LoadEmbeddedHolidaysJson())
    {
    }

    public EthiopianCalendarService(string? holidaysJson)
    {
        if (!string.IsNullOrWhiteSpace(holidaysJson))
        {
            _holidayData = JsonSerializer.Deserialize<HolidayDocument>(
                holidaysJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
    }

    public static bool IsEthiopianLeapYear(int ethYear) => (ethYear + 1) % 4 == 0;

    public static int GetDaysInMonth(int ethYear, int ethMonth)
    {
        if (ethMonth < 1 || ethMonth > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(ethMonth), "Ethiopian month must be between 1 and 13.");
        }

        if (ethMonth <= 12)
        {
            return 30;
        }

        return IsEthiopianLeapYear(ethYear) ? 6 : 5;
    }

    public static int GregorianToJdn(int year, int month, int day)
    {
        int a = (14 - month) / 12;
        int y = year + 4800 - a;
        int m = month + (12 * a) - 3;
        return day + ((153 * m + 2) / 5) + (365 * y) + (y / 4) - (y / 100) + (y / 400) - 32045;
    }

    public static DateTime JdnToGregorian(int jdn)
    {
        int l = jdn + 68569;
        int n = (4 * l) / 146097;
        l -= (146097 * n + 3) / 4;
        int i = (4000 * (l + 1)) / 1461001;
        l = l - ((1461 * i) / 4) + 31;
        int j = (80 * l) / 2447;
        int day = l - ((2447 * j) / 80);
        l = j / 11;
        int month = j + 2 - (12 * l);
        int year = (100 * (n - 49)) + i + l;
        return new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Unspecified);
    }

    public static int EthiopianToJdn(int year, int month, int day)
    {
        if (year < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(year), "Ethiopian year must be >= 1.");
        }

        int maxDay = GetDaysInMonth(year, month);
        if (day < 1 || day > maxDay)
        {
            throw new ArgumentOutOfRangeException(nameof(day), $"Day {day} is invalid for Ethiopian month {month}/{year}.");
        }

        return EthiopicEpochJdn + (365 * (year - 1)) + (year / 4) + (30 * (month - 1)) + (day - 1);
    }

    public static EthiopianDate JdnToEthiopian(int jdn)
    {
        int daysSinceEpoch = jdn - EthiopicEpochJdn;
        if (daysSinceEpoch < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(jdn), "Date precedes Ethiopian Era epoch.");
        }

        int cycles = daysSinceEpoch / 1461;
        int remainder = daysSinceEpoch % 1461;

        int yearInCycle;
        int dayInYear;

        if (remainder < 365)
        {
            yearInCycle = 0;
            dayInYear = remainder;
        }
        else if (remainder < 730)
        {
            yearInCycle = 1;
            dayInYear = remainder - 365;
        }
        else if (remainder < 1096)
        {
            // Year 3 of the 4-year cycle (e.g. 2015, 2019) is the 366-day leap year.
            yearInCycle = 2;
            dayInYear = remainder - 730;
        }
        else
        {
            yearInCycle = 3;
            dayInYear = remainder - 1096;
        }

        int year = (4 * cycles) + yearInCycle + 1;
        int month = (dayInYear / 30) + 1;
        int day = (dayInYear % 30) + 1;

        // JDN 0 corresponds to Monday, so (jdn + 1) % 7 maps directly to System.DayOfWeek.
        var dayOfWeek = (DayOfWeek)((jdn + 1) % 7);

        return new EthiopianDate(year, month, day, dayOfWeek);
    }

    public static EthiopianDate ToEthiopian(DateTime gregorianDate)
    {
        int jdn = GregorianToJdn(gregorianDate.Year, gregorianDate.Month, gregorianDate.Day);
        return JdnToEthiopian(jdn);
    }

    public static DateTime ToGregorian(int ethYear, int ethMonth, int ethDay)
    {
        int jdn = EthiopianToJdn(ethYear, ethMonth, ethDay);
        return JdnToGregorian(jdn);
    }

    public static string GetMonthName(int ethMonth, bool amharic)
    {
        if (ethMonth < 1 || ethMonth > 13)
        {
            throw new ArgumentOutOfRangeException(nameof(ethMonth));
        }

        return amharic ? AmharicMonths[ethMonth - 1] : EnglishMonths[ethMonth - 1];
    }

    public static string GetWeekdayName(DayOfWeek dayOfWeek, bool amharic)
    {
        int index = (int)dayOfWeek;
        return amharic ? AmharicWeekdays[index] : EnglishWeekdays[index];
    }

    public static string FormatEthiopianDate(EthiopianDate date, bool amharic, string eraSuffix)
    {
        string weekday = GetWeekdayName(date.DayOfWeek, amharic);
        string month = GetMonthName(date.Month, amharic);
        return $"{weekday}፣ {month} {date.Day} {date.Year} {eraSuffix}".Replace("፣ ", amharic ? "፣ " : ", ");
    }

    /// <summary>
    /// Formats local time according to Standard24h, Standard12h, or EthiopianTime
    /// (where the day starts at 06:00 local clock, so 07:00 standard = 1:00 Ethiopian time).
    /// </summary>
    public static string FormatTime(DateTime localTime, EthiopianTimeMode mode, bool amharic)
    {
        return mode switch
        {
            EthiopianTimeMode.Standard24h => localTime.ToString("HH:mm", CultureInfo.InvariantCulture),
            EthiopianTimeMode.Standard12h => localTime.ToString("h:mm tt", CultureInfo.InvariantCulture),
            EthiopianTimeMode.EthiopianTime => FormatEthiopianClock(localTime, amharic),
            _ => localTime.ToString("HH:mm", CultureInfo.InvariantCulture)
        };
    }

    private static string FormatEthiopianClock(DateTime localTime, bool amharic)
    {
        int shifted = (localTime.Hour - 6 + 24) % 12;
        int ethHour = shifted == 0 ? 12 : shifted;
        string period = GetEthiopianDayPeriod(localTime.Hour, amharic);
        return $"{ethHour}:{localTime.Minute:D2} {period}";
    }

    private static string GetEthiopianDayPeriod(int standardHour24, bool amharic)
    {
        // TODO: verify translation and regional period boundaries with a native speaker
        if (standardHour24 >= 6 && standardHour24 < 12)
        {
            return amharic ? "ጠዋት" : "Morning";
        }

        if (standardHour24 >= 12 && standardHour24 < 18)
        {
            return amharic ? "ከሰዓት" : "Afternoon";
        }

        if (standardHour24 >= 18 && standardHour24 < 22)
        {
            return amharic ? "ማታ" : "Evening";
        }

        return amharic ? "ሌሊት" : "Night";
    }

    public HolidayOccurrence? GetUpcomingHoliday(DateTime localToday)
    {
        if (_holidayData is null)
        {
            return null;
        }

        DateTime today = localToday.Date;
        EthiopianDate ethToday = ToEthiopian(today);
        var candidates = new List<HolidayOccurrence>();

        foreach (FixedEthiopianHoliday h in _holidayData.FixedEthiopianHolidays ?? [])
        {
            foreach (int yearOffset in new[] { 0, 1 })
            {
                int targetEthYear = ethToday.Year + yearOffset;
                int day = h.PostLeapEthDay.HasValue && IsEthiopianLeapYear(targetEthYear - 1)
                    ? h.PostLeapEthDay.Value
                    : h.EthDay;

                DateTime greg = ToGregorian(targetEthYear, h.EthMonth, day);
                if (greg >= today)
                {
                    candidates.Add(new HolidayOccurrence(
                        h.Id,
                        h.NameEn,
                        h.NameAm,
                        greg,
                        ToEthiopian(greg),
                        h.IsFasting,
                        h.Verified));
                    break;
                }
            }
        }

        foreach (FixedGregorianHoliday h in _holidayData.FixedGregorianHolidays ?? [])
        {
            foreach (int yearOffset in new[] { 0, 1 })
            {
                var greg = new DateTime(today.Year + yearOffset, h.GregMonth, h.GregDay);
                if (greg >= today)
                {
                    candidates.Add(new HolidayOccurrence(
                        h.Id,
                        h.NameEn,
                        h.NameAm,
                        greg,
                        ToEthiopian(greg),
                        h.IsFasting,
                        h.Verified));
                    break;
                }
            }
        }

        foreach (MoveableHoliday h in _holidayData.MoveableHolidays ?? [])
        {
            if (DateTime.TryParseExact(h.GregDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime greg)
                && greg >= today)
            {
                candidates.Add(new HolidayOccurrence(
                    h.Id,
                    h.NameEn,
                    h.NameAm,
                    greg,
                    ToEthiopian(greg),
                    h.IsFasting,
                    h.Verified));
            }
        }

        candidates.Sort((a, b) => a.GregorianDate.CompareTo(b.GregorianDate));
        return candidates.Count > 0 ? candidates[0] : null;
    }

    private static string? LoadEmbeddedHolidaysJson()
    {
        var assembly = typeof(EthiopianCalendarService).Assembly;
        using Stream? stream = assembly.GetManifestResourceStream("Nigat.Assets.holidays.json");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private sealed class HolidayDocument
    {
        public List<FixedEthiopianHoliday>? FixedEthiopianHolidays { get; set; }
        public List<FixedGregorianHoliday>? FixedGregorianHolidays { get; set; }
        public List<MoveableHoliday>? MoveableHolidays { get; set; }
    }

    private sealed class FixedEthiopianHoliday
    {
        public string Id { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string NameAm { get; set; } = string.Empty;
        public int EthMonth { get; set; }
        public int EthDay { get; set; }
        public int? PostLeapEthDay { get; set; }
        public bool IsFasting { get; set; }
        public bool Verified { get; set; }
    }

    private sealed class FixedGregorianHoliday
    {
        public string Id { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string NameAm { get; set; } = string.Empty;
        public int GregMonth { get; set; }
        public int GregDay { get; set; }
        public bool IsFasting { get; set; }
        public bool Verified { get; set; }
    }

    private sealed class MoveableHoliday
    {
        public string Id { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string NameAm { get; set; } = string.Empty;
        public string GregDate { get; set; } = string.Empty;
        public bool IsFasting { get; set; }
        public bool Verified { get; set; }
    }
}

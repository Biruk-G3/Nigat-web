using System;
using Nigat.Core;
using Nigat.Localization;
using Xunit;

namespace Nigat.Tests;

public sealed class EthiopianCalendarTests
{
    [Theory]
    [InlineData(2014, 2021, 9, 11)]
    [InlineData(2015, 2022, 9, 11)]
    [InlineData(2016, 2023, 9, 12)] // Follows 2015 E.C. leap year
    [InlineData(2017, 2024, 9, 11)] // 2024 has Feb 29
    [InlineData(2018, 2025, 9, 11)]
    [InlineData(2019, 2026, 9, 11)]
    [InlineData(2020, 2027, 9, 12)] // Follows 2019 E.C. leap year
    [InlineData(2021, 2028, 9, 11)] // 2028 has Feb 29
    [InlineData(2022, 2029, 9, 11)]
    public void Meskerem1_MatchesExpectedGregorianDateAcrossLeapCycles(
        int ethYear,
        int expectedGregYear,
        int expectedGregMonth,
        int expectedGregDay)
    {
        DateTime converted = EthiopianCalendarService.ToGregorian(ethYear, 1, 1);
        Assert.Equal(new DateTime(expectedGregYear, expectedGregMonth, expectedGregDay), converted);

        EthiopianDate back = EthiopianCalendarService.ToEthiopian(converted);
        Assert.Equal(ethYear, back.Year);
        Assert.Equal(1, back.Month);
        Assert.Equal(1, back.Day);
    }

    [Fact]
    public void Pagume5And6_RespectsEthiopianLeapYearRule()
    {
        Assert.True(EthiopianCalendarService.IsEthiopianLeapYear(2015));
        Assert.False(EthiopianCalendarService.IsEthiopianLeapYear(2016));
        Assert.True(EthiopianCalendarService.IsEthiopianLeapYear(2019));

        Assert.Equal(6, EthiopianCalendarService.GetDaysInMonth(2015, 13));
        Assert.Equal(5, EthiopianCalendarService.GetDaysInMonth(2016, 13));

        // Pagume 6, 2015 E.C. is September 11, 2023.
        Assert.Equal(new DateTime(2023, 9, 11), EthiopianCalendarService.ToGregorian(2015, 13, 6));

        // Pagume 5, 2016 E.C. is September 10, 2024.
        Assert.Equal(new DateTime(2024, 9, 10), EthiopianCalendarService.ToGregorian(2016, 13, 5));

        // Pagume 6 does not exist in non-leap year 2016 E.C.
        Assert.Throws<ArgumentOutOfRangeException>(() => EthiopianCalendarService.ToGregorian(2016, 13, 6));
    }

    [Fact]
    public void RoundTripConversion_SucceedsForEveryDayAcross25Years()
    {
        var start = new DateTime(2005, 1, 1);
        var end = new DateTime(2030, 12, 31);

        int daysTested = 0;
        for (DateTime date = start; date <= end; date = date.AddDays(1))
        {
            EthiopianDate eth = EthiopianCalendarService.ToEthiopian(date);
            Assert.InRange(eth.Month, 1, 13);
            Assert.InRange(eth.Day, 1, EthiopianCalendarService.GetDaysInMonth(eth.Year, eth.Month));
            Assert.Equal(date.DayOfWeek, eth.DayOfWeek);

            DateTime roundTrip = EthiopianCalendarService.ToGregorian(eth.Year, eth.Month, eth.Day);
            Assert.Equal(date, roundTrip);
            daysTested++;
        }

        Assert.True(daysTested > 9000);
    }

    [Fact]
    public void EthiopianClock_StartsAtSixAmLocal()
    {
        Assert.Equal("12:00 Morning", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 6, 0, 0), EthiopianTimeMode.EthiopianTime, amharic: false));
        Assert.Equal("1:00 Morning", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 7, 0, 0), EthiopianTimeMode.EthiopianTime, amharic: false));
        Assert.Equal("6:30 Afternoon", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 12, 30, 0), EthiopianTimeMode.EthiopianTime, amharic: false));
        Assert.Equal("12:00 Evening", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 18, 0, 0), EthiopianTimeMode.EthiopianTime, amharic: false));
        Assert.Equal("1:15 Evening", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 19, 15, 0), EthiopianTimeMode.EthiopianTime, amharic: false));
        Assert.Equal("6:00 Night", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 0, 0, 0), EthiopianTimeMode.EthiopianTime, amharic: false));

        Assert.Equal("1:00 ጠዋት", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 7, 0, 0), EthiopianTimeMode.EthiopianTime, amharic: true));
        Assert.Equal("14:05", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 14, 5, 0), EthiopianTimeMode.Standard24h, amharic: false));
        Assert.Equal("2:05 PM", EthiopianCalendarService.FormatTime(new DateTime(2026, 1, 1, 14, 5, 0), EthiopianTimeMode.Standard12h, amharic: false));
    }

    [Fact]
    public void MonthAndWeekdayNames_AreCompleteInAmharicAndEnglish()
    {
        for (int m = 1; m <= 13; m++)
        {
            Assert.False(string.IsNullOrWhiteSpace(EthiopianCalendarService.GetMonthName(m, amharic: true)));
            Assert.False(string.IsNullOrWhiteSpace(EthiopianCalendarService.GetMonthName(m, amharic: false)));
        }

        Assert.Equal("መስከረም", EthiopianCalendarService.GetMonthName(1, amharic: true));
        Assert.Equal("ጳጉሜን", EthiopianCalendarService.GetMonthName(13, amharic: true));
        Assert.Equal("ሰኞ", EthiopianCalendarService.GetWeekdayName(DayOfWeek.Monday, amharic: true));
        Assert.Equal("እሑድ", EthiopianCalendarService.GetWeekdayName(DayOfWeek.Sunday, amharic: true));
    }

    [Fact]
    public void LocalizationService_SwitchesLiveBetweenEnglishAndAmharic()
    {
        var loc = LocalizationService.Instance;
        loc.SetLanguage("en");
        Assert.Equal("Nigat", loc.GetString("AppName"));
        Assert.Equal("E.C.", loc.GetString("EthiopianEraSuffix"));

        loc.SetLanguage("am");
        Assert.Equal("ንጋት", loc.GetString("AppName"));
        Assert.Equal("ዓ.ም", loc.GetString("EthiopianEraSuffix"));

        loc.SetLanguage("en");
    }

    [Fact]
    public void UpcomingHoliday_ReturnsEnkutatashBeforeMeskerem1()
    {
        var service = new EthiopianCalendarService();
        HolidayOccurrence? next = service.GetUpcomingHoliday(new DateTime(2026, 9, 1));

        Assert.NotNull(next);
        Assert.Equal("enkutatash", next!.Id);
        Assert.Equal(new DateTime(2026, 9, 11), next.GregorianDate);
        Assert.True(next.Verified);
    }
}

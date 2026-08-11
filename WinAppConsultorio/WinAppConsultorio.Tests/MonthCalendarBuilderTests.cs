using WinAppConsultorio.Services;

namespace WinAppConsultorio.Tests;

public sealed class MonthCalendarBuilderTests
{
    [Fact]
    public void Build_CreatesSixWeekGridWithExpectedStates()
    {
        var registeredDates = new[]
        {
            new DateTime(2026, 08, 05),
            new DateTime(2026, 08, 20)
        };

        var month = MonthCalendarBuilder.Build(2026, 8, new DateTime(2026, 08, 20), registeredDates);

        Assert.Equal(42, month.Days.Count);
        Assert.Equal(new DateTime(2026, 07, 27), month.Days[0].Date);
        Assert.Equal(new DateTime(2026, 09, 06), month.Days[^1].Date);

        var registeredDay = Assert.Single(month.Days, day => day.Date == new DateTime(2026, 08, 05));
        var missingDay = Assert.Single(month.Days, day => day.Date == new DateTime(2026, 08, 06));
        var todayDay = Assert.Single(month.Days, day => day.Date == new DateTime(2026, 08, 20));
        var futureDay = Assert.Single(month.Days, day => day.Date == new DateTime(2026, 08, 21));
        var outsideMonthDay = Assert.Single(month.Days, day => day.Date == new DateTime(2026, 07, 27));

        Assert.Equal(CalendarDayState.Registered, registeredDay.State);
        Assert.Equal(CalendarDayState.Missing, missingDay.State);
        Assert.Equal(CalendarDayState.Registered, todayDay.State);
        Assert.True(todayDay.IsToday);
        Assert.Equal(CalendarDayState.Future, futureDay.State);
        Assert.Equal(CalendarDayState.OutsideMonth, outsideMonthDay.State);
        Assert.False(outsideMonthDay.IsSelectable);
        Assert.True(registeredDay.IsSelectable);
        Assert.True(missingDay.IsSelectable);
        Assert.True(todayDay.IsSelectable);
        Assert.False(futureDay.IsSelectable);
    }

    [Fact]
    public void Build_UsesMondayAsFirstColumn()
    {
        var month = MonthCalendarBuilder.Build(2026, 11, new DateTime(2026, 11, 10), []);

        Assert.Equal(DayOfWeek.Monday, month.Days[0].Date.DayOfWeek);
        Assert.Equal(new[] { "Lun", "Mar", "Mie", "Jue", "Vie", "Sab", "Dom" }, month.DayHeaders);
    }
}

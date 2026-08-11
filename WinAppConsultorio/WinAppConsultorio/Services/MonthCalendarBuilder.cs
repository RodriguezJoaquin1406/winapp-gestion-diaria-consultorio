namespace WinAppConsultorio.Services;

public static class MonthCalendarBuilder
{
    private static readonly IReadOnlyList<string> DefaultDayHeaders = ["Lun", "Mar", "Mie", "Jue", "Vie", "Sab", "Dom"];

    public static CalendarMonthModel Build(int year, int month, DateTime today, IEnumerable<DateTime> registeredDates)
    {
        var todayDate = today.Date;
        var firstDayOfMonth = new DateTime(year, month, 1);
        var registeredDateSet = registeredDates
            .Select(date => date.Date)
            .ToHashSet();

        var startOffset = ((int)firstDayOfMonth.DayOfWeek + 6) % 7;
        var firstGridDate = firstDayOfMonth.AddDays(-startOffset);
        var days = new List<CalendarDayModel>(42);

        for (var index = 0; index < 42; index++)
        {
            var date = firstGridDate.AddDays(index);
            var isCurrentMonth = date.Month == month && date.Year == year;
            var isToday = date == todayDate;
            var state = ResolveState(date, isCurrentMonth, todayDate, registeredDateSet);

            days.Add(new CalendarDayModel(
                date,
                state,
                isCurrentMonth,
                isToday,
                isCurrentMonth && date <= todayDate));
        }

        return new CalendarMonthModel(
            year,
            month,
            firstDayOfMonth.ToString("MMMM yyyy"),
            DefaultDayHeaders,
            days);
    }

    private static CalendarDayState ResolveState(DateTime date, bool isCurrentMonth, DateTime today, HashSet<DateTime> registeredDateSet)
    {
        if (!isCurrentMonth)
        {
            return CalendarDayState.OutsideMonth;
        }

        if (date > today)
        {
            return CalendarDayState.Future;
        }

        return registeredDateSet.Contains(date)
            ? CalendarDayState.Registered
            : CalendarDayState.Missing;
    }
}

public sealed record CalendarMonthModel(
    int Year,
    int Month,
    string DisplayName,
    IReadOnlyList<string> DayHeaders,
    IReadOnlyList<CalendarDayModel> Days);

public sealed record CalendarDayModel(
    DateTime Date,
    CalendarDayState State,
    bool IsCurrentMonth,
    bool IsToday,
    bool IsSelectable);

public enum CalendarDayState
{
    OutsideMonth,
    Future,
    Registered,
    Missing
}

using WinAppConsultorio.Data;
using WinAppConsultorio.Services;

namespace WinAppConsultorio.Forms;

public sealed class MonthViewControl : UserControl
{
    private readonly Action<DateTime> _onDaySelected;
    private readonly ConsultorioRepository _repository;
    private readonly Button _nextMonthButton;
    private readonly Button _previousMonthButton;
    private readonly Label _legendLabel;
    private readonly Label _monthLabel;
    private readonly TableLayoutPanel _calendarGrid;
    private DateTime _displayedMonth;

    public MonthViewControl(ConsultorioRepository repository, Action<DateTime> onDaySelected)
    {
        _repository = repository;
        _onDaySelected = onDaySelected;
        _displayedMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        Dock = DockStyle.Fill;

        _previousMonthButton = new Button
        {
            AutoSize = true,
            Text = "< Mes Anterior"
        };
        _previousMonthButton.Click += (_, _) => ChangeMonth(-1);

        _nextMonthButton = new Button
        {
            AutoSize = true,
            Text = "Mes Siguiente >"
        };
        _nextMonthButton.Click += (_, _) => ChangeMonth(1);

        _monthLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };

        _legendLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Text = "Verde: día registrado | Naranja: día transcurrido sin cargar | Gris: fuera de mes o futuro"
        };

        _calendarGrid = new TableLayoutPanel
        {
            ColumnCount = 7,
            Dock = DockStyle.Fill,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            RowCount = 7,
            CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
            Margin = new Padding(0, 16, 0, 0)
        };

        for (var column = 0; column < 7; column++)
        {
            _calendarGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14.2857F));
        }

        _calendarGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        for (var row = 1; row < 7; row++)
        {
            _calendarGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.6667F));
        }

        Controls.Add(BuildLayout());
        ReloadMonth();
    }

    public void SetMonth(int year, int month)
    {
        _displayedMonth = new DateTime(year, month, 1);
        ReloadMonth();
    }

    public void ReloadMonth()
    {
        var registeredDates = _repository.GetRegisteredDatesForMonth(_displayedMonth.Year, _displayedMonth.Month);
        var month = MonthCalendarBuilder.Build(_displayedMonth.Year, _displayedMonth.Month, DateTime.Today, registeredDates);

        _monthLabel.Text = char.ToUpper(month.DisplayName[0]) + month.DisplayName[1..];
        _nextMonthButton.Enabled = _displayedMonth < new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        RenderMonth(month);
    }

    private Control BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var headerLayout = new TableLayoutPanel
        {
            ColumnCount = 3,
            Dock = DockStyle.Fill
        };
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        headerLayout.Controls.Add(_previousMonthButton, 0, 0);
        headerLayout.Controls.Add(_monthLabel, 1, 0);
        headerLayout.Controls.Add(_nextMonthButton, 2, 0);
        _monthLabel.Anchor = AnchorStyles.None;

        root.Controls.Add(headerLayout, 0, 0);
        root.Controls.Add(_legendLabel, 0, 1);
        root.Controls.Add(_calendarGrid, 0, 2);

        return root;
    }

    private void ChangeMonth(int monthDelta)
    {
        var targetMonth = _displayedMonth.AddMonths(monthDelta);
        var currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        if (targetMonth > currentMonth)
        {
            return;
        }

        _displayedMonth = targetMonth;
        ReloadMonth();
    }

    private static Color GetBackColor(CalendarDayModel day)
    {
        return day.State switch
        {
            CalendarDayState.Registered => Color.FromArgb(212, 242, 218),
            CalendarDayState.Missing => Color.FromArgb(255, 230, 204),
            CalendarDayState.Future => Color.FromArgb(235, 235, 235),
            _ => Color.FromArgb(245, 245, 245)
        };
    }

    private static Color GetForeColor(CalendarDayModel day)
    {
        return day.State switch
        {
            CalendarDayState.Registered => Color.FromArgb(27, 94, 32),
            CalendarDayState.Missing => Color.FromArgb(140, 74, 0),
            CalendarDayState.Future => Color.Gray,
            _ => Color.Silver
        };
    }

    private void RenderMonth(CalendarMonthModel month)
    {
        _calendarGrid.SuspendLayout();
        _calendarGrid.Controls.Clear();

        for (var column = 0; column < month.DayHeaders.Count; column++)
        {
            var header = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Text = month.DayHeaders[column],
                TextAlign = ContentAlignment.MiddleCenter
            };

            _calendarGrid.Controls.Add(header, column, 0);
        }

        for (var index = 0; index < month.Days.Count; index++)
        {
            var day = month.Days[index];
            var row = (index / 7) + 1;
            var column = index % 7;

            var button = new Button
            {
                BackColor = GetBackColor(day),
                Dock = DockStyle.Fill,
                Enabled = day.IsSelectable,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", day.IsToday ? 10F : 9F, day.IsToday ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = GetForeColor(day),
                Margin = new Padding(0),
                Text = day.Date.Day.ToString(),
                TextAlign = ContentAlignment.TopLeft,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = day.IsToday ? Color.SteelBlue : Color.Gainsboro;
            button.FlatAppearance.BorderSize = day.IsToday ? 2 : 1;

            if (day.IsSelectable)
            {
                button.Click += (_, _) => _onDaySelected(day.Date);
            }

            _calendarGrid.Controls.Add(button, column, row);
        }

        _calendarGrid.ResumeLayout();
    }
}

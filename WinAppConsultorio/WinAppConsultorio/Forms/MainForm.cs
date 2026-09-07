using WinAppConsultorio.Data;

namespace WinAppConsultorio.Forms;

public sealed class MainForm : Form
{
    private readonly Panel _contentHostPanel;
    private readonly Label _sectionDescriptionLabel;
    private readonly Label _sectionTitleLabel;
    private readonly DailyEntryControl _dailyEntryControl;
    private readonly DoctorManagementControl _doctorManagementControl;
    private readonly MonthViewControl _monthViewControl;
    private readonly ExpensesControl _expensesControl;
    private readonly HistoryControl _historyControl;
    private readonly SeniasControl _seniasControl;

    public MainForm(string databasePath)
    {
        Text = "Gestor de Consultorio";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1120, 720);
        ClientSize = new Size(1360, 860);
        WindowState = FormWindowState.Maximized;

        var repository = new ConsultorioRepository(databasePath);
        _dailyEntryControl = new DailyEntryControl(repository);
        _doctorManagementControl = new DoctorManagementControl(repository, _dailyEntryControl.RefreshCatalogs);
        _monthViewControl = new MonthViewControl(repository, NavigateToDailyEntry);
        _expensesControl = new ExpensesControl(repository, _dailyEntryControl.RefreshCatalogs);
        _historyControl = new HistoryControl(repository, NavigateToMonthView);
        _seniasControl = new SeniasControl(repository, _dailyEntryControl.RefreshCatalogs);
        _dailyEntryControl.DaySaved += _ =>
        {
            _monthViewControl.ReloadMonth();
            _historyControl.LoadHistory();
            _doctorManagementControl.ReloadDoctorCards();
            _seniasControl.LoadSenias();
        };

        var navigationPanel = new Panel
        {
            BackColor = Color.FromArgb(32, 34, 43),
            Dock = DockStyle.Left,
            Padding = new Padding(12),
            Width = 240
        };

        var appTitleLabel = new Label
        {
            AutoSize = false,
            Dock = DockStyle.Top,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = Color.White,
            Height = 72,
            Text = "Consultorio\r\nOdontológico"
        };

        var menuPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(0, 12, 0, 0)
        };

        menuPanel.Controls.Add(CreateMenuButton("Ingreso Diario", () => ShowSection(
            "Ingreso Diario",
            "Carga y edición de la jornada seleccionada, con notas, doctores activos y gastos del día.",
            _dailyEntryControl)));
        menuPanel.Controls.Add(CreateMenuButton("Vista de Mes", () => ShowSection(
            "Vista de Mes",
            "Calendario mensual para navegar por días trabajados, pendientes o futuros.",
            _monthViewControl,
            () => _monthViewControl.ReloadMonth())));
        menuPanel.Controls.Add(CreateMenuButton("Doctores", () => ShowSection(
            "Gestión de Doctores",
            "Métricas y estadísticas acumuladas por profesional y administración de doctores.",
            _doctorManagementControl,
            () => _doctorManagementControl.ReloadDoctorCards())));
        menuPanel.Controls.Add(CreateMenuButton("Gastos", () => ShowSection(
            "Reporte de Gastos",
            "Consulta por rango de fechas, totales por categoría y detalle histórico de egresos.",
            _expensesControl,
            () => _expensesControl.LoadReport())));
        menuPanel.Controls.Add(CreateMenuButton("Histórico", () => ShowSection(
            "Histórico Global",
            "Resumen anual por mes con navegación hacia la vista de calendario.",
            _historyControl,
            () => _historyControl.LoadHistory())));
        menuPanel.Controls.Add(CreateMenuButton("Señas", () => ShowSection(
            "Gestión de Señas",
            "Registro de señas de pacientes, control de montos activos y seguimiento de señas consumidas.",
            _seniasControl,
            () => _seniasControl.LoadSenias())));

        navigationPanel.Controls.Add(menuPanel);
        navigationPanel.Controls.Add(appTitleLabel);

        _sectionTitleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 22F, FontStyle.Bold)
        };

        _sectionDescriptionLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11F),
            MaximumSize = new Size(900, 0)
        };

        _contentHostPanel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 16, 0, 0)
        };

        var databasePathLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 9F),
            Text = $"Base de datos local: {databasePath}"
        };

        var contentLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(28),
            RowCount = 4
        };
        contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        contentLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        contentLayout.Controls.Add(_sectionTitleLabel, 0, 0);
        contentLayout.Controls.Add(_sectionDescriptionLabel, 0, 1);
        contentLayout.Controls.Add(_contentHostPanel, 0, 2);
        contentLayout.Controls.Add(databasePathLabel, 0, 3);

        var contentPanel = new Panel
        {
            BackColor = Color.White,
            Dock = DockStyle.Fill
        };
        contentPanel.Controls.Add(contentLayout);

        Controls.Add(contentPanel);
        Controls.Add(navigationPanel);

        ShowSection(
            "Ingreso Diario",
            "Carga y edición de la jornada seleccionada, con notas, doctores activos y gastos del día.",
            _dailyEntryControl);
    }

    private Button CreateMenuButton(string text, Action onClick)
    {
        var button = new Button
        {
            BackColor = Color.FromArgb(46, 49, 62),
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.White,
            Height = 44,
            Margin = new Padding(0, 0, 0, 8),
            Text = text,
            TextAlign = ContentAlignment.MiddleLeft,
            Width = 200
        };

        button.FlatAppearance.BorderSize = 0;
        button.Click += (_, _) => onClick();

        return button;
    }

    private void NavigateToDailyEntry(DateTime date)
    {
        _dailyEntryControl.ShowDay(date);
        ShowSection(
            "Ingreso Diario",
            "Carga y edición de la jornada seleccionada, con notas, doctores activos y gastos del día.",
            _dailyEntryControl);
    }

    private void NavigateToMonthView(int year, int month)
    {
        _monthViewControl.SetMonth(year, month);
        ShowSection(
            "Vista de Mes",
            "Calendario mensual para navegar por días trabajados, pendientes o futuros.",
            _monthViewControl);
    }

    private void ShowSection(string title, string description, Control control, Action? beforeShow = null)
    {
        beforeShow?.Invoke();
        _sectionTitleLabel.Text = title;
        _sectionDescriptionLabel.Text = description;

        if (_contentHostPanel.Controls.Count == 1 && ReferenceEquals(_contentHostPanel.Controls[0], control))
        {
            return;
        }

        _contentHostPanel.Controls.Clear();
        control.Dock = DockStyle.Fill;
        _contentHostPanel.Controls.Add(control);
    }
}

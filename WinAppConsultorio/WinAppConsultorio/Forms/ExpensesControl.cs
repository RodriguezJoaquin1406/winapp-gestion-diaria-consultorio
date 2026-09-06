using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class ExpensesControl : UserControl
{
    private readonly ConsultorioRepository _repository;
    private readonly Action? _onCategoriesChanged;
    private readonly DateTimePicker _fromDatePicker;
    private readonly DateTimePicker _toDatePicker;
    private readonly Button _filterButton;
    private readonly Button _manageCategoriesButton;
    private readonly ListView _totalsListView;
    private readonly ListView _expensesListView;
    private readonly Label _totalAmountLabel;

    public ExpensesControl(ConsultorioRepository repository, Action? onCategoriesChanged = null)
    {
        _repository = repository;
        _onCategoriesChanged = onCategoriesChanged;
        Dock = DockStyle.Fill;

        var today = DateTime.Today;
        var firstDayOfMonth = new DateTime(today.Year, today.Month, 1);

        _fromDatePicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = firstDayOfMonth,
            Width = 110
        };

        _toDatePicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Value = today,
            Width = 110
        };

        _filterButton = new Button
        {
            AutoSize = true,
            Text = "Filtrar / Actualizar"
        };
        _filterButton.Click += (_, _) => LoadReport();

        _manageCategoriesButton = new Button
        {
            AutoSize = true,
            Text = "Administrar Categorías..."
        };
        _manageCategoriesButton.Click += (_, _) => OpenCategoryManagement();

        _totalsListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _totalsListView.Columns.Add("Categoría", 220);
        _totalsListView.Columns.Add("Cantidad Gastos", 120);
        _totalsListView.Columns.Add("Total Acumulado", 140);

        _expensesListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _expensesListView.Columns.Add("Fecha", 100);
        _expensesListView.Columns.Add("Categoría", 180);
        _expensesListView.Columns.Add("Descripción", 300);
        _expensesListView.Columns.Add("Monto", 120);
        _expensesListView.Columns.Add("Descuenta de Caja", 130);

        _totalAmountLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 34, 43),
            Margin = new Padding(0, 8, 0, 0)
        };

        Controls.Add(BuildLayout());
        LoadReport();
    }

    private Control BuildLayout()
    {
        var mainLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 4
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 180F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Filter panel
        var filterPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        filterPanel.Controls.Add(new Label { AutoSize = true, Text = "Desde:", Margin = new Padding(0, 6, 4, 0) });
        filterPanel.Controls.Add(_fromDatePicker);
        filterPanel.Controls.Add(new Label { AutoSize = true, Text = "Hasta:", Margin = new Padding(12, 6, 4, 0) });
        filterPanel.Controls.Add(_toDatePicker);
        filterPanel.Controls.Add(_filterButton);
        filterPanel.Controls.Add(_manageCategoriesButton);

        // Group for totals
        var totalsGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Totales Consolidados por Categoría",
            Padding = new Padding(8),
            Margin = new Padding(0, 0, 0, 10)
        };
        totalsGroup.Controls.Add(_totalsListView);

        // Group for details
        var detailsGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Detalle Individual de Gastos en el Período",
            Padding = new Padding(8)
        };
        detailsGroup.Controls.Add(_expensesListView);

        mainLayout.Controls.Add(filterPanel, 0, 0);
        mainLayout.Controls.Add(totalsGroup, 0, 1);
        mainLayout.Controls.Add(detailsGroup, 0, 2);
        mainLayout.Controls.Add(_totalAmountLabel, 0, 3);

        return mainLayout;
    }

    public void LoadReport()
    {
        var fromDate = _fromDatePicker.Value.Date;
        var toDate = _toDatePicker.Value.Date;

        if (fromDate > toDate)
        {
            MessageBox.Show(
                "La fecha 'Desde' no puede ser posterior a la fecha 'Hasta'.",
                "Rango de Fechas Inválido",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        // Totals
        _totalsListView.Items.Clear();
        var totals = _repository.GetExpenseTotalsByCategory(fromDate, toDate);
        decimal grandTotal = 0m;

        foreach (var total in totals)
        {
            var item = new ListViewItem(total.NombreCategoria);
            item.SubItems.Add(total.CantidadGastos.ToString());
            item.SubItems.Add($"${total.TotalMonto:N2}");
            _totalsListView.Items.Add(item);
            grandTotal += total.TotalMonto;
        }

        // Details
        _expensesListView.Items.Clear();
        var expenses = _repository.GetExpensesByDateRange(fromDate, toDate);

        foreach (var expense in expenses)
        {
            var item = new ListViewItem(expense.Fecha.ToString("dd/MM/yyyy"));
            item.SubItems.Add(expense.NombreCategoria);
            item.SubItems.Add(expense.Descripcion);
            item.SubItems.Add($"${expense.Monto:N2}");
            item.SubItems.Add(expense.SeDescuentaCaja ? "Sí" : "No");
            _expensesListView.Items.Add(item);
        }

        _totalAmountLabel.Text = $"Total Egresos en el Período: ${grandTotal:N2} ({expenses.Count} registros)";
    }

    private void OpenCategoryManagement()
    {
        using var form = new CategoryManagementForm(_repository, () =>
        {
            _onCategoriesChanged?.Invoke();
            LoadReport();
        });

        form.ShowDialog(this);
    }
}

using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class DailyEntryControl : UserControl
{
    public event Action<DateTime>? DaySaved;

    private readonly ConsultorioRepository _repository;
    private readonly DateTimePicker _datePicker;
    private readonly Button _prevDayButton;
    private readonly Button _nextDayButton;
    private readonly Label _dayNameLabel;

    // Doctor section controls
    private readonly ComboBox _doctorComboBox;
    private readonly NumericUpDown _doctorTotalNumeric;
    private readonly NumericUpDown _doctorGainNumeric;
    private readonly NumericUpDown _clinicGainNumeric;
    private readonly NumericUpDown _cashNumeric;
    private readonly NumericUpDown _transferNumeric;
    private readonly ComboBox _seniaComboBox;
    private readonly Button _addDoctorButton;
    private readonly Button _removeDoctorButton;
    private readonly ListView _doctorsListView;

    // Expense section controls
    private readonly ComboBox _categoryComboBox;
    private readonly TextBox _descriptionTextBox;
    private readonly NumericUpDown _expenseAmountNumeric;
    private readonly Button _expensePaymentMethodButton;
    private readonly Button _addExpenseButton;
    private readonly Button _removeExpenseButton;
    private readonly ListView _expensesListView;
    private bool _expenseIsCash = true;

    // Bottom section controls
    private readonly TextBox _notesTextBox;
    private readonly Label _recaudacionLabel;
    private readonly Label _ingresosDesgloseLabel;
    private readonly Label _gastosDesgloseLabel;
    private readonly Label _saldoCajaLabel;
    private readonly Label _gananciaNetaLabel;
    private readonly Button _saveButton;
    private readonly Label _statusLabel;

    // State lists
    private readonly List<Doctor> _activeDoctors = [];
    private readonly List<CategoriaGasto> _activeCategories = [];
    private readonly List<Senia> _activeSenias = [];
    private readonly List<JornadaDoctor> _doctorEntries = [];
    private readonly List<GastoJornada> _expenseEntries = [];

    public DailyEntryControl(ConsultorioRepository repository)
    {
        _repository = repository;
        Dock = DockStyle.Fill;

        _datePicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            MaxDate = DateTime.Today,
            Value = DateTime.Today,
            Width = 130
        };
        _datePicker.ValueChanged += (_, _) => LoadDay(_datePicker.Value.Date);

        _prevDayButton = new Button { AutoSize = true, Text = "< Día Anterior" };
        _prevDayButton.Click += (_, _) => ChangeDay(-1);

        _nextDayButton = new Button { AutoSize = true, Text = "Día Siguiente >" };
        _nextDayButton.Click += (_, _) => ChangeDay(1);

        _dayNameLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(24, 90, 188),
            Anchor = AnchorStyles.Left,
            Margin = new Padding(12, 6, 0, 0)
        };

        // Doctor section
        _doctorComboBox = new ComboBox
        {
            DisplayMember = nameof(Doctor.Nombre),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 200
        };

        _doctorTotalNumeric = CreateMoneyInput(allowDecimals: true, bold: true);
        _doctorGainNumeric = CreateMoneyInput(allowDecimals: true);
        _clinicGainNumeric = CreateMoneyInput(allowDecimals: true);
        _cashNumeric = CreateMoneyInput(allowDecimals: true);
        _transferNumeric = CreateMoneyInput(allowDecimals: true);

        _seniaComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 240
        };

        _addDoctorButton = new Button { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Text = "Agregar Doctor" };
        _addDoctorButton.Click += (_, _) => AddDoctorEntry();

        _removeDoctorButton = new Button { AutoSize = true, Enabled = false, Text = "Quitar Doctor Seleccionado" };
        _removeDoctorButton.Click += (_, _) => RemoveSelectedDoctor();

        _doctorsListView = CreateListView([
            ("Doctor", 180),
            ("Total", 100),
            ("Ganancia Doctor", 120),
            ("Ganancia Consultorio", 140),
            ("Efectivo", 95),
            ("Transferencia", 105),
            ("Seña", 140)
        ]);
        _doctorsListView.SelectedIndexChanged += (_, _) => _removeDoctorButton.Enabled = _doctorsListView.SelectedItems.Count > 0;

        // Expense section
        _categoryComboBox = new ComboBox
        {
            DisplayMember = nameof(CategoriaGasto.Nombre),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 180
        };

        _descriptionTextBox = new TextBox { Width = 220 };
        _expenseAmountNumeric = CreateMoneyInput(allowDecimals: true);

        _expensePaymentMethodButton = new Button
        {
            AutoSize = true,
            BackColor = Color.FromArgb(232, 245, 233),
            ForeColor = Color.FromArgb(27, 94, 32),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Text = "Pago: Efectivo (Caja)",
            Width = 160
        };
        _expensePaymentMethodButton.Click += (_, _) => ToggleExpensePaymentMethod();

        _addExpenseButton = new Button { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Text = "Agregar Gasto" };
        _addExpenseButton.Click += (_, _) => AddExpenseEntry();

        _removeExpenseButton = new Button { AutoSize = true, Enabled = false, Text = "Quitar Gasto Seleccionado" };
        _removeExpenseButton.Click += (_, _) => RemoveSelectedExpense();

        _expensesListView = CreateListView([
            ("Categoría", 180),
            ("Descripción", 260),
            ("Monto", 110),
            ("Forma de Pago", 150)
        ]);
        _expensesListView.SelectedIndexChanged += (_, _) => _removeExpenseButton.Enabled = _expensesListView.SelectedItems.Count > 0;

        // Bottom section
        _notesTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };

        _recaudacionLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 9.5F) };
        _ingresosDesgloseLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(60, 64, 67) };
        _gastosDesgloseLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), ForeColor = Color.FromArgb(60, 64, 67) };
        _saldoCajaLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 10.5F, FontStyle.Bold), ForeColor = Color.FromArgb(24, 90, 188) };
        _gananciaNetaLabel = new Label { AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Color.FromArgb(19, 115, 51) };

        _saveButton = new Button
        {
            AutoSize = true,
            BackColor = Color.FromArgb(24, 90, 188),
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.White,
            Padding = new Padding(12, 6, 12, 6),
            Text = "Guardar Jornada"
        };
        _saveButton.Click += (_, _) => SaveCurrentDay();

        _statusLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Italic),
            ForeColor = Color.DimGray,
            Margin = new Padding(0, 4, 0, 0)
        };

        Controls.Add(BuildLayout());
        RefreshCatalogs();
        LoadDay(_datePicker.Value.Date);
    }

    public void ShowDay(DateTime date)
    {
        _datePicker.Value = date.Date > DateTime.Today ? DateTime.Today : date.Date;
    }

    public void RefreshCatalogs()
    {
        _activeDoctors.Clear();
        _activeDoctors.AddRange(_repository.GetActiveDoctors());
        _doctorComboBox.DataSource = null;
        _doctorComboBox.DataSource = _activeDoctors;

        _activeCategories.Clear();
        _activeCategories.AddRange(_repository.GetActiveCategories());
        _categoryComboBox.DataSource = null;
        _categoryComboBox.DataSource = _activeCategories;

        ReloadSeniasCombo();
    }

    private void ReloadSeniasCombo()
    {
        _activeSenias.Clear();
        _activeSenias.AddRange(_repository.GetActiveSenias());

        _seniaComboBox.Items.Clear();
        _seniaComboBox.Items.Add("(Sin seña)");
        foreach (var senia in _activeSenias)
        {
            _seniaComboBox.Items.Add(senia);
        }
        _seniaComboBox.SelectedIndex = 0;
    }

    private Control BuildLayout()
    {
        var mainLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(6),
            RowCount = 4
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));             // Header
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));          // Doctors
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 32F));          // Expenses
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));          // Notes & Totals

        // 1. Header
        var headerFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 6),
            WrapContents = false
        };
        headerFlow.Controls.Add(_prevDayButton);
        headerFlow.Controls.Add(_datePicker);
        headerFlow.Controls.Add(_nextDayButton);
        headerFlow.Controls.Add(_dayNameLabel);

        // 2. Doctors GroupBox
        var doctorsGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Padding(8),
            Text = "Doctores de la Jornada"
        };
        doctorsGroup.Controls.Add(BuildDoctorsPanel());

        // 3. Expenses GroupBox
        var expensesGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Padding(8),
            Text = "Gastos de la Jornada"
        };
        expensesGroup.Controls.Add(BuildExpensesPanel());

        // 4. Bottom Area (Notes + Totals)
        var bottomTable = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            RowCount = 1
        };
        bottomTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        bottomTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));

        var notesGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Padding(8),
            Text = "Notas de la Jornada"
        };
        notesGroup.Controls.Add(_notesTextBox);

        var totalsGroup = new GroupBox
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Padding = new Padding(10),
            Text = "Resumen de Jornada y Caja"
        };
        totalsGroup.Controls.Add(BuildTotalsPanel());

        bottomTable.Controls.Add(notesGroup, 0, 0);
        bottomTable.Controls.Add(totalsGroup, 1, 0);

        mainLayout.Controls.Add(headerFlow, 0, 0);
        mainLayout.Controls.Add(doctorsGroup, 0, 1);
        mainLayout.Controls.Add(expensesGroup, 0, 2);
        mainLayout.Controls.Add(bottomTable, 0, 3);

        return mainLayout;
    }

    private Control BuildDoctorsPanel()
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        // Inputs Row 1: Doctor, Total, Doctor Gain, Clinic Gain
        var row1 = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        row1.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Doctor:", Margin = new Padding(0, 6, 4, 0) });
        row1.Controls.Add(_doctorComboBox);
        row1.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Text = "Ganancia Total:", Margin = new Padding(8, 6, 4, 0) });
        row1.Controls.Add(_doctorTotalNumeric);
        row1.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Ganancia Doctor:", Margin = new Padding(8, 6, 4, 0) });
        row1.Controls.Add(_doctorGainNumeric);
        row1.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Ganancia Consultorio:", Margin = new Padding(8, 6, 4, 0) });
        row1.Controls.Add(_clinicGainNumeric);

        // Inputs Row 2: Efectivo, Transferencia, Seña, Agregar, Quitar
        var row2 = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, 4, 0, 6) };
        row2.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Efectivo:", Margin = new Padding(0, 6, 4, 0) });
        row2.Controls.Add(_cashNumeric);
        row2.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Transferencia:", Margin = new Padding(8, 6, 4, 0) });
        row2.Controls.Add(_transferNumeric);
        row2.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Seña:", Margin = new Padding(8, 6, 4, 0) });
        row2.Controls.Add(_seniaComboBox);
        row2.Controls.Add(_addDoctorButton);
        row2.Controls.Add(_removeDoctorButton);

        panel.Controls.Add(row1, 0, 0);
        panel.Controls.Add(row2, 0, 1);
        panel.Controls.Add(_doctorsListView, 0, 2);

        return panel;
    }

    private Control BuildExpensesPanel()
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 2
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var inputRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, 0, 0, 6) };
        inputRow.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Categoría:", Margin = new Padding(0, 6, 4, 0) });
        inputRow.Controls.Add(_categoryComboBox);
        inputRow.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Descripción:", Margin = new Padding(8, 6, 4, 0) });
        inputRow.Controls.Add(_descriptionTextBox);
        inputRow.Controls.Add(new Label { AutoSize = true, Font = new Font("Segoe UI", 9F), Text = "Monto:", Margin = new Padding(8, 6, 4, 0) });
        inputRow.Controls.Add(_expenseAmountNumeric);
        inputRow.Controls.Add(_expensePaymentMethodButton);
        inputRow.Controls.Add(_addExpenseButton);
        inputRow.Controls.Add(_removeExpenseButton);

        panel.Controls.Add(inputRow, 0, 0);
        panel.Controls.Add(_expensesListView, 0, 1);

        return panel;
    }

    private Control BuildTotalsPanel()
    {
        var panel = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 7
        };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(_recaudacionLabel, 0, 0);
        panel.Controls.Add(_ingresosDesgloseLabel, 0, 1);
        panel.Controls.Add(_gastosDesgloseLabel, 0, 2);
        panel.Controls.Add(_saldoCajaLabel, 0, 3);
        panel.Controls.Add(_gananciaNetaLabel, 0, 4);

        var buttonFlow = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 6, 0, 0) };
        buttonFlow.Controls.Add(_saveButton);
        panel.Controls.Add(buttonFlow, 0, 5);
        panel.Controls.Add(_statusLabel, 0, 6);

        return panel;
    }

    private void ToggleExpensePaymentMethod()
    {
        _expenseIsCash = !_expenseIsCash;
        if (_expenseIsCash)
        {
            _expensePaymentMethodButton.BackColor = Color.FromArgb(232, 245, 233);
            _expensePaymentMethodButton.ForeColor = Color.FromArgb(27, 94, 32);
            _expensePaymentMethodButton.Text = "Pago: Efectivo (Caja)";
        }
        else
        {
            _expensePaymentMethodButton.BackColor = Color.FromArgb(227, 242, 253);
            _expensePaymentMethodButton.ForeColor = Color.FromArgb(13, 71, 161);
            _expensePaymentMethodButton.Text = "Pago: Transferencia";
        }
    }

    private void AddDoctorEntry()
    {
        if (_doctorComboBox.SelectedItem is not Doctor doctor)
        {
            ShowStatus("Seleccione un doctor activo.", Color.Firebrick);
            return;
        }

        if (_doctorEntries.Any(e => e.DoctorId == doctor.DoctorId))
        {
            ShowStatus($"El doctor '{doctor.Nombre}' ya fue agregado a esta jornada.", Color.Firebrick);
            return;
        }

        var total = _doctorTotalNumeric.Value;
        var docGain = _doctorGainNumeric.Value;
        var clinicGain = _clinicGainNumeric.Value;

        if (total < 0 || docGain < 0 || clinicGain < 0)
        {
            ShowStatus("Los montos no pueden ser negativos.", Color.Firebrick);
            return;
        }

        if (docGain + clinicGain != total)
        {
            ShowStatus($"La suma de Ganancia Doctor (${docGain:N2}) + Ganancia Consultorio (${clinicGain:N2}) debe ser igual a la Ganancia Total (${total:N2}).", Color.Firebrick);
            return;
        }

        var cash = _cashNumeric.Value;
        var transfer = _transferNumeric.Value;
        var senia = _seniaComboBox.SelectedItem as Senia;
        var seniaAmount = senia?.Monto ?? 0m;

        if (senia != null && _doctorEntries.Any(e => e.MontoGananciaSenia?.SeniaId == senia.SeniaId))
        {
            ShowStatus($"La seña '{senia.NombrePaciente}' ya fue asignada a otro doctor en este día.", Color.Firebrick);
            return;
        }

        var paymentSum = cash + transfer + seniaAmount;
        if (paymentSum != total)
        {
            ShowStatus($"El desglose de pagos (Efectivo: ${cash:N2} + Transf: ${transfer:N2} + Seña: ${seniaAmount:N2} = ${paymentSum:N2}) debe coincidir con la Ganancia Total (${total:N2}).", Color.Firebrick);
            return;
        }

        _doctorEntries.Add(new JornadaDoctor
        {
            Fecha = _datePicker.Value.Date,
            DoctorId = doctor.DoctorId,
            NombreDoctor = doctor.Nombre,
            GananciaTotal = total,
            GananciaDoctor = docGain,
            GananciaConsultorio = clinicGain,
            MontoGananciaEfectivo = cash,
            MontoGananciaTransferencia = transfer,
            MontoGananciaSenia = senia
        });

        // Reset inputs
        _doctorTotalNumeric.Value = 0;
        _doctorGainNumeric.Value = 0;
        _clinicGainNumeric.Value = 0;
        _cashNumeric.Value = 0;
        _transferNumeric.Value = 0;
        _seniaComboBox.SelectedIndex = 0;

        RenderDoctorsList();
        UpdateTotalsPanel();
        ShowStatus("Doctor agregado a la jornada.", Color.SeaGreen);
    }

    private void RemoveSelectedDoctor()
    {
        if (_doctorsListView.SelectedItems.Count > 0 && _doctorsListView.SelectedItems[0].Tag is JornadaDoctor entry)
        {
            _doctorEntries.Remove(entry);
            RenderDoctorsList();
            UpdateTotalsPanel();
            ShowStatus("Doctor quitado de la jornada.", Color.DimGray);
        }
    }

    private void AddExpenseEntry()
    {
        if (_categoryComboBox.SelectedItem is not CategoriaGasto category)
        {
            ShowStatus("Seleccione una categoría de gasto activa.", Color.Firebrick);
            return;
        }

        var amount = _expenseAmountNumeric.Value;
        if (amount <= 0)
        {
            ShowStatus("El monto del gasto debe ser mayor a cero.", Color.Firebrick);
            return;
        }

        _expenseEntries.Add(new GastoJornada
        {
            Fecha = _datePicker.Value.Date,
            CategoriaId = category.CategoriaId,
            NombreCategoria = category.Nombre,
            Descripcion = _descriptionTextBox.Text.Trim(),
            Monto = amount,
            SeDescuentaCaja = _expenseIsCash
        });

        _descriptionTextBox.Clear();
        _expenseAmountNumeric.Value = 0;

        RenderExpensesList();
        UpdateTotalsPanel();
        ShowStatus("Gasto agregado a la jornada.", Color.SeaGreen);
    }

    private void RemoveSelectedExpense()
    {
        if (_expensesListView.SelectedItems.Count > 0 && _expensesListView.SelectedItems[0].Tag is GastoJornada entry)
        {
            _expenseEntries.Remove(entry);
            RenderExpensesList();
            UpdateTotalsPanel();
            ShowStatus("Gasto quitado de la jornada.", Color.DimGray);
        }
    }

    private void LoadDay(DateTime date)
    {
        var culture = new System.Globalization.CultureInfo("es-ES");
        _dayNameLabel.Text = date.ToString("dddd, dd 'de' MMMM 'de' yyyy", culture);

        _nextDayButton.Enabled = date < DateTime.Today;

        var dia = _repository.GetDia(date);
        _notesTextBox.Text = dia.Notas;

        _doctorEntries.Clear();
        _doctorEntries.AddRange(dia.Doctores);

        _expenseEntries.Clear();
        _expenseEntries.AddRange(dia.Gastos);

        ReloadSeniasCombo();
        RenderDoctorsList();
        RenderExpensesList();
        UpdateTotalsPanel();

        _statusLabel.Text = string.Empty;
    }

    private void ChangeDay(int delta)
    {
        var newDate = _datePicker.Value.Date.AddDays(delta);
        if (newDate <= DateTime.Today)
        {
            _datePicker.Value = newDate;
        }
    }

    private void RenderDoctorsList()
    {
        _doctorsListView.Items.Clear();

        foreach (var doc in _doctorEntries)
        {
            var item = new ListViewItem(doc.NombreDoctor)
            {
                Tag = doc
            };
            item.SubItems.Add($"${doc.GananciaTotal:N2}");
            item.SubItems.Add($"${doc.GananciaDoctor:N2}");
            item.SubItems.Add($"${doc.GananciaConsultorio:N2}");
            item.SubItems.Add($"${doc.MontoGananciaEfectivo:N2}");
            item.SubItems.Add($"${doc.MontoGananciaTransferencia:N2}");
            item.SubItems.Add(doc.MontoGananciaSenia != null ? doc.MontoGananciaSenia.ToString() : "-");

            _doctorsListView.Items.Add(item);
        }

        _removeDoctorButton.Enabled = false;
    }

    private void RenderExpensesList()
    {
        _expensesListView.Items.Clear();

        foreach (var expense in _expenseEntries)
        {
            var item = new ListViewItem(expense.NombreCategoria)
            {
                Tag = expense
            };
            item.SubItems.Add(expense.Descripcion);
            item.SubItems.Add($"${expense.Monto:N2}");
            item.SubItems.Add(expense.SeDescuentaCaja ? "Efectivo (Caja)" : "Transferencia");

            _expensesListView.Items.Add(item);
        }

        _removeExpenseButton.Enabled = false;
    }

    private void UpdateTotalsPanel()
    {
        var dia = new Dia
        {
            Fecha = _datePicker.Value.Date,
            Doctores = _doctorEntries,
            Gastos = _expenseEntries
        };

        _recaudacionLabel.Text = $"Recaudación Total: ${dia.RecaudacionTotal:N2}";
        _ingresosDesgloseLabel.Text = $"Ingresos: Efectivo: ${dia.TotalEfectivoIngresado:N2}  |  Transferencia: ${dia.TotalTransferenciaIngresado:N2}  |  Señas: ${dia.TotalSeniasIngresado:N2}";
        _gastosDesgloseLabel.Text = $"Gastos Totales: ${dia.TotalGastos:N2} (Caja: ${dia.TotalGastosEfectivoCaja:N2}  |  Transf: ${dia.TotalGastosTransferencia:N2})";
        _saldoCajaLabel.Text = $"Saldo Efectivo en Caja: ${dia.SaldoEfectivoEnCaja:N2}";

        var neta = dia.GananciaNetaGlobal;
        _gananciaNetaLabel.ForeColor = neta >= 0 ? Color.FromArgb(19, 115, 51) : Color.FromArgb(197, 34, 31);
        _gananciaNetaLabel.Text = $"Ganancia Neta del Día: ${neta:N2}";
    }

    private void SaveCurrentDay()
    {
        try
        {
            var day = new Dia
            {
                Fecha = _datePicker.Value.Date,
                Notas = _notesTextBox.Text,
                Doctores = _doctorEntries,
                Gastos = _expenseEntries
            };

            _repository.SaveDia(day);
            RefreshCatalogs();
            LoadDay(day.Fecha);
            ShowStatus("Jornada guardada correctamente.", Color.SeaGreen);
            DaySaved?.Invoke(day.Fecha);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }

    private static NumericUpDown CreateMoneyInput(bool allowDecimals, bool bold = false)
    {
        var input = new NumericUpDown
        {
            DecimalPlaces = allowDecimals ? 2 : 0,
            Font = new Font("Segoe UI", 9F, bold ? FontStyle.Bold : FontStyle.Regular),
            Maximum = 10_000_000,
            Minimum = 0,
            ThousandsSeparator = true,
            Width = 110
        };
        return input;
    }

    private static ListView CreateListView((string Text, int Width)[] columns)
    {
        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F),
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };

        foreach (var (text, width) in columns)
        {
            listView.Columns.Add(text, width);
        }

        return listView;
    }
}

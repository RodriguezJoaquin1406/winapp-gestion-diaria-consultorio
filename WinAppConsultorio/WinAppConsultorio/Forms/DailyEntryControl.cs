using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class DailyEntryControl : UserControl
{
    public event Action<DateTime>? DaySaved;

    private readonly Button _addDoctorButton;
    private readonly Button _removeDoctorButton;
    private readonly Button _removeExpenseButton;
    private readonly Button _saveButton;
    private readonly Button _paymentMethodButton;
    private readonly ComboBox _categoryComboBox;
    private readonly ComboBox _doctorComboBox;
    private readonly ConsultorioRepository _repository;
    private readonly DateTimePicker _datePicker;
    private readonly Label _doctorHintLabel;
    private readonly Label _statusLabel;
    private readonly Label _totalsLabel;
    private readonly List<CategoriaGasto> _activeCategories = [];
    private readonly List<Doctor> _activeDoctors = [];
    private readonly List<Senia> _activeSenias = [];
    private readonly List<GastoJornada> _expenseEntries = [];
    private readonly List<JornadaDoctor> _doctorEntries = [];
    private readonly ListView _doctorsListView;
    private readonly ListView _expensesListView;
    private readonly NumericUpDown _clinicGainNumeric;
    private readonly NumericUpDown _doctorGainNumeric;
    private readonly NumericUpDown _doctorTotalNumeric;
    private readonly NumericUpDown _cashNumeric;
    private readonly NumericUpDown _transferNumeric;
    private readonly ComboBox _seniaComboBox;
    private readonly NumericUpDown _expenseAmountNumeric;
    private readonly TextBox _descriptionTextBox;
    private readonly TextBox _notesTextBox;
    private bool _expenseFromCashbox = true;

    public DailyEntryControl(ConsultorioRepository repository)
    {
        _repository = repository;
        Dock = DockStyle.Fill;

        _datePicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            MaxDate = DateTime.Today,
            Value = DateTime.Today,
            Width = 140
        };
        _datePicker.ValueChanged += (_, _) => LoadDay(_datePicker.Value.Date);

        _notesTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };

        _doctorComboBox = new ComboBox
        {
            //DisplayMember = Doctor.ToString(),
            DisplayMember = nameof(Doctor.Nombre),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 220
        };

        _doctorGainNumeric = CreateMoneyInput(showArrows: false);
        _clinicGainNumeric = CreateMoneyInput(showArrows: false);

        _doctorTotalNumeric = CreateMoneyInput(showArrows: true);
        _doctorTotalNumeric.BackColor = Color.FromArgb(255, 249, 219);
        _doctorTotalNumeric.Font = new Font(_doctorTotalNumeric.Font, FontStyle.Bold);
        _doctorTotalNumeric.Width = 130;

        _doctorGainNumeric.ValueChanged += UpdateDoctorTotalFromGains;
        _clinicGainNumeric.ValueChanged += UpdateDoctorTotalFromGains;

        _cashNumeric = CreateMoneyInput(showArrows: false);
        _transferNumeric = CreateMoneyInput(showArrows: false);

        _seniaComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 240
        };

        _addDoctorButton = new Button
        {
            AutoSize = true,
            Text = "Agregar Doctor"
        };
        _addDoctorButton.Click += (_, _) => AddDoctorEntry();

        _removeDoctorButton = new Button
        {
            AutoSize = true,
            Text = "Quitar Seleccionado"
        };
        _removeDoctorButton.Click += (_, _) => RemoveSelectedDoctor();

        _doctorHintLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DarkGoldenrod
        };

        _doctorsListView = CreateListView(new[]
        {
            ("Doctor", 190),
            ("Ganancia Doctor", 120),
            ("Ganancia Consultorio", 150),
            ("Total", 90)
        });

        _categoryComboBox = new ComboBox
        {
            DisplayMember = nameof(CategoriaGasto.Nombre),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 200
        };

        _descriptionTextBox = new TextBox
        {
            Width = 220
        };

        _expenseAmountNumeric = CreateMoneyInput(showArrows: false);


        _paymentMethodButton = new Button
        {
            AutoSize = true,
            Text = "Efectivo (caja)"
        };
        _paymentMethodButton.Click += (_, _) => TogglePaymentMethod();

        _removeExpenseButton = new Button
        {
            AutoSize = true,
            Text = "Quitar Seleccionado"
        };
        _removeExpenseButton.Click += (_, _) => RemoveSelectedExpense();

        _expensesListView = CreateListView(new[]
        {
            ("Categoría", 130),
            ("Descripción", 190),
            ("Monto", 90),
            ("Pago", 80)
        });

        _totalsLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        _saveButton = new Button
        {
            AutoSize = true,
            Text = "Guardar Jornada"
        };
        _saveButton.Click += (_, _) => SaveCurrentDay();

        Controls.Add(BuildLayout());

        RefreshCatalogs();
        LoadDay(DateTime.Today);
    }
    /*
    public void RefreshCatalogs()
    {
        _activeDoctors.Clear();
        _activeDoctors.AddRange(_repository.GetActiveDoctors());
        _activeCategories.Clear();
        _activeCategories.AddRange(_repository.GetActiveCategories());

        _doctorComboBox.DataSource = null;
        _doctorComboBox.DataSource = _activeDoctors;

        _categoryComboBox.DataSource = null;
        _categoryComboBox.DataSource = _activeCategories;

        var hasDoctors = _activeDoctors.Count > 0;
        _addDoctorButton.Enabled = hasDoctors;
        _doctorComboBox.Enabled = hasDoctors;
        _doctorGainNumeric.Enabled = hasDoctors;
        _clinicGainNumeric.Enabled = hasDoctors;
        _doctorHintLabel.Text = hasDoctors
            ? string.Empty
            : "No hay doctores activos. Cargá al menos uno en la pantalla Doctores.";
    }*/

    public void RefreshCatalogs()
    {
        _activeDoctors.Clear();
        _activeDoctors.AddRange(_repository.GetActiveDoctors());
        _activeCategories.Clear();
        _activeCategories.AddRange(_repository.GetActiveCategories());
        _activeSenias.Clear();
        _activeSenias.AddRange(_repository.GetActiveSenias());

        // Asegurar que DisplayMember/ValueMember estén definidos antes de asignar DataSource
        _doctorComboBox.BeginUpdate();
        _doctorComboBox.DisplayMember = nameof(Doctor.Nombre);
        _doctorComboBox.ValueMember = nameof(Doctor.DoctorId);
        _doctorComboBox.DataSource = null;
        _doctorComboBox.DataSource = _activeDoctors;
        _doctorComboBox.SelectedIndex = -1;
        _doctorComboBox.EndUpdate();

        _categoryComboBox.BeginUpdate();
        _categoryComboBox.DisplayMember = nameof(CategoriaGasto.Nombre);
        _categoryComboBox.ValueMember = nameof(CategoriaGasto.CategoriaId);
        _categoryComboBox.DataSource = null;
        _categoryComboBox.DataSource = _activeCategories;
        _categoryComboBox.SelectedIndex = -1;
        _categoryComboBox.EndUpdate();

        _seniaComboBox.BeginUpdate();
        _seniaComboBox.DataSource = null;
        _seniaComboBox.DataSource = _activeSenias;
        _seniaComboBox.SelectedIndex = -1;
        _seniaComboBox.EndUpdate();

        var hasDoctors = _activeDoctors.Count > 0;
        _addDoctorButton.Enabled = hasDoctors;
        _doctorComboBox.Enabled = hasDoctors;
        _doctorGainNumeric.Enabled = hasDoctors;
        _clinicGainNumeric.Enabled = hasDoctors;
        _doctorHintLabel.Text = hasDoctors
            ? string.Empty
            : "No hay doctores activos. Cargá al menos uno en la pantalla Doctores.";
    }

    public void ShowDay(DateTime date)
    {
        var targetDate = date.Date;
        if (_datePicker.Value.Date != targetDate)
        {
            _datePicker.Value = targetDate;
            return;
        }

        LoadDay(targetDate);
    }

    private void TogglePaymentMethod()
    {
        _expenseFromCashbox = !_expenseFromCashbox;
        _paymentMethodButton.Text = _expenseFromCashbox
            ? "Efectivo (caja)"
            : "Transferencia";
    }

    private void AddDoctorEntry()
    {
        if (_doctorComboBox.SelectedItem is not Doctor doctor)
        {
            ShowStatus("Seleccioná un doctor activo.", Color.Firebrick);
            return;
        }

        if (_doctorEntries.Any(entry => entry.DoctorId == doctor.DoctorId))
        {
            ShowStatus("Ese doctor ya fue agregado en la jornada actual.", Color.Firebrick);
            return;
        }

        var selectedSenia = _seniaComboBox.SelectedItem as Senia;

        var entry = new JornadaDoctor
        {
            Fecha = _datePicker.Value.Date,
            DoctorId = doctor.DoctorId,
            NombreDoctor = doctor.Nombre,
            GananciaDoctor = _doctorGainNumeric.Value,
            GananciaConsultorio = _clinicGainNumeric.Value,
            GananciaTotal = _doctorTotalNumeric.Value,
            MontoGananciaEfectivo = _cashNumeric.Value,
            MontoGananciaTransferencia = _transferNumeric.Value,
            MontoGananciaSenia = selectedSenia
        };

        _doctorEntries.Add(entry);
        AddDoctorItem(entry);
        _doctorGainNumeric.Value = 0;
        _clinicGainNumeric.Value = 0;
        _doctorTotalNumeric.Value = 0;
        _cashNumeric.Value = 0;
        _transferNumeric.Value = 0;
        _seniaComboBox.SelectedIndex = -1;
        UpdateTotals();
        ShowStatus("Doctor agregado a la jornada.", Color.SeaGreen);
    }

    private void UpdateDoctorTotalFromGains(object? sender, EventArgs e)
    {
        _doctorTotalNumeric.Value = _doctorGainNumeric.Value + _clinicGainNumeric.Value;
    }

    private void AddDoctorItem(JornadaDoctor entry)
    {
        var item = new ListViewItem(entry.NombreDoctor)
        {
            Tag = entry
        };
        item.SubItems.Add(entry.GananciaDoctor.ToString("0.00"));
        item.SubItems.Add(entry.GananciaConsultorio.ToString("0.00"));
        item.SubItems.Add(entry.GananciaTotal.ToString("0.00"));
        _doctorsListView.Items.Add(item);
    }

    private void AddExpenseEntry()
    {
        if (_categoryComboBox.SelectedItem is not CategoriaGasto category)
        {
            ShowStatus("Seleccioná una categoría de gasto.", Color.Firebrick);
            return;
        }

        var description = _descriptionTextBox.Text.Trim();
        if (description.Length > 100)
        {
            ShowStatus("La descripción no puede superar los 100 caracteres.", Color.Firebrick);
            return;
        }

        var entry = new GastoJornada
        {
            Fecha = _datePicker.Value.Date,
            CategoriaId = category.CategoriaId,
            Descripcion = description,
            Monto = _expenseAmountNumeric.Value,
            SeDescuentaCaja = _expenseFromCashbox
        };

        _expenseEntries.Add(entry);
        AddExpenseItem(entry, category.Nombre);
        _descriptionTextBox.Clear();
        _expenseAmountNumeric.Value = 0;
        UpdateTotals();
        ShowStatus("Gasto agregado a la jornada.", Color.SeaGreen);
    }

    private void AddExpenseItem(GastoJornada entry, string categoryName)
    {
        var item = new ListViewItem(categoryName)
        {
            Tag = entry
        };
        item.SubItems.Add(entry.Descripcion);
        item.SubItems.Add(entry.Monto.ToString("0.00"));
        item.SubItems.Add(entry.SeDescuentaCaja ? "Efectivo" : "Transferencia");
        _expensesListView.Items.Add(item);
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
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(BuildHeaderSection(), 0, 0);
        root.Controls.Add(BuildBodySection(), 0, 1);
        root.Controls.Add(BuildFooterSection(), 0, 2);

        return root;
    }

    private Control BuildBodySection()
    {
        var layout = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        layout.Controls.Add(BuildDoctorsSection(), 0, 0);
        layout.Controls.Add(BuildExpensesSection(), 1, 0);

        return layout;
    }

    private Control BuildDoctorsSection()
    {
        var groupBox = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Doctores del dia"
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 5,
            Padding = new Padding(8)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var inputPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            RowCount = 4
        };
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "Doctor:" }, 0, 0);
        inputPanel.Controls.Add(_doctorComboBox, 1, 0);
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "G. Doctor:" }, 0, 1);
        inputPanel.Controls.Add(_doctorGainNumeric, 1, 1);
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "G. Consultorio:" }, 0, 2);
        inputPanel.Controls.Add(_clinicGainNumeric, 1, 2);
        inputPanel.Controls.Add(_addDoctorButton, 1, 3);
        layout.Controls.Add(BuildPaymentMethodsSection(), 0, 2);

        var actionPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = false
        };
        actionPanel.Controls.Add(_removeDoctorButton);

        layout.Controls.Add(inputPanel, 0, 0);
        layout.Controls.Add(_doctorHintLabel, 0, 1);
        layout.Controls.Add(_doctorsListView, 0, 3);
        layout.Controls.Add(actionPanel, 0, 4);

        groupBox.Controls.Add(layout);
        return groupBox;
    }

    private Control BuildPaymentMethodsSection()
    {
        var groupBox = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Metodos de pago"
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var row = 0; row < 4; row++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        var totalLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Margin = new Padding(3, 8, 12, 0),
            Text = "Total del Doctor:"
        };
        layout.Controls.Add(totalLabel, 0, 0);
        layout.Controls.Add(_doctorTotalNumeric, 1, 0);

        layout.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 12, 0), Text = "Efectivo:" }, 0, 1);
        layout.Controls.Add(_cashNumeric, 1, 1);

        layout.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 12, 0), Text = "Transferencia:" }, 0, 2);
        layout.Controls.Add(_transferNumeric, 1, 2);

        layout.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 12, 0), Text = "Seña:" }, 0, 3);
        layout.Controls.Add(_seniaComboBox, 1, 3);

        groupBox.Controls.Add(layout);
        return groupBox;
    }

    private Control BuildExpensesSection()
    {
        var groupBox = new GroupBox
        {
            Dock = DockStyle.Fill,
            Text = "Gastos del Día"
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 3,
            Padding = new Padding(8)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var inputPanel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            RowCount = 5
        };
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        inputPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inputPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "Categoría:" }, 0, 0);
        inputPanel.Controls.Add(_categoryComboBox, 1, 0);
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "Detalle:" }, 0, 1);
        inputPanel.Controls.Add(_descriptionTextBox, 1, 1);
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "Monto:" }, 0, 2);
        inputPanel.Controls.Add(_expenseAmountNumeric, 1, 2);
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 12, 0), Text = "Forma de pago:" }, 0, 3);
        inputPanel.Controls.Add(_paymentMethodButton, 1, 3);

        var addExpenseButton = new Button
        {
            AutoSize = true,
            Text = "Agregar Gasto"
        };
        addExpenseButton.Click += (_, _) => AddExpenseEntry();
        inputPanel.Controls.Add(addExpenseButton, 1, 4);

        var actionPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = false
        };
        actionPanel.Controls.Add(_removeExpenseButton);

        layout.Controls.Add(inputPanel, 0, 0);
        layout.Controls.Add(_expensesListView, 0, 1);
        layout.Controls.Add(actionPanel, 0, 2);

        groupBox.Controls.Add(layout);
        return groupBox;
    }

    private Control BuildFooterSection()
    {
        var footerLayout = new TableLayoutPanel
        {
            ColumnCount = 3,
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 12, 0, 0)
        };
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        footerLayout.Controls.Add(_statusLabel, 0, 0);
        footerLayout.Controls.Add(_totalsLabel, 1, 0);
        footerLayout.Controls.Add(_saveButton, 2, 0);

        return footerLayout;
    }

    private Control BuildHeaderSection()
    {
        var groupBox = new GroupBox
        {
            Dock = DockStyle.Top,
            Text = "Cabecera de la Jornada"
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            RowCount = 2
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));

        layout.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 12, 0), Text = "Fecha" }, 0, 0);
        layout.Controls.Add(_datePicker, 1, 0);
        layout.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 8, 12, 0), Text = "Notas" }, 0, 1);
        layout.Controls.Add(_notesTextBox, 1, 1);

        groupBox.Controls.Add(layout);
        return groupBox;
    }

    private static ListView CreateListView((string Title, int Width)[] columns)
    {
        var listView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };

        foreach (var column in columns)
        {
            listView.Columns.Add(column.Title, column.Width);
        }

        return listView;
    }

    private static NumericUpDown CreateMoneyInput(bool showArrows = true)
    {
        var input = showArrows ? new NumericUpDown() : new NoArrowsNumericUpDown();
        input.DecimalPlaces = 2;
        input.Maximum = 100000000;
        input.Minimum = 0;
        input.ThousandsSeparator = true;
        input.Width = 110;
        return input;
    }

    private sealed class NoArrowsNumericUpDown : NumericUpDown
    {
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            foreach (Control control in Controls)
            {
                if (control.GetType().Name == "UpDownButtons")
                {
                    control.Visible = false;
                    break;
                }
            }
        }
    }

    private Dia CreateDayModel()
    {
        return new Dia
        {
            Fecha = _datePicker.Value.Date,
            Notas = _notesTextBox.Text.Trim(),
            Doctores = _doctorEntries
                .Select(entry => new JornadaDoctor
                {
                    Fecha = _datePicker.Value.Date,
                    DoctorId = entry.DoctorId,
                    NombreDoctor = entry.NombreDoctor,
                    GananciaDoctor = entry.GananciaDoctor,
                    GananciaConsultorio = entry.GananciaConsultorio,
                    GananciaTotal = entry.GananciaTotal,
                    MontoGananciaEfectivo = entry.MontoGananciaEfectivo,
                    MontoGananciaTransferencia = entry.MontoGananciaTransferencia,
                    MontoGananciaSenia = entry.MontoGananciaSenia
                })
                .ToList(),
            Gastos = _expenseEntries
                .Select(entry => new GastoJornada
                {
                    Fecha = _datePicker.Value.Date,
                    CategoriaId = entry.CategoriaId,
                    Descripcion = entry.Descripcion,
                    Monto = entry.Monto,
                    SeDescuentaCaja = entry.SeDescuentaCaja
                })
                .ToList()
        };
    }

    private string GetCategoryName(int categoryId)
    {
        return _activeCategories.FirstOrDefault(category => category.CategoriaId == categoryId)?.Nombre ?? $"Categoría #{categoryId}";
    }

    private void LoadDay(DateTime date)
    {
        var dia = _repository.GetDia(date);

        _notesTextBox.Text = dia.Notas;

        _doctorEntries.Clear();
        _doctorEntries.AddRange(dia.Doctores.Select(entry => new JornadaDoctor
        {
            Fecha = entry.Fecha,
            DoctorId = entry.DoctorId,
            NombreDoctor = entry.NombreDoctor,
            GananciaDoctor = entry.GananciaDoctor,
            GananciaConsultorio = entry.GananciaConsultorio,
            GananciaTotal = entry.GananciaTotal,
            MontoGananciaEfectivo = entry.MontoGananciaEfectivo,
            MontoGananciaTransferencia = entry.MontoGananciaTransferencia,
            MontoGananciaSenia = entry.MontoGananciaSenia
        }));

        _expenseEntries.Clear();
        _expenseEntries.AddRange(dia.Gastos.Select(entry => new GastoJornada
        {
            GastoId = entry.GastoId,
            Fecha = entry.Fecha,
            CategoriaId = entry.CategoriaId,
            Descripcion = entry.Descripcion,
            Monto = entry.Monto,
            SeDescuentaCaja = entry.SeDescuentaCaja
        }));

        RebuildDoctorsList();
        RebuildExpensesList();
        UpdateTotals();
        ShowStatus($"Jornada cargada para {date:dd/MM/yyyy}.", Color.DimGray);
    }

    private void RebuildDoctorsList()
    {
        _doctorsListView.Items.Clear();

        foreach (var entry in _doctorEntries)
        {
            AddDoctorItem(entry);
        }
    }

    private void RebuildExpensesList()
    {
        _expensesListView.Items.Clear();

        foreach (var entry in _expenseEntries)
        {
            AddExpenseItem(entry, GetCategoryName(entry.CategoriaId));
        }
    }

    private void RemoveSelectedDoctor()
    {
        if (_doctorsListView.SelectedItems.Count == 0)
        {
            ShowStatus("Seleccioná un doctor para quitarlo de la jornada.", Color.Firebrick);
            return;
        }

        var selectedItem = _doctorsListView.SelectedItems[0];
        if (selectedItem.Tag is not JornadaDoctor selectedEntry)
        {
            ShowStatus("No se pudo leer el doctor seleccionado.", Color.Firebrick);
            return;
        }

        _doctorEntries.Remove(selectedEntry);
        _doctorsListView.Items.Remove(selectedItem);
        UpdateTotals();
        ShowStatus("Doctor removido de la jornada.", Color.SeaGreen);
    }

    private void RemoveSelectedExpense()
    {
        if (_expensesListView.SelectedItems.Count == 0)
        {
            ShowStatus("Seleccioná un gasto para quitarlo de la jornada.", Color.Firebrick);
            return;
        }

        var selectedItem = _expensesListView.SelectedItems[0];
        if (selectedItem.Tag is not GastoJornada selectedEntry)
        {
            ShowStatus("No se pudo leer el gasto seleccionado.", Color.Firebrick);
            return;
        }

        _expenseEntries.Remove(selectedEntry);
        _expensesListView.Items.Remove(selectedItem);
        UpdateTotals();
        ShowStatus("Gasto removido de la jornada.", Color.SeaGreen);
    }

    private void SaveCurrentDay()
    {
        try
        {
            var day = CreateDayModel();
            _repository.SaveDia(day);
            LoadDay(day.Fecha);
            DaySaved?.Invoke(day.Fecha);
            ShowStatus("Jornada guardada correctamente.", Color.SeaGreen);
        }
        catch (Exception exception)
        {
            ShowStatus(exception.Message, Color.Firebrick);
        }
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }

    private void UpdateTotals()
    {
        var dia = CreateDayModel();
        _totalsLabel.Text = $"Recaudación: ${dia.RecaudacionTotal:0.00} | Neta Consultorio: ${dia.GananciaNetaConsultorio:0.00}";
    }
}

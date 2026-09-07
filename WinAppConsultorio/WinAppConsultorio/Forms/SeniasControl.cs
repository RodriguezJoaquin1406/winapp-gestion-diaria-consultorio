using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class SeniasControl : UserControl
{
    private readonly ConsultorioRepository _repository;
    private readonly Action? _onSeniasChanged;
    private readonly Button _addButton;
    private readonly Button _editButton;
    private readonly Button _deactivateButton;
    private readonly Button _refreshButton;
    private readonly ComboBox _filterComboBox;
    private readonly ListView _seniasListView;
    private readonly Label _summaryLabel;
    private readonly Label _statusLabel;
    private Senia? _selectedSenia;

    public SeniasControl(ConsultorioRepository repository, Action? onSeniasChanged = null)
    {
        _repository = repository;
        _onSeniasChanged = onSeniasChanged;
        Dock = DockStyle.Fill;

        _addButton = new Button
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Text = "Nueva Seña..."
        };
        _addButton.Click += (_, _) => OpenAddDialog();

        _editButton = new Button
        {
            AutoSize = true,
            Enabled = false,
            Text = "Editar Seña..."
        };
        _editButton.Click += (_, _) => OpenEditDialog();

        _deactivateButton = new Button
        {
            AutoSize = true,
            Enabled = false,
            Text = "Dar de Baja"
        };
        _deactivateButton.Click += (_, _) => DeactivateSelectedSenia();

        _refreshButton = new Button
        {
            AutoSize = true,
            Text = "Actualizar"
        };
        _refreshButton.Click += (_, _) => LoadSenias();

        _filterComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5F),
            Width = 180
        };
        _filterComboBox.Items.AddRange(["Todas las señas", "Solo Activas (disponibles)", "Solo Usadas / Inactivas"]);
        _filterComboBox.SelectedIndex = 0;
        _filterComboBox.SelectedIndexChanged += (_, _) => LoadSenias();

        _summaryLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 34, 43),
            Anchor = AnchorStyles.Left
        };

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        _seniasListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _seniasListView.Columns.Add("Paciente", 200);
        _seniasListView.Columns.Add("Monto", 110);
        _seniasListView.Columns.Add("Fecha Ingreso", 110);
        _seniasListView.Columns.Add("Fecha Egreso", 110);
        _seniasListView.Columns.Add("Estado", 110);
        _seniasListView.Columns.Add("Notas", 280);
        _seniasListView.SelectedIndexChanged += (_, _) => OnSelectionChanged();

        Controls.Add(BuildLayout());
        LoadSenias();
    }

    public void LoadSenias()
    {
        _seniasListView.Items.Clear();

        var allSenias = _repository.GetAllSenias();
        var activeCount = 0;
        var activeAmount = 0m;
        var usedCount = 0;
        var usedAmount = 0m;

        var filterIndex = _filterComboBox.SelectedIndex;

        foreach (var senia in allSenias)
        {
            if (senia.Activa)
            {
                activeCount++;
                activeAmount += senia.Monto;
            }
            else
            {
                usedCount++;
                usedAmount += senia.Monto;
            }

            // Filter: 0 = Todas, 1 = Solo Activas, 2 = Solo Usadas/Inactivas
            if (filterIndex == 1 && !senia.Activa) continue;
            if (filterIndex == 2 && senia.Activa) continue;

            var item = new ListViewItem(senia.NombrePaciente)
            {
                Tag = senia
            };
            item.SubItems.Add($"${senia.Monto:N2}");
            item.SubItems.Add(senia.FechaIngreso.ToString("dd/MM/yyyy"));
            item.SubItems.Add(senia.Activa ? "-" : senia.FechaEgreso.ToString("dd/MM/yyyy"));
            item.SubItems.Add(senia.Activa ? "Activa" : "Usada / Inactiva");
            item.SubItems.Add(senia.Notas);

            if (!senia.Activa)
            {
                item.ForeColor = Color.Gray;
            }

            _seniasListView.Items.Add(item);
        }

        _summaryLabel.Text = $"Señas Activas: {activeCount} (${activeAmount:N2})   |   Señas Usadas: {usedCount} (${usedAmount:N2})";
        OnSelectionChanged();
    }

    private Control BuildLayout()
    {
        var root = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var headerFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 8),
            WrapContents = false
        };
        headerFlow.Controls.Add(_addButton);
        headerFlow.Controls.Add(new Label { AutoSize = true, Text = "Ver:", Margin = new Padding(12, 6, 4, 0) });
        headerFlow.Controls.Add(_filterComboBox);
        headerFlow.Controls.Add(_refreshButton);

        var summaryContainer = new Panel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            BackColor = Color.FromArgb(240, 244, 248),
            Margin = new Padding(0, 0, 0, 8)
        };
        summaryContainer.Controls.Add(_summaryLabel);

        var footerFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 8, 0, 0),
            WrapContents = true
        };
        footerFlow.Controls.Add(_editButton);
        footerFlow.Controls.Add(_deactivateButton);
        footerFlow.Controls.Add(_statusLabel);

        root.Controls.Add(headerFlow, 0, 0);
        root.Controls.Add(summaryContainer, 0, 1);
        root.Controls.Add(_seniasListView, 0, 2);
        root.Controls.Add(footerFlow, 0, 3);

        return root;
    }

    private void OnSelectionChanged()
    {
        if (_seniasListView.SelectedItems.Count > 0 && _seniasListView.SelectedItems[0].Tag is Senia senia)
        {
            _selectedSenia = senia;
            _editButton.Enabled = senia.Activa;
            _deactivateButton.Enabled = senia.Activa;
        }
        else
        {
            _selectedSenia = null;
            _editButton.Enabled = false;
            _deactivateButton.Enabled = false;
        }
    }

    private void OpenAddDialog()
    {
        using var dialog = new SeniaEditForm(_repository);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadSenias();
            _onSeniasChanged?.Invoke();
            ShowStatus("Seña registrada correctamente.", Color.SeaGreen);
        }
    }

    private void OpenEditDialog()
    {
        if (_selectedSenia == null || !_selectedSenia.Activa) return;

        using var dialog = new SeniaEditForm(_repository, _selectedSenia);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            LoadSenias();
            _onSeniasChanged?.Invoke();
            ShowStatus("Seña actualizada correctamente.", Color.SeaGreen);
        }
    }

    private void DeactivateSelectedSenia()
    {
        if (_selectedSenia == null || !_selectedSenia.Activa) return;

        var confirm = MessageBox.Show(
            $"¿Está seguro de que desea dar de baja la seña de '{_selectedSenia.NombrePaciente}' (${_selectedSenia.Monto:N2})?",
            "Confirmar Baja de Seña",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm == DialogResult.Yes)
        {
            try
            {
                _repository.DeactivateSenia(_selectedSenia.SeniaId);
                LoadSenias();
                _onSeniasChanged?.Invoke();
                ShowStatus("Seña dada de baja correctamente.", Color.SeaGreen);
            }
            catch (Exception ex)
            {
                ShowStatus(ex.Message, Color.Firebrick);
            }
        }
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }
}

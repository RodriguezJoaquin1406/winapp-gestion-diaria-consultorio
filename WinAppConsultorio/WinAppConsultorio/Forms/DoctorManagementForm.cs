using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class DoctorManagementForm : Form
{
    private readonly ConsultorioRepository _repository;
    private readonly Action? _onDoctorsChanged;
    private readonly TextBox _nameTextBox;
    private readonly TextBox _editNameTextBox;
    private readonly Button _addButton;
    private readonly Button _updateButton;
    private readonly Button _deactivateButton;
    private readonly Button _reactivateButton;
    private readonly ListView _doctorsListView;
    private readonly Label _statusLabel;
    private Doctor? _selectedDoctor;

    public DoctorManagementForm(ConsultorioRepository repository, Action? onDoctorsChanged = null)
    {
        _repository = repository;
        _onDoctorsChanged = onDoctorsChanged;

        Text = "Administración de Doctores";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(620, 540);
        BackColor = Color.White;

        _nameTextBox = new TextBox { Width = 260 };
        _addButton = new Button { AutoSize = true, Text = "Agregar Doctor" };
        _addButton.Click += (_, _) => AddDoctor();

        _editNameTextBox = new TextBox { Width = 240, Enabled = false };
        _updateButton = new Button { AutoSize = true, Text = "Guardar Nombre", Enabled = false };
        _updateButton.Click += (_, _) => UpdateSelectedDoctor();

        _deactivateButton = new Button { AutoSize = true, Text = "Desactivar", Enabled = false };
        _deactivateButton.Click += (_, _) => DeactivateSelectedDoctor();

        _reactivateButton = new Button { AutoSize = true, Text = "Reactivar", Enabled = false };
        _reactivateButton.Click += (_, _) => ReactivateSelectedDoctor();

        _doctorsListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _doctorsListView.Columns.Add("Doctor", 340);
        _doctorsListView.Columns.Add("Estado", 140);
        _doctorsListView.SelectedIndexChanged += (_, _) => OnSelectionChanged();

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Margin = new Padding(0, 6, 0, 0)
        };

        Controls.Add(BuildLayout());
        ReloadDoctors();
    }

    private Control BuildLayout()
    {
        var mainLayout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            RowCount = 4
        };
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // Add Section
        var addGroup = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "Nuevo Doctor",
            Padding = new Padding(10),
            Margin = new Padding(0, 0, 0, 10)
        };
        var addFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        addFlow.Controls.Add(new Label { AutoSize = true, Text = "Nombre:", Margin = new Padding(0, 6, 6, 0) });
        addFlow.Controls.Add(_nameTextBox);
        addFlow.Controls.Add(_addButton);
        addGroup.Controls.Add(addFlow);

        // Edit / Action Section
        var editGroup = new GroupBox
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Text = "Editar / Acciones para el doctor seleccionado",
            Padding = new Padding(10),
            Margin = new Padding(0, 10, 0, 0)
        };
        var editFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
        editFlow.Controls.Add(new Label { AutoSize = true, Text = "Nombre:", Margin = new Padding(0, 6, 6, 0) });
        editFlow.Controls.Add(_editNameTextBox);
        editFlow.Controls.Add(_updateButton);
        editFlow.Controls.Add(_deactivateButton);
        editFlow.Controls.Add(_reactivateButton);
        editGroup.Controls.Add(editFlow);

        mainLayout.Controls.Add(addGroup, 0, 0);
        mainLayout.Controls.Add(_doctorsListView, 0, 1);
        mainLayout.Controls.Add(editGroup, 0, 2);
        mainLayout.Controls.Add(_statusLabel, 0, 3);

        return mainLayout;
    }

    private void OnSelectionChanged()
    {
        if (_doctorsListView.SelectedItems.Count > 0 && _doctorsListView.SelectedItems[0].Tag is Doctor doctor)
        {
            _selectedDoctor = doctor;
            _editNameTextBox.Text = doctor.Nombre;
            _editNameTextBox.Enabled = true;
            _updateButton.Enabled = true;
            _deactivateButton.Enabled = doctor.Activo;
            _reactivateButton.Enabled = !doctor.Activo;
        }
        else
        {
            _selectedDoctor = null;
            _editNameTextBox.Clear();
            _editNameTextBox.Enabled = false;
            _updateButton.Enabled = false;
            _deactivateButton.Enabled = false;
            _reactivateButton.Enabled = false;
        }
    }

    private void AddDoctor()
    {
        try
        {
            _repository.AddDoctor(_nameTextBox.Text);
            _nameTextBox.Clear();
            ReloadDoctors();
            _onDoctorsChanged?.Invoke();
            ShowStatus("Doctor agregado correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void UpdateSelectedDoctor()
    {
        if (_selectedDoctor == null)
        {
            ShowStatus("Seleccioná un doctor para editar.", Color.Firebrick);
            return;
        }

        try
        {
            _repository.UpdateDoctor(_selectedDoctor.DoctorId, _editNameTextBox.Text);
            ReloadDoctors();
            _onDoctorsChanged?.Invoke();
            ShowStatus("Doctor actualizado correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void DeactivateSelectedDoctor()
    {
        if (_selectedDoctor == null)
        {
            ShowStatus("Seleccioná un doctor para desactivarlo.", Color.Firebrick);
            return;
        }

        try
        {
            _repository.DeactivateDoctor(_selectedDoctor.DoctorId);
            ReloadDoctors();
            _onDoctorsChanged?.Invoke();
            ShowStatus("Doctor desactivado correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void ReactivateSelectedDoctor()
    {
        if (_selectedDoctor == null)
        {
            ShowStatus("Seleccioná un doctor para reactivarlo.", Color.Firebrick);
            return;
        }

        try
        {
            _repository.ReactivateDoctor(_selectedDoctor.DoctorId);
            ReloadDoctors();
            _onDoctorsChanged?.Invoke();
            ShowStatus("Doctor reactivado correctamente.", Color.SeaGreen);
        }
        catch (Exception ex)
        {
            ShowStatus(ex.Message, Color.Firebrick);
        }
    }

    private void ReloadDoctors()
    {
        _doctorsListView.Items.Clear();

        foreach (var doctor in _repository.GetAllDoctors())
        {
            var item = new ListViewItem(doctor.Nombre)
            {
                Tag = doctor
            };
            item.SubItems.Add(doctor.Activo ? "Activo" : "Inactivo");
            if (!doctor.Activo)
            {
                item.ForeColor = Color.Gray;
            }
            _doctorsListView.Items.Add(item);
        }

        OnSelectionChanged();
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }
}

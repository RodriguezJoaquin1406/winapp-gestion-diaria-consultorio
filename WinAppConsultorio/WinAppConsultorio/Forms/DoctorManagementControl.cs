using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class DoctorManagementControl : UserControl
{
    private readonly Action _onDoctorsChanged;
    private readonly ConsultorioRepository _repository;
    private readonly Button _addButton;
    private readonly Button _deactivateButton;
    private readonly ListView _doctorsListView;
    private readonly Label _statusLabel;
    private readonly TextBox _nameTextBox;

    public DoctorManagementControl(ConsultorioRepository repository, Action onDoctorsChanged)
    {
        _repository = repository;
        _onDoctorsChanged = onDoctorsChanged;
        Dock = DockStyle.Fill;

        _nameTextBox = new TextBox
        {
            Width = 260
        };

        _addButton = new Button
        {
            AutoSize = true,
            Text = "Agregar Doctor"
        };
        _addButton.Click += (_, _) => AddDoctor();

        _deactivateButton = new Button
        {
            AutoSize = true,
            Text = "Desactivar Seleccionado"
        };
        _deactivateButton.Click += (_, _) => DeactivateSelectedDoctor();

        _doctorsListView = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            GridLines = true,
            HideSelection = false,
            MultiSelect = false,
            View = View.Details
        };
        _doctorsListView.Columns.Add("Doctor", 280);
        _doctorsListView.Columns.Add("Estado", 100);

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        Controls.Add(BuildLayout());
        ReloadDoctors();
    }

    private void AddDoctor()
    {
        try
        {
            _repository.AddDoctor(_nameTextBox.Text);
            _nameTextBox.Clear();
            ReloadDoctors();
            _onDoctorsChanged();
            ShowStatus("Doctor agregado correctamente.", Color.SeaGreen);

        }
        catch (Exception exception)
        {
            ShowStatus(exception.Message, Color.Firebrick);
        }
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

        var inputPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = true
        };
        inputPanel.Controls.Add(new Label { AutoSize = true, Margin = new Padding(3, 10, 3, 0), Text = "Nombre" });
        inputPanel.Controls.Add(_nameTextBox);
        inputPanel.Controls.Add(_addButton);
        inputPanel.Controls.Add(_deactivateButton);

        root.Controls.Add(inputPanel, 0, 0);
        root.Controls.Add(_doctorsListView, 0, 1);
        root.Controls.Add(_statusLabel, 0, 2);

        return root;
    }

    private void DeactivateSelectedDoctor()
    {
        if (_doctorsListView.SelectedItems.Count == 0)
        {
            ShowStatus("Seleccioná un doctor para desactivarlo.", Color.Firebrick);
            return;
        }

        var selectedItem = _doctorsListView.SelectedItems[0];
        if (selectedItem.Tag is not Doctor doctor)
        {
            ShowStatus("No se pudo leer el doctor seleccionado.", Color.Firebrick);
            return;
        }

        _repository.DeactivateDoctor(doctor.DoctorId);
        ReloadDoctors();
        _onDoctorsChanged();
        ShowStatus("Doctor desactivado correctamente.", Color.SeaGreen);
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
            _doctorsListView.Items.Add(item);
        }
    }

    private void ShowStatus(string message, Color color)
    {
        _statusLabel.ForeColor = color;
        _statusLabel.Text = message;
    }
}

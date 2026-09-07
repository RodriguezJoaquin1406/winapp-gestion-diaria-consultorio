using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class SeniaEditForm : Form
{
    private readonly ConsultorioRepository _repository;
    private readonly Senia? _seniaToEdit;
    private readonly TextBox _patientTextBox;
    private readonly NumericUpDown _amountNumeric;
    private readonly DateTimePicker _datePicker;
    private readonly TextBox _notesTextBox;
    private readonly Button _saveButton;
    private readonly Button _cancelButton;
    private readonly Label _statusLabel;

    public SeniaEditForm(ConsultorioRepository repository, Senia? seniaToEdit = null)
    {
        _repository = repository;
        _seniaToEdit = seniaToEdit;

        Text = _seniaToEdit == null ? "Nueva Seña" : "Editar Seña";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(460, 360);
        BackColor = Color.White;

        _patientTextBox = new TextBox { Width = 260 };
        _amountNumeric = new NumericUpDown
        {
            DecimalPlaces = 2,
            Maximum = 10_000_000,
            Minimum = 0,
            ThousandsSeparator = true,
            Width = 140
        };
        _datePicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Short,
            Width = 140
        };
        _notesTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        };

        if (_seniaToEdit != null)
        {
            _patientTextBox.Text = _seniaToEdit.NombrePaciente;
            _amountNumeric.Value = _seniaToEdit.Monto;
            _datePicker.Value = _seniaToEdit.FechaIngreso;
            _notesTextBox.Text = _seniaToEdit.Notas;
        }
        else
        {
            _datePicker.Value = DateTime.Today;
        }

        _saveButton = new Button
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Text = "Guardar",
            Width = 100
        };
        _saveButton.Click += (_, _) => SaveSenia();

        _cancelButton = new Button
        {
            AutoSize = true,
            DialogResult = DialogResult.Cancel,
            Text = "Cancelar",
            Width = 90
        };

        _statusLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.Firebrick
        };

        Controls.Add(BuildLayout());
    }

    private Control BuildLayout()
    {
        var mainLayout = new TableLayoutPanel
        {
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            RowCount = 6
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 45F));

        mainLayout.Controls.Add(new Label { Text = "Paciente:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        mainLayout.Controls.Add(_patientTextBox, 1, 0);

        mainLayout.Controls.Add(new Label { Text = "Monto:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        mainLayout.Controls.Add(_amountNumeric, 1, 1);

        mainLayout.Controls.Add(new Label { Text = "Fecha Ingreso:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        mainLayout.Controls.Add(_datePicker, 1, 2);

        mainLayout.Controls.Add(new Label { Text = "Notas:", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left }, 0, 3);
        mainLayout.Controls.Add(_notesTextBox, 1, 3);

        mainLayout.Controls.Add(_statusLabel, 1, 4);

        var buttonsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        buttonsFlow.Controls.Add(_cancelButton);
        buttonsFlow.Controls.Add(_saveButton);

        mainLayout.Controls.Add(buttonsFlow, 1, 5);

        return mainLayout;
    }

    private void SaveSenia()
    {
        try
        {
            var patient = _patientTextBox.Text;
            var amount = _amountNumeric.Value;
            var date = _datePicker.Value.Date;
            var notes = _notesTextBox.Text;

            if (_seniaToEdit == null)
            {
                _repository.AddSenia(patient, amount, date, notes);
            }
            else
            {
                _repository.UpdateSenia(_seniaToEdit.SeniaId, patient, amount, date, notes);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            _statusLabel.Text = ex.Message;
        }
    }
}

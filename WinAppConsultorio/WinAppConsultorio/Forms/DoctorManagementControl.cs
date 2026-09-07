using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class DoctorManagementControl : UserControl
{
    private readonly Action? _onDoctorsChanged;
    private readonly ConsultorioRepository _repository;
    private readonly Button _manageDoctorsButton;
    private readonly Button _refreshButton;
    private readonly Label _summaryLabel;
    private readonly FlowLayoutPanel _cardsPanel;

    public DoctorManagementControl(ConsultorioRepository repository, Action? onDoctorsChanged = null)
    {
        _repository = repository;
        _onDoctorsChanged = onDoctorsChanged;
        Dock = DockStyle.Fill;

        _manageDoctorsButton = new Button
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Text = "Administrar Doctores..."
        };
        _manageDoctorsButton.Click += (_, _) => OpenDoctorManagement();

        _refreshButton = new Button
        {
            AutoSize = true,
            Text = "Actualizar"
        };
        _refreshButton.Click += (_, _) => ReloadDoctorCards();

        _summaryLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 34, 43),
            Anchor = AnchorStyles.Left
        };

        _cardsPanel = new FlowLayoutPanel
        {
            AutoScroll = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(4),
            WrapContents = true
        };

        Controls.Add(BuildLayout());
        ReloadDoctorCards();
    }

    public void ReloadDoctorCards()
    {
        _cardsPanel.SuspendLayout();
        _cardsPanel.Controls.Clear();

        var stats = _repository.GetDoctorStatistics();
        var totalDias = 0;
        var totalDoctorGain = 0m;
        var totalClinicGain = 0m;

        if (stats.Count == 0)
        {
            var emptyLabel = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Italic),
                ForeColor = Color.Gray,
                Margin = new Padding(12),
                Text = "No hay doctores activos registrados. Haga clic en 'Administrar Doctores...' para agregar uno."
            };
            _cardsPanel.Controls.Add(emptyLabel);
        }
        else
        {
            foreach (var doc in stats)
            {
                totalDias += doc.DiasTrabajados;
                totalDoctorGain += doc.TotalGananciaDoctor;
                totalClinicGain += doc.TotalGananciaConsultorio;

                _cardsPanel.Controls.Add(CreateDoctorCard(doc));
            }
        }

        var totalRecaudado = totalDoctorGain + totalClinicGain;
        _summaryLabel.Text = $"Doctores Activos: {stats.Count}   |   Total Días Laborados: {totalDias}   |   Ganancia Consultorio: ${totalClinicGain:N2}   |   Total Recaudado: ${totalRecaudado:N2}";

        _cardsPanel.ResumeLayout(true);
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

        var headerFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Margin = new Padding(0, 0, 0, 8),
            WrapContents = false
        };
        headerFlow.Controls.Add(_manageDoctorsButton);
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

        root.Controls.Add(headerFlow, 0, 0);
        root.Controls.Add(summaryContainer, 0, 1);
        root.Controls.Add(_cardsPanel, 0, 2);

        return root;
    }

    private Control CreateDoctorCard(DoctorEstadistica doctor)
    {
        var card = new Panel
        {
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(8),
            Padding = new Padding(12),
            Size = new Size(290, 180)
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 5
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

        var nameLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(24, 90, 188),
            Text = doctor.Nombre,
            Margin = new Padding(0, 0, 0, 6)
        };

        var daysLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(60, 64, 67),
            Text = $"Días trabajados: {doctor.DiasTrabajados}"
        };

        var docGainLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(60, 64, 67),
            Text = $"Ganancia Doctor: ${doctor.TotalGananciaDoctor:N2}"
        };

        var clinicGainLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(60, 64, 67),
            Text = $"Ganancia Consultorio: ${doctor.TotalGananciaConsultorio:N2}"
        };

        var totalLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(19, 115, 51),
            Text = $"Total Recaudado: ${doctor.TotalRecaudado:N2}"
        };

        layout.Controls.Add(nameLabel, 0, 0);
        layout.Controls.Add(daysLabel, 0, 1);
        layout.Controls.Add(docGainLabel, 0, 2);
        layout.Controls.Add(clinicGainLabel, 0, 3);
        layout.Controls.Add(totalLabel, 0, 4);

        card.Controls.Add(layout);
        return card;
    }

    private void OpenDoctorManagement()
    {
        using var form = new DoctorManagementForm(_repository, () =>
        {
            ReloadDoctorCards();
            _onDoctorsChanged?.Invoke();
        });
        form.ShowDialog(this);
        ReloadDoctorCards();
    }
}

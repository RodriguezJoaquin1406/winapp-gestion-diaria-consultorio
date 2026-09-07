using System.Globalization;
using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Forms;

public sealed class HistoryControl : UserControl
{
    private readonly ConsultorioRepository _repository;
    private readonly Action<int, int> _onMonthSelected;
    private readonly ComboBox _yearComboBox;
    private readonly Label _annualSummaryLabel;
    private readonly TableLayoutPanel _gridPanel;

    public HistoryControl(ConsultorioRepository repository, Action<int, int> onMonthSelected)
    {
        _repository = repository;
        _onMonthSelected = onMonthSelected;
        Dock = DockStyle.Fill;

        _yearComboBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Width = 120
        };
        _yearComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (_yearComboBox.SelectedItem is int selectedYear)
            {
                RenderHistoryForYear(selectedYear);
            }
        };

        _annualSummaryLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(32, 34, 43),
            Anchor = AnchorStyles.Left
        };

        _gridPanel = new TableLayoutPanel
        {
            ColumnCount = 4,
            RowCount = 3,
            Dock = DockStyle.Fill,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Padding = new Padding(4),
            Margin = new Padding(0, 10, 0, 0)
        };

        for (var col = 0; col < 4; col++)
        {
            _gridPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        }

        for (var row = 0; row < 3; row++)
        {
            _gridPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3333F));
        }

        Controls.Add(BuildLayout());
        LoadHistory();
    }

    public void LoadHistory()
    {
        var currentSelected = _yearComboBox.SelectedItem as int?;
        var years = _repository.GetAvailableYears();

        _yearComboBox.Items.Clear();
        foreach (var year in years)
        {
            _yearComboBox.Items.Add(year);
        }

        if (currentSelected.HasValue && years.Contains(currentSelected.Value))
        {
            _yearComboBox.SelectedItem = currentSelected.Value;
        }
        else if (years.Count > 0)
        {
            _yearComboBox.SelectedIndex = 0;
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
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var headerPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 6)
        };

        var yearLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Text = "Año:",
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 6, 8, 0)
        };

        headerPanel.Controls.Add(yearLabel);
        headerPanel.Controls.Add(_yearComboBox);

        var legendLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 9F),
            Text = "Azul: Mes actual | Blanco: Meses transcurridos (haga clic para ver calendario) | Gris: Meses futuros",
            Margin = new Padding(0, 0, 0, 6)
        };

        var summaryContainer = new Panel
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
            BackColor = Color.FromArgb(240, 244, 248),
            Margin = new Padding(0, 0, 0, 6)
        };
        summaryContainer.Controls.Add(_annualSummaryLabel);

        root.Controls.Add(headerPanel, 0, 0);
        root.Controls.Add(summaryContainer, 0, 1);
        root.Controls.Add(_gridPanel, 0, 2);

        return root;
    }

    private void RenderHistoryForYear(int year)
    {
        _gridPanel.SuspendLayout();
        _gridPanel.Controls.Clear();

        var months = _repository.GetAnnualHistory(year);
        var totalRecaudacion = 0m;
        var totalGastos = 0m;
        var totalDias = 0;

        for (var index = 0; index < months.Count; index++)
        {
            var month = months[index];
            totalRecaudacion += month.RecaudacionTotal;
            totalGastos += month.GastosTotales;
            totalDias += month.DiasTrabajados;

            var col = index % 4;
            var row = index / 4;
            var card = CreateMonthCard(month);
            _gridPanel.Controls.Add(card, col, row);
        }

        var gananciaNeta = totalRecaudacion - totalGastos;
        _annualSummaryLabel.Text = $"Resumen {year}:  Recaudación: ${totalRecaudacion:N2}   |   Gastos: ${totalGastos:N2}   |   Ganancia Neta: ${gananciaNeta:N2}   |   Días Trabajados: {totalDias}";

        _gridPanel.ResumeLayout(true);
    }

    private Control CreateMonthCard(ResumenMesHistorico month)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(6),
            Padding = new Padding(12),
            BorderStyle = BorderStyle.FixedSingle
        };

        Color headerColor;
        Color backColor;
        bool isClickable;

        switch (month.Estado)
        {
            case EstadoMesHistorico.Actual:
                backColor = Color.FromArgb(232, 240, 254);
                headerColor = Color.FromArgb(24, 90, 188);
                isClickable = true;
                break;
            case EstadoMesHistorico.Pasado:
                backColor = Color.White;
                headerColor = Color.FromArgb(32, 34, 43);
                isClickable = true;
                break;
            default:
                backColor = Color.FromArgb(246, 246, 246);
                headerColor = Color.FromArgb(140, 140, 140);
                isClickable = false;
                break;
        }

        card.BackColor = backColor;

        var content = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 5,
            Dock = DockStyle.Fill
        };
        content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 25F));

        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = headerColor,
            Text = month.NombreMes
        };

        var daysLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = month.Estado == EstadoMesHistorico.Futuro ? Color.Gray : Color.FromArgb(60, 64, 67),
            Text = $"Días trabajados: {month.DiasTrabajados}"
        };

        var recLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = month.Estado == EstadoMesHistorico.Futuro ? Color.Gray : Color.FromArgb(60, 64, 67),
            Text = $"Recaudación: ${month.RecaudacionTotal:N2}"
        };

        var expLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = month.Estado == EstadoMesHistorico.Futuro ? Color.Gray : Color.FromArgb(60, 64, 67),
            Text = $"Gastos: ${month.GastosTotales:N2}"
        };

        var netGain = month.GananciaNeta;
        var netLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = month.Estado == EstadoMesHistorico.Futuro ? Color.Gray : (netGain >= 0 ? Color.FromArgb(19, 115, 51) : Color.FromArgb(197, 34, 31)),
            Text = $"Ganancia Neta: ${netGain:N2}"
        };

        content.Controls.Add(titleLabel, 0, 0);
        content.Controls.Add(daysLabel, 0, 1);
        content.Controls.Add(recLabel, 0, 2);
        content.Controls.Add(expLabel, 0, 3);
        content.Controls.Add(netLabel, 0, 4);

        card.Controls.Add(content);

        if (isClickable)
        {
            card.Cursor = Cursors.Hand;
            void OnCardClick(object? s, EventArgs e) => _onMonthSelected(month.Anio, month.Mes);

            card.Click += OnCardClick;
            content.Click += OnCardClick;
            titleLabel.Click += OnCardClick;
            daysLabel.Click += OnCardClick;
            recLabel.Click += OnCardClick;
            expLabel.Click += OnCardClick;
            netLabel.Click += OnCardClick;
        }

        return card;
    }
}

namespace WinAppConsultorio.Forms;

public sealed class PlaceholderSectionControl : UserControl
{
    public PlaceholderSectionControl(string message)
    {
        Dock = DockStyle.Fill;

        var label = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 12F),
            ForeColor = Color.DimGray,
            Text = message
        };

        var layout = new TableLayoutPanel
        {
            ColumnCount = 1,
            Dock = DockStyle.Fill,
            RowCount = 1
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(label, 0, 0);
        label.Anchor = AnchorStyles.None;

        Controls.Add(layout);
    }
}

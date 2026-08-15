using WinAppConsultorio.Services;

namespace WinAppConsultorio.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _usernameTextBox;
    private readonly TextBox _passwordTextBox;
    private readonly Label _errorLabel;

    public LoginForm()
    {
        Text = "App Consultorio";
        StartPosition = FormStartPosition.CenterScreen;
        //FormBorderStyle = FormBorderStyle.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(440, 270);
        //Opacity = 90;
        //BackColor = Color.FromArgb(44, 45, 46);
        //ForeColor = Color.FromArgb(255, 255, 255);

        var titleLabel = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            Text = "Iniciar sesion",
            Margin = new Padding(0, 0, 0, 16)
        };

        var usernameLabel = new Label
        {
            AutoSize = true,
            Text = "Usuario"
        };

        _usernameTextBox = new TextBox
        {
            Width = 320
        };

        var passwordLabel = new Label
        {
            AutoSize = true,
            Text = "Contraseña"
        };

        _passwordTextBox = new TextBox
        {
            Width = 320,
            UseSystemPasswordChar = true
        };

        _errorLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.Firebrick,
            Visible = false,
            Text = "Credenciales incorrectas."
        };

        var loginButton = new Button
        {
            AutoSize = true,
            Text = "Ingresar"
        };
        loginButton.Click += (_, _) => ProcessLogin();

        var cancelButton = new Button
        {
            AutoSize = true,
            Text = "Salir",
            DialogResult = DialogResult.Cancel
        };

        AcceptButton = loginButton;
        CancelButton = cancelButton;

        var buttonPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Fill,
            WrapContents = false,
            Margin = new Padding(0, 12, 0, 0)
        };
        buttonPanel.Controls.Add(cancelButton);
        buttonPanel.Controls.Add(loginButton);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 1,
            RowCount = 7
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(titleLabel, 0, 0);
        layout.Controls.Add(usernameLabel, 0, 1);
        layout.Controls.Add(_usernameTextBox, 0, 2);
        layout.Controls.Add(passwordLabel, 0, 3);
        layout.Controls.Add(_passwordTextBox, 0, 4);
        layout.Controls.Add(buttonPanel, 0, 6);
        layout.Controls.Add(_errorLabel, 0, 5);

        Controls.Add(layout);
    }

    private void ProcessLogin()
    {
        var isValid = AuthenticationService.AreValidCredentials(
            _usernameTextBox.Text.Trim(),
            _passwordTextBox.Text);

        if (!isValid)
        {
            _errorLabel.Visible = true;
            _passwordTextBox.Clear();
            _passwordTextBox.Focus();

            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }
}

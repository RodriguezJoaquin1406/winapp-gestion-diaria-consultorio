using WinAppConsultorio.Data;
using WinAppConsultorio.Forms;

namespace WinAppConsultorio;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var databasePath = Path.Combine(AppContext.BaseDirectory, "data", "consultorio.db");
        DatabaseInitializer.EnsureCreated(databasePath);

        using var loginForm = new LoginForm();
        if (loginForm.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        Application.Run(new MainForm(databasePath));
    }
}

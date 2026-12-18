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

        Application.Run(new MainForm(databasePath));
    }
}

using System.Reflection;
using Microsoft.Data.Sqlite;

namespace WinAppConsultorio.Tests;

public sealed class DatabaseInitializerTests : IDisposable
{
    private static readonly Assembly AppAssembly = Assembly.Load("WinAppConsultorio");
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"WinAppConsultorio.Tests.{Guid.NewGuid():N}");

    [Fact]
    public void EnsureCreated_CreatesSchemaAndSeedsDefaultCategories()
    {
        var databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");

        InvokeEnsureCreated(databasePath);

        Assert.True(File.Exists(databasePath));

        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();

        var tableNames = ReadScalarStrings(connection, "SELECT name FROM sqlite_master WHERE type = 'table';");

        Assert.Contains("Dia", tableNames);
        Assert.Contains("Doctor", tableNames);
        Assert.Contains("JornadaDoctor", tableNames);
        Assert.Contains("CategoriaGasto", tableNames);
        Assert.Contains("GastoJornada", tableNames);

        var categories = ReadScalarStrings(
            connection,
            "SELECT Nombre FROM CategoriaGasto WHERE Activo = 1 ORDER BY Nombre;");

        Assert.Equal(new[] { "Limpieza", "Materiales", "Servicios" }, categories);
    }

    [Fact]
    public void EnsureCreated_DoesNotDuplicateSeedCategories()
    {
        var databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");

        InvokeEnsureCreated(databasePath);
        InvokeEnsureCreated(databasePath);

        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM CategoriaGasto;";

        var total = Convert.ToInt32(command.ExecuteScalar());

        Assert.Equal(3, total);
    }

    [Fact]
    public void EnsureCreated_IncludesSeDescuentaCajaColumn()
    {
        var databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");

        InvokeEnsureCreated(databasePath);

        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();

        var columns = ReadScalarStrings(connection, "SELECT name FROM pragma_table_info('GastoJornada');");

        Assert.Contains("SeDescuentaCaja", columns);
    }

    [Fact]
    public void EnsureCreated_AddsSeDescuentaCajaColumn_WhenUpgradingExistingDatabase()
    {
        var databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        using (var connection = new SqliteConnection($"Data Source={databasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = @"
CREATE TABLE GastoJornada (
    GastoId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    Fecha TEXT NOT NULL,
    CategoriaId INTEGER NOT NULL,
    Descripcion TEXT NOT NULL DEFAULT '',
    Monto REAL NOT NULL DEFAULT 0 CHECK (Monto >= 0)
);
";
            command.ExecuteNonQuery();
        }

        InvokeEnsureCreated(databasePath);

        using var verification = new SqliteConnection($"Data Source={databasePath}");
        verification.Open();

        var columns = ReadScalarStrings(verification, "SELECT name FROM pragma_table_info('GastoJornada');");

        Assert.Contains("SeDescuentaCaja", columns);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private static void InvokeEnsureCreated(string databasePath)
    {
        var initializerType = GetRequiredType("WinAppConsultorio.Data.DatabaseInitializer");
        var method = initializerType.GetMethod(
            "EnsureCreated",
            BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(method);
        method!.Invoke(null, new object[] { databasePath });
    }

    private static List<string> ReadScalarStrings(SqliteConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        var values = new List<string>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    private static Type GetRequiredType(string fullName)
    {
        return AppAssembly.GetType(fullName)
            ?? throw new Xunit.Sdk.XunitException($"No se encontro el tipo '{fullName}'.");
    }
}

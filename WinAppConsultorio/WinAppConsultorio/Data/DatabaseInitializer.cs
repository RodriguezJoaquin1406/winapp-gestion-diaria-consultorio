using Microsoft.Data.Sqlite;

namespace WinAppConsultorio.Data;

public static class DatabaseInitializer
{
    public static void EnsureCreated(string databasePath)
    {
        var directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var connection = new SqliteConnection($"Data Source={databasePath}");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS Dia (
    Fecha TEXT NOT NULL PRIMARY KEY,
    Notas TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS Doctor (
    DoctorId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    Nombre TEXT NOT NULL,
    Activo INTEGER NOT NULL DEFAULT 1 CHECK (Activo IN (0, 1))
);

CREATE TABLE IF NOT EXISTS JornadaDoctor (
    Fecha TEXT NOT NULL,
    DoctorId INTEGER NOT NULL,
    GananciaDoctor REAL NOT NULL DEFAULT 0 CHECK (GananciaDoctor >= 0),
    GananciaConsultorio REAL NOT NULL DEFAULT 0 CHECK (GananciaConsultorio >= 0),
    PRIMARY KEY (Fecha, DoctorId),
    FOREIGN KEY (Fecha) REFERENCES Dia(Fecha) ON DELETE CASCADE,
    FOREIGN KEY (DoctorId) REFERENCES Doctor(DoctorId)
);

CREATE TABLE IF NOT EXISTS CategoriaGasto (
    CategoriaId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    Nombre TEXT NOT NULL,
    Activo INTEGER NOT NULL DEFAULT 1 CHECK (Activo IN (0, 1))
);

CREATE TABLE IF NOT EXISTS GastoJornada (
    GastoId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    Fecha TEXT NOT NULL,
    CategoriaId INTEGER NOT NULL,
    Descripcion TEXT NOT NULL DEFAULT '',
    Monto REAL NOT NULL DEFAULT 0 CHECK (Monto >= 0),
    FOREIGN KEY (Fecha) REFERENCES Dia(Fecha) ON DELETE CASCADE,
    FOREIGN KEY (CategoriaId) REFERENCES CategoriaGasto(CategoriaId)
);
";
        command.ExecuteNonQuery();

        SeedCategory(connection, "Materiales");
        SeedCategory(connection, "Servicios");
        SeedCategory(connection, "Limpieza");
    }

    private static void SeedCategory(SqliteConnection connection, string categoryName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO CategoriaGasto (Nombre, Activo)
SELECT $name, 1
WHERE NOT EXISTS (
    SELECT 1
    FROM CategoriaGasto
    WHERE Nombre = $name
);
";
        command.Parameters.AddWithValue("$name", categoryName);
        command.ExecuteNonQuery();
    }
}

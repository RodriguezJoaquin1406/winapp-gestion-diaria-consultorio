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
    SeDescuentaCaja INTEGER NOT NULL DEFAULT 0 CHECK (SeDescuentaCaja IN (0, 1)),
    FOREIGN KEY (Fecha) REFERENCES Dia(Fecha) ON DELETE CASCADE,
    FOREIGN KEY (CategoriaId) REFERENCES CategoriaGasto(CategoriaId)
);

CREATE TABLE IF NOT EXISTS Senia (
    SeniaId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
    FechaIngreso TEXT NOT NULL,
    FechaEgreso TEXT NOT NULL,
    Monto REAL NOT NULL DEFAULT 0 CHECK (Monto >= 0),
    NombrePaciente TEXT NOT NULL,
    Notas TEXT NOT NULL DEFAULT '',
    Activo INTEGER NOT NULL DEFAULT 1 CHECK (Activo IN (0, 1))
);
";
        command.ExecuteNonQuery();

        EnsureColumn(connection, "GastoJornada", "SeDescuentaCaja", "INTEGER NOT NULL DEFAULT 0 CHECK (SeDescuentaCaja IN (0, 1))");
        EnsureColumn(connection, "JornadaDoctor", "GananciaTotal", "REAL NOT NULL DEFAULT 0 CHECK (GananciaTotal >= 0)");
        EnsureColumn(connection, "JornadaDoctor", "MontoGananciaEfectivo", "REAL NOT NULL DEFAULT 0 CHECK (MontoGananciaEfectivo >= 0)");
        EnsureColumn(connection, "JornadaDoctor", "MontoGananciaTransferencia", "REAL NOT NULL DEFAULT 0 CHECK (MontoGananciaTransferencia >= 0)");
        EnsureColumn(connection, "JornadaDoctor", "SeniaId", "INTEGER");
        EnsureColumn(connection, "JornadaDoctor", "MontoSenia", "REAL NOT NULL DEFAULT 0 CHECK (MontoSenia >= 0)");

        SeedCategory(connection, "Materiales");
        SeedCategory(connection, "Servicios");
        SeedCategory(connection, "Limpieza");
    }

    private static void EnsureColumn(SqliteConnection connection, string tableName, string columnName, string definition)
    {
        using var checkCommand = connection.CreateCommand();
        checkCommand.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{tableName}') WHERE name = $columnName;";
        checkCommand.Parameters.AddWithValue("$columnName", columnName);

        if (Convert.ToInt32(checkCommand.ExecuteScalar()) > 0)
        {
            return;
        }

        using var alterCommand = connection.CreateCommand();
        alterCommand.CommandText = $"ALTER TABLE {tableName} ADD COLUMN {columnName} {definition};";
        alterCommand.ExecuteNonQuery();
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

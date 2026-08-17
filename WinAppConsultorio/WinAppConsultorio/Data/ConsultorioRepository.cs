using Microsoft.Data.Sqlite;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Data;

public sealed class ConsultorioRepository
{
    private const string DateFormat = "yyyy-MM-dd";
    private readonly string _databasePath;

    public ConsultorioRepository(string databasePath)
    {
        _databasePath = string.IsNullOrWhiteSpace(databasePath)
            ? throw new ArgumentException("La ruta de la base de datos es obligatoria.", nameof(databasePath))
            : databasePath;
    }

    public Doctor AddDoctor(string nombre)
    {
        var normalizedName = NormalizeName(nombre);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO Doctor (Nombre, Activo)
VALUES ($nombre, 1);

SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$nombre", normalizedName);

        var doctorId = Convert.ToInt32(command.ExecuteScalar());

        return new Doctor
        {
            DoctorId = doctorId,
            Nombre = normalizedName,
            Activo = true
        };
    }

    public void DeactivateDoctor(int doctorId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Doctor
SET Activo = 0
WHERE DoctorId = $doctorId;
";
        command.Parameters.AddWithValue("$doctorId", doctorId);
        command.ExecuteNonQuery();
    }

    public List<CategoriaGasto> GetActiveCategories()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT CategoriaId, Nombre, Activo
FROM CategoriaGasto
WHERE Activo = 1
ORDER BY Nombre;
";

        return ReadCategories(command);
    }

    public List<Doctor> GetActiveDoctors()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT DoctorId, Nombre, Activo
FROM Doctor
WHERE Activo = 1
ORDER BY Nombre;
";

        return ReadDoctors(command);
    }

    public Dia GetDia(DateTime fecha)
    {
        var normalizedDate = fecha.Date;
        var dateText = ToDateText(normalizedDate);

        using var connection = OpenConnection();

        var dia = new Dia
        {
            Fecha = normalizedDate,
            Notas = ReadDayNotes(connection, dateText),
            Doctores = ReadDayDoctors(connection, dateText),
            Gastos = ReadDayExpenses(connection, dateText)
        };

        return dia;
    }

    public List<Doctor> GetAllDoctors()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT DoctorId, Nombre, Activo
FROM Doctor
ORDER BY Activo DESC, Nombre;
";

        return ReadDoctors(command);
    }

    public List<DateTime> GetRegisteredDatesForMonth(int year, int month)
    {
        var monthStart = new DateTime(year, month, 1);
        var nextMonthStart = monthStart.AddMonths(1);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Fecha
FROM Dia
WHERE Fecha >= $monthStart AND Fecha < $nextMonthStart
ORDER BY Fecha;
";
        command.Parameters.AddWithValue("$monthStart", ToDateText(monthStart));
        command.Parameters.AddWithValue("$nextMonthStart", ToDateText(nextMonthStart));

        var dates = new List<DateTime>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            dates.Add(FromDateText(reader.GetString(0)));
        }

        return dates;
    }

    public void SaveDia(Dia dia)
    {
        ArgumentNullException.ThrowIfNull(dia);

        var normalizedDate = dia.Fecha.Date;
        if (normalizedDate > DateTime.Today)
        {
            throw new ArgumentOutOfRangeException(nameof(dia), "No se pueden registrar jornadas futuras.");
        }

        if (dia.Doctores.GroupBy(doctor => doctor.DoctorId).Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException("No se puede registrar el mismo doctor dos veces en una jornada.");
        }

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();

        var dateText = ToDateText(normalizedDate);

        var normalizedNotes = dia.Notas?.Trim() ?? string.Empty;
        var hasContent = normalizedNotes.Length > 0 || dia.Doctores.Count > 0 || dia.Gastos.Count > 0;

        if (!hasContent)
        {
            DeleteDayDetails(connection, transaction, "JornadaDoctor", dateText);
            DeleteDayDetails(connection, transaction, "GastoJornada", dateText);
            DeleteDia(connection, transaction, dateText);
            transaction.Commit();
            return;
        }

        using (var upsertDayCommand = connection.CreateCommand())
        {
            upsertDayCommand.Transaction = transaction;
            upsertDayCommand.CommandText = @"
INSERT INTO Dia (Fecha, Notas)
VALUES ($fecha, $notas)
ON CONFLICT(Fecha) DO UPDATE SET Notas = excluded.Notas;
";
            upsertDayCommand.Parameters.AddWithValue("$fecha", dateText);
            upsertDayCommand.Parameters.AddWithValue("$notas", normalizedNotes);
            upsertDayCommand.ExecuteNonQuery();
        }

        DeleteDayDetails(connection, transaction, "JornadaDoctor", dateText);
        DeleteDayDetails(connection, transaction, "GastoJornada", dateText);

        foreach (var doctor in dia.Doctores)
        {
            using var insertDoctorCommand = connection.CreateCommand();
            insertDoctorCommand.Transaction = transaction;
            insertDoctorCommand.CommandText = @"
INSERT INTO JornadaDoctor (Fecha, DoctorId, GananciaDoctor, GananciaConsultorio)
VALUES ($fecha, $doctorId, $gananciaDoctor, $gananciaConsultorio);
";
            insertDoctorCommand.Parameters.AddWithValue("$fecha", dateText);
            insertDoctorCommand.Parameters.AddWithValue("$doctorId", doctor.DoctorId);
            insertDoctorCommand.Parameters.AddWithValue("$gananciaDoctor", doctor.GananciaDoctor);
            insertDoctorCommand.Parameters.AddWithValue("$gananciaConsultorio", doctor.GananciaConsultorio);
            insertDoctorCommand.ExecuteNonQuery();
        }

        foreach (var gasto in dia.Gastos)
        {
            using var insertExpenseCommand = connection.CreateCommand();
            insertExpenseCommand.Transaction = transaction;
            insertExpenseCommand.CommandText = @"
INSERT INTO GastoJornada (Fecha, CategoriaId, Descripcion, Monto, SeDescuentaCaja)
VALUES ($fecha, $categoriaId, $descripcion, $monto, $seDescuentaCaja);
";
            insertExpenseCommand.Parameters.AddWithValue("$fecha", dateText);
            insertExpenseCommand.Parameters.AddWithValue("$categoriaId", gasto.CategoriaId);
            insertExpenseCommand.Parameters.AddWithValue("$descripcion", gasto.Descripcion?.Trim() ?? string.Empty);
            insertExpenseCommand.Parameters.AddWithValue("$monto", gasto.Monto);
            insertExpenseCommand.Parameters.AddWithValue("$seDescuentaCaja", gasto.SeDescuentaCaja ? 1 : 0);
            insertExpenseCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private static void DeleteDayDetails(SqliteConnection connection, SqliteTransaction transaction, string tableName, string dateText)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"DELETE FROM {tableName} WHERE Fecha = $fecha;";
        command.Parameters.AddWithValue("$fecha", dateText);
        command.ExecuteNonQuery();
    }

    private static void DeleteDia(SqliteConnection connection, SqliteTransaction transaction, string dateText)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "DELETE FROM Dia WHERE Fecha = $fecha;";
        command.Parameters.AddWithValue("$fecha", dateText);
        command.ExecuteNonQuery();
    }

    private static string NormalizeName(string nombre)
    {
        var normalizedName = nombre?.Trim() ?? string.Empty;
        if (normalizedName.Length is 0 or > 100)
        {
            throw new ArgumentException("El nombre debe tener entre 1 y 100 caracteres.", nameof(nombre));
        }

        return normalizedName;
    }

    private static List<CategoriaGasto> ReadCategories(SqliteCommand command)
    {
        var categories = new List<CategoriaGasto>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            categories.Add(new CategoriaGasto
            {
                CategoriaId = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Activo = reader.GetInt32(2) == 1
            });
        }

        return categories;
    }

    private static List<Doctor> ReadDoctors(SqliteCommand command)
    {
        var doctors = new List<Doctor>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            doctors.Add(new Doctor
            {
                DoctorId = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Activo = reader.GetInt32(2) == 1
            });
        }

        return doctors;
    }

    private static List<JornadaDoctor> ReadDayDoctors(SqliteConnection connection, string dateText)
    {
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT jd.Fecha, jd.DoctorId, d.Nombre, jd.GananciaDoctor, jd.GananciaConsultorio
FROM JornadaDoctor jd
INNER JOIN Doctor d ON d.DoctorId = jd.DoctorId
WHERE jd.Fecha = $fecha
ORDER BY d.Nombre;
";
        command.Parameters.AddWithValue("$fecha", dateText);

        var doctors = new List<JornadaDoctor>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            doctors.Add(new JornadaDoctor
            {
                Fecha = FromDateText(reader.GetString(0)),
                DoctorId = reader.GetInt32(1),
                NombreDoctor = reader.GetString(2),
                GananciaDoctor = reader.GetDecimal(3),
                GananciaConsultorio = reader.GetDecimal(4)
            });
        }

        return doctors;
    }

    private static List<GastoJornada> ReadDayExpenses(SqliteConnection connection, string dateText)
    {
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT GastoId, Fecha, CategoriaId, Descripcion, Monto, SeDescuentaCaja
FROM GastoJornada
WHERE Fecha = $fecha
ORDER BY GastoId;
";
        command.Parameters.AddWithValue("$fecha", dateText);

        var expenses = new List<GastoJornada>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            expenses.Add(new GastoJornada
            {
                GastoId = reader.GetInt32(0),
                Fecha = FromDateText(reader.GetString(1)),
                CategoriaId = reader.GetInt32(2),
                Descripcion = reader.GetString(3),
                Monto = reader.GetDecimal(4),
                SeDescuentaCaja = reader.GetInt32(5) == 1
            });
        }

        return expenses;
    }

    private static string ReadDayNotes(SqliteConnection connection, string dateText)
    {
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Notas
FROM Dia
WHERE Fecha = $fecha
LIMIT 1;
";
        command.Parameters.AddWithValue("$fecha", dateText);

        return Convert.ToString(command.ExecuteScalar()) ?? string.Empty;
    }

    private static DateTime FromDateText(string value)
    {
        return DateTime.ParseExact(value, DateFormat, null);
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection($"Data Source={_databasePath}");
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys = ON;";
        command.ExecuteNonQuery();

        return connection;
    }

    private static string ToDateText(DateTime value)
    {
        return value.ToString(DateFormat);
    }
}

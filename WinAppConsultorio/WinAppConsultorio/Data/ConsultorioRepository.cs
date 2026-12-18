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

    public void UpdateDoctor(int doctorId, string nombre)
    {
        var normalizedName = NormalizeName(nombre);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Doctor
SET Nombre = $nombre
WHERE DoctorId = $doctorId;
";
        command.Parameters.AddWithValue("$nombre", normalizedName);
        command.Parameters.AddWithValue("$doctorId", doctorId);
        command.ExecuteNonQuery();
    }

    public void ReactivateDoctor(int doctorId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Doctor
SET Activo = 1
WHERE DoctorId = $doctorId;
";
        command.Parameters.AddWithValue("$doctorId", doctorId);
        command.ExecuteNonQuery();
    }



    public IReadOnlyList<DoctorEstadistica> GetDoctorStatistics()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT d.DoctorId,
       d.Nombre,
       d.Activo,
       COUNT(DISTINCT jd.Fecha) AS DiasTrabajados,
       COALESCE(SUM(jd.GananciaDoctor), 0) AS TotalGananciaDoctor,
       COALESCE(SUM(jd.GananciaConsultorio), 0) AS TotalGananciaConsultorio
FROM Doctor d
LEFT JOIN JornadaDoctor jd ON d.DoctorId = jd.DoctorId
WHERE d.Activo = 1
GROUP BY d.DoctorId, d.Nombre, d.Activo
ORDER BY d.Nombre;
";

        var list = new List<DoctorEstadistica>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new DoctorEstadistica
            {
                DoctorId = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Activo = reader.GetInt32(2) == 1,
                DiasTrabajados = reader.GetInt32(3),
                TotalGananciaDoctor = reader.GetDecimal(4),
                TotalGananciaConsultorio = reader.GetDecimal(5)
            });
        }

        return list;
    }

    public CategoriaGasto AddCategory(string nombre)
    {
        var normalizedName = NormalizeName(nombre);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO CategoriaGasto (Nombre, Activo)
VALUES ($nombre, 1);

SELECT last_insert_rowid();
";
        command.Parameters.AddWithValue("$nombre", normalizedName);

        var categoriaId = Convert.ToInt32(command.ExecuteScalar());

        return new CategoriaGasto
        {
            CategoriaId = categoriaId,
            Nombre = normalizedName,
            Activo = true
        };
    }

    public void UpdateCategory(int categoriaId, string nuevoNombre)
    {
        var normalizedName = NormalizeName(nuevoNombre);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE CategoriaGasto
SET Nombre = $nombre
WHERE CategoriaId = $categoriaId;
";
        command.Parameters.AddWithValue("$nombre", normalizedName);
        command.Parameters.AddWithValue("$categoriaId", categoriaId);
        command.ExecuteNonQuery();
    }

    public void DeactivateCategory(int categoriaId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE CategoriaGasto
SET Activo = 0
WHERE CategoriaId = $categoriaId;
";
        command.Parameters.AddWithValue("$categoriaId", categoriaId);
        command.ExecuteNonQuery();
    }

    public List<CategoriaGasto> GetAllCategories()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT CategoriaId, Nombre, Activo
FROM CategoriaGasto
ORDER BY Activo DESC, Nombre;
";

        return ReadCategories(command);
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

    public List<GastoJornada> GetExpensesByDateRange(DateTime fromDate, DateTime toDate)
    {
        var startDateText = ToDateText(fromDate.Date);
        var endDateText = ToDateText(toDate.Date);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT g.GastoId, g.Fecha, g.CategoriaId, c.Nombre, g.Descripcion, g.Monto, g.SeDescuentaCaja
FROM GastoJornada g
INNER JOIN CategoriaGasto c ON c.CategoriaId = g.CategoriaId
WHERE g.Fecha >= $startDate AND g.Fecha <= $endDate
ORDER BY g.Fecha DESC, g.GastoId DESC;
";
        command.Parameters.AddWithValue("$startDate", startDateText);
        command.Parameters.AddWithValue("$endDate", endDateText);

        var expenses = new List<GastoJornada>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            expenses.Add(new GastoJornada
            {
                GastoId = reader.GetInt32(0),
                Fecha = FromDateText(reader.GetString(1)),
                CategoriaId = reader.GetInt32(2),
                NombreCategoria = reader.GetString(3),
                Descripcion = reader.GetString(4),
                Monto = reader.GetDecimal(5),
                SeDescuentaCaja = reader.GetInt32(6) == 1
            });
        }

        return expenses;
    }

    public List<ResumenCategoriaGasto> GetExpenseTotalsByCategory(DateTime fromDate, DateTime toDate)
    {
        var startDateText = ToDateText(fromDate.Date);
        var endDateText = ToDateText(toDate.Date);

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT c.CategoriaId, c.Nombre, COALESCE(SUM(g.Monto), 0), COUNT(g.GastoId)
FROM CategoriaGasto c
INNER JOIN GastoJornada g ON g.CategoriaId = c.CategoriaId
WHERE g.Fecha >= $startDate AND g.Fecha <= $endDate
GROUP BY c.CategoriaId, c.Nombre
ORDER BY SUM(g.Monto) DESC, c.Nombre;
";
        command.Parameters.AddWithValue("$startDate", startDateText);
        command.Parameters.AddWithValue("$endDate", endDateText);

        var totals = new List<ResumenCategoriaGasto>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            totals.Add(new ResumenCategoriaGasto
            {
                CategoriaId = reader.GetInt32(0),
                NombreCategoria = reader.GetString(1),
                TotalMonto = reader.GetDecimal(2),
                CantidadGastos = reader.GetInt32(3)
            });
        }

        return totals;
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

    public Senia AddSenia(string nombrePaciente, decimal monto, DateTime fechaIngreso, string notas = "")
    {
        var normalizedName = NormalizeName(nombrePaciente);
        if (monto <= 0)
        {
            throw new ArgumentException("El monto de la seña debe ser mayor a cero.", nameof(monto));
        }

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO Senia (FechaIngreso, FechaEgreso, Monto, NombrePaciente, Notas, Activo)
VALUES ($fechaIngreso, $fechaEgreso, $monto, $nombre, $notas, 1);

SELECT last_insert_rowid();
";
        var dateText = ToDateText(fechaIngreso.Date);
        command.Parameters.AddWithValue("$fechaIngreso", dateText);
        command.Parameters.AddWithValue("$fechaEgreso", dateText);
        command.Parameters.AddWithValue("$monto", monto);
        command.Parameters.AddWithValue("$nombre", normalizedName);
        command.Parameters.AddWithValue("$notas", notas?.Trim() ?? string.Empty);

        var seniaId = Convert.ToInt32(command.ExecuteScalar());

        return new Senia
        {
            SeniaId = seniaId,
            NombrePaciente = normalizedName,
            Monto = monto,
            FechaIngreso = fechaIngreso.Date,
            FechaEgreso = fechaIngreso.Date,
            Notas = notas?.Trim() ?? string.Empty,
            Activa = true
        };
    }

    public void UpdateSenia(int seniaId, string nombrePaciente, decimal monto, DateTime fechaIngreso, string notas)
    {
        var normalizedName = NormalizeName(nombrePaciente);
        if (monto <= 0)
        {
            throw new ArgumentException("El monto de la seña debe ser mayor a cero.", nameof(monto));
        }

        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Senia
SET NombrePaciente = $nombre,
    Monto = $monto,
    FechaIngreso = $fechaIngreso,
    Notas = $notas
WHERE SeniaId = $seniaId;
";
        command.Parameters.AddWithValue("$nombre", normalizedName);
        command.Parameters.AddWithValue("$monto", monto);
        command.Parameters.AddWithValue("$fechaIngreso", ToDateText(fechaIngreso.Date));
        command.Parameters.AddWithValue("$notas", notas?.Trim() ?? string.Empty);
        command.Parameters.AddWithValue("$seniaId", seniaId);
        command.ExecuteNonQuery();
    }

    public void DeactivateSenia(int seniaId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE Senia
SET Activo = 0
WHERE SeniaId = $seniaId;
";
        command.Parameters.AddWithValue("$seniaId", seniaId);
        command.ExecuteNonQuery();
    }

    public void ConsumeSenia(int seniaId, DateTime fechaEgreso, SqliteTransaction? transaction = null, SqliteConnection? existingConnection = null)
    {
        if (existingConnection != null)
        {
            using var command = existingConnection.CreateCommand();
            if (transaction != null) command.Transaction = transaction;
            command.CommandText = @"
UPDATE Senia
SET Activo = 0,
    FechaEgreso = $fechaEgreso
WHERE SeniaId = $seniaId;
";
            command.Parameters.AddWithValue("$fechaEgreso", ToDateText(fechaEgreso.Date));
            command.Parameters.AddWithValue("$seniaId", seniaId);
            command.ExecuteNonQuery();
        }
        else
        {
            using var connection = OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = @"
UPDATE Senia
SET Activo = 0,
    FechaEgreso = $fechaEgreso
WHERE SeniaId = $seniaId;
";
            command.Parameters.AddWithValue("$fechaEgreso", ToDateText(fechaEgreso.Date));
            command.Parameters.AddWithValue("$seniaId", seniaId);
            command.ExecuteNonQuery();
        }
    }

    public List<Senia> GetActiveSenias()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT SeniaId, Monto, FechaIngreso, FechaEgreso, NombrePaciente, Notas, Activo
FROM Senia
WHERE Activo = 1
ORDER BY NombrePaciente;
";

        return ReadSenias(command);
    }

    public List<Senia> GetAllSenias()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT SeniaId, Monto, FechaIngreso, FechaEgreso, NombrePaciente, Notas, Activo
FROM Senia
ORDER BY Activo DESC, FechaIngreso DESC;
";

        return ReadSenias(command);
    }

    private static List<Senia> ReadSenias(SqliteCommand command)
    {
        var senias = new List<Senia>();

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            senias.Add(new Senia
            {
                SeniaId = reader.GetInt32(0),
                Monto = reader.GetDecimal(1),
                FechaIngreso = FromDateText(reader.GetString(2)),
                FechaEgreso = FromDateText(reader.GetString(3)),
                NombrePaciente = reader.GetString(4),
                Notas = reader.GetString(5),
                Activa = reader.GetInt32(6) == 1
            });
        }

        return senias;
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
INSERT INTO JornadaDoctor (Fecha, DoctorId, GananciaDoctor, GananciaConsultorio, GananciaTotal, MontoGananciaEfectivo, MontoGananciaTransferencia, SeniaId, MontoSenia)
VALUES ($fecha, $doctorId, $gananciaDoctor, $gananciaConsultorio, $gananciaTotal, $montoEfectivo, $montoTransferencia, $seniaId, $montoSenia);
";
            insertDoctorCommand.Parameters.AddWithValue("$fecha", dateText);
            insertDoctorCommand.Parameters.AddWithValue("$doctorId", doctor.DoctorId);
            insertDoctorCommand.Parameters.AddWithValue("$gananciaDoctor", doctor.GananciaDoctor);
            insertDoctorCommand.Parameters.AddWithValue("$gananciaConsultorio", doctor.GananciaConsultorio);
            insertDoctorCommand.Parameters.AddWithValue("$gananciaTotal", doctor.GananciaTotal);
            insertDoctorCommand.Parameters.AddWithValue("$montoEfectivo", doctor.MontoGananciaEfectivo);
            insertDoctorCommand.Parameters.AddWithValue("$montoTransferencia", doctor.MontoGananciaTransferencia);
            insertDoctorCommand.Parameters.AddWithValue("$seniaId", (object?)doctor.MontoGananciaSenia?.SeniaId ?? DBNull.Value);
            insertDoctorCommand.Parameters.AddWithValue("$montoSenia", doctor.MontoGananciaSenia?.Monto ?? 0m);
            insertDoctorCommand.ExecuteNonQuery();

            if (doctor.MontoGananciaSenia != null && doctor.MontoGananciaSenia.SeniaId > 0)
            {
                ConsumeSenia(doctor.MontoGananciaSenia.SeniaId, normalizedDate, transaction, connection);
            }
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
SELECT jd.Fecha, jd.DoctorId, d.Nombre, jd.GananciaDoctor, jd.GananciaConsultorio, jd.GananciaTotal,
       jd.MontoGananciaEfectivo, jd.MontoGananciaTransferencia, jd.SeniaId, jd.MontoSenia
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
            var gananciaDoctor = reader.GetDecimal(3);
            var gananciaConsultorio = reader.GetDecimal(4);
            var gananciaTotal = reader.GetDecimal(5);
            var seniaId = reader.IsDBNull(8) ? (int?)null : reader.GetInt32(8);

            doctors.Add(new JornadaDoctor
            {
                Fecha = FromDateText(reader.GetString(0)),
                DoctorId = reader.GetInt32(1),
                NombreDoctor = reader.GetString(2),
                GananciaDoctor = gananciaDoctor,
                GananciaConsultorio = gananciaConsultorio,
                GananciaTotal = gananciaTotal == 0 ? gananciaDoctor + gananciaConsultorio : gananciaTotal,
                MontoGananciaEfectivo = reader.GetDecimal(6),
                MontoGananciaTransferencia = reader.GetDecimal(7),
                MontoGananciaSenia = seniaId.HasValue
                    ? new Senia { SeniaId = seniaId.Value, Monto = reader.GetDecimal(9) }
                    : null
            });
        }

        return doctors;
    }

    public IReadOnlyList<ResumenMesHistorico> GetAnnualHistory(int year, DateTime? referenceToday = null)
    {
        var today = (referenceToday ?? DateTime.Today).Date;
        var yearPrefix = $"{year:D4}-";
        var monthlyData = new Dictionary<int, (int Dias, decimal Recaudacion, decimal Gastos)>();
        for (var m = 1; m <= 12; m++)
        {
            monthlyData[m] = (0, 0m, 0m);
        }

        using var connection = OpenConnection();

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
SELECT substr(d.Fecha, 6, 2) AS Mes,
       COUNT(DISTINCT d.Fecha) AS DiasTrabajados,
       COALESCE(SUM(CASE WHEN jd.GananciaTotal > 0 THEN jd.GananciaTotal ELSE (jd.GananciaDoctor + jd.GananciaConsultorio) END), 0) AS Recaudacion
FROM Dia d
LEFT JOIN JornadaDoctor jd ON d.Fecha = jd.Fecha
WHERE d.Fecha LIKE $prefix
GROUP BY Mes;
";
            cmd.Parameters.AddWithValue("$prefix", $"{yearPrefix}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var mes = int.Parse(reader.GetString(0));
                var dias = reader.GetInt32(1);
                var rec = reader.GetDecimal(2);
                var current = monthlyData[mes];
                monthlyData[mes] = (dias, rec, current.Gastos);
            }
        }

        using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = @"
SELECT substr(Fecha, 6, 2) AS Mes,
       COALESCE(SUM(Monto), 0) AS TotalGastos
FROM GastoJornada
WHERE Fecha LIKE $prefix
GROUP BY Mes;
";
            cmd.Parameters.AddWithValue("$prefix", $"{yearPrefix}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var mes = int.Parse(reader.GetString(0));
                var gastos = reader.GetDecimal(1);
                var current = monthlyData[mes];
                monthlyData[mes] = (current.Dias, current.Recaudacion, gastos);
            }
        }

        var culture = new System.Globalization.CultureInfo("es-ES");
        var result = new List<ResumenMesHistorico>(12);
        for (var m = 1; m <= 12; m++)
        {
            var data = monthlyData[m];
            var monthDate = new DateTime(year, m, 1);
            var rawName = monthDate.ToString("MMMM", culture);
            var formattedName = char.ToUpper(rawName[0]) + rawName[1..];

            EstadoMesHistorico estado;
            if (year < today.Year || (year == today.Year && m < today.Month))
            {
                estado = EstadoMesHistorico.Pasado;
            }
            else if (year == today.Year && m == today.Month)
            {
                estado = EstadoMesHistorico.Actual;
            }
            else
            {
                estado = EstadoMesHistorico.Futuro;
            }

            result.Add(new ResumenMesHistorico
            {
                Anio = year,
                Mes = m,
                NombreMes = formattedName,
                DiasTrabajados = data.Dias,
                RecaudacionTotal = data.Recaudacion,
                GastosTotales = data.Gastos,
                Estado = estado
            });
        }

        return result;
    }

    public IReadOnlyList<int> GetAvailableYears(int? currentYear = null)
    {
        var baseYear = currentYear ?? DateTime.Today.Year;
        var years = new HashSet<int> { baseYear };

        using var connection = OpenConnection();
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT CAST(substr(Fecha, 1, 4) AS INTEGER) FROM Dia WHERE Fecha IS NOT NULL AND length(Fecha) >= 4;";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
            {
                years.Add(reader.GetInt32(0));
            }
        }

        return years.OrderByDescending(y => y).ToList();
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

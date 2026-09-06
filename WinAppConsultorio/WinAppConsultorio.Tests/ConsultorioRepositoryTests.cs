using Microsoft.Data.Sqlite;
using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Tests;

public sealed class ConsultorioRepositoryTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"WinAppConsultorio.RepositoryTests.{Guid.NewGuid():N}");
    private string _databasePath = string.Empty;

    [Fact]
    public void GetDia_ReturnsEmptyDay_WhenNoDataExists()
    {
        var repository = CreateRepository();
        var targetDate = new DateTime(2026, 08, 07);

        var dia = repository.GetDia(targetDate);

        Assert.Equal(targetDate, dia.Fecha);
        Assert.Equal(string.Empty, dia.Notas);
        Assert.Empty(dia.Doctores);
        Assert.Empty(dia.Gastos);
        Assert.Equal(0m, dia.RecaudacionTotal);
        Assert.Equal(0m, dia.GananciaNetaConsultorio);
    }

    [Fact]
    public void SaveDia_PersistsNotesDoctorsAndExpenses()
    {
        var repository = CreateRepository();
        var firstDoctor = repository.AddDoctor("Dra. Ana Perez");
        var secondDoctor = repository.AddDoctor("Dr. Juan Lopez");
        var categories = repository.GetActiveCategories();
        var materiales = Assert.Single(categories, category => category.Nombre == "Materiales");
        var servicios = Assert.Single(categories, category => category.Nombre == "Servicios");

        var dia = new Dia
        {
            Fecha = new DateTime(2026, 08, 07),
            Notas = "Jornada con buena demanda.",
            Doctores =
            [
                new JornadaDoctor
                {
                    Fecha = new DateTime(2026, 08, 07),
                    DoctorId = firstDoctor.DoctorId,
                    NombreDoctor = firstDoctor.Nombre,
                    GananciaDoctor = 150m,
                    GananciaConsultorio = 100m
                },
                new JornadaDoctor
                {
                    Fecha = new DateTime(2026, 08, 07),
                    DoctorId = secondDoctor.DoctorId,
                    NombreDoctor = secondDoctor.Nombre,
                    GananciaDoctor = 80m,
                    GananciaConsultorio = 60m
                }
            ],
            Gastos =
            [
                new GastoJornada
                {
                    Fecha = new DateTime(2026, 08, 07),
                    CategoriaId = materiales.CategoriaId,
                    Descripcion = "Resina",
                    Monto = 30m
                },
                new GastoJornada
                {
                    Fecha = new DateTime(2026, 08, 07),
                    CategoriaId = servicios.CategoriaId,
                    Descripcion = "Internet",
                    Monto = 20m
                }
            ]
        };

        repository.SaveDia(dia);

        var loaded = repository.GetDia(dia.Fecha);

        Assert.Equal("Jornada con buena demanda.", loaded.Notas);
        Assert.Equal(2, loaded.Doctores.Count);
        Assert.Equal(2, loaded.Gastos.Count);
        Assert.Equal(390m, loaded.RecaudacionTotal);
        Assert.Equal(110m, loaded.GananciaNetaConsultorio);

        Assert.Contains(loaded.Doctores, doctor => doctor.NombreDoctor == "Dra. Ana Perez" && doctor.GananciaTotal == 250m);
        Assert.Contains(loaded.Doctores, doctor => doctor.NombreDoctor == "Dr. Juan Lopez" && doctor.GananciaTotal == 140m);
        Assert.Contains(loaded.Gastos, gasto => gasto.Descripcion == "Resina" && gasto.Monto == 30m);
        Assert.Contains(loaded.Gastos, gasto => gasto.Descripcion == "Internet" && gasto.Monto == 20m);
    }

    [Fact]
    public void GetActiveDoctors_ExcludesDeactivatedDoctors()
    {
        var repository = CreateRepository();
        var activeDoctor = repository.AddDoctor("Dra. Laura Diaz");
        var removedDoctor = repository.AddDoctor("Dr. Marcos Ruiz");

        repository.DeactivateDoctor(removedDoctor.DoctorId);

        var activeDoctors = repository.GetActiveDoctors();

        Assert.Contains(activeDoctors, doctor => doctor.DoctorId == activeDoctor.DoctorId);
        Assert.DoesNotContain(activeDoctors, doctor => doctor.DoctorId == removedDoctor.DoctorId);
    }

    [Fact]
    public void GetActiveCategories_ReturnsSeededCategories()
    {
        var repository = CreateRepository();

        var categories = repository.GetActiveCategories();

        Assert.Equal(new[] { "Limpieza", "Materiales", "Servicios" }, categories.Select(category => category.Nombre).ToArray());
    }

    [Fact]
    public void GetRegisteredDatesForMonth_ReturnsOnlySavedDatesFromRequestedMonth()
    {
        var repository = CreateRepository();

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 07, 05),
            Notas = "Julio"
        });

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 07, 20),
            Notas = "Julio 2"
        });

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 01),
            Notas = "Agosto"
        });

        var dates = repository.GetRegisteredDatesForMonth(2026, 7);

        Assert.Equal(
            new[] { new DateTime(2026, 07, 05), new DateTime(2026, 07, 20) },
            dates.OrderBy(date => date).ToArray());
    }

    [Fact]
    public void SaveDia_RemovesDayRegistration_WhenDayIsCompletelyEmpty()
    {
        var repository = CreateRepository();
        var targetDate = new DateTime(2026, 08, 07);

        repository.SaveDia(new Dia
        {
            Fecha = targetDate,
            Notas = "Con contenido"
        });

        repository.SaveDia(new Dia
        {
            Fecha = targetDate,
            Notas = "   "
        });

        var dates = repository.GetRegisteredDatesForMonth(2026, 8);
        var loaded = repository.GetDia(targetDate);

        Assert.DoesNotContain(targetDate, dates);
        Assert.Equal(string.Empty, loaded.Notas);
        Assert.Empty(loaded.Doctores);
        Assert.Empty(loaded.Gastos);
    }

    [Fact]
    public void SaveDia_PersistsSeDescuentaCajaFlag()
    {
        var repository = CreateRepository();
        var categories = repository.GetActiveCategories();
        var materiales = Assert.Single(categories, category => category.Nombre == "Materiales");
        var servicios = Assert.Single(categories, category => category.Nombre == "Servicios");

        var dia = new Dia
        {
            Fecha = new DateTime(2026, 08, 07),
            Gastos =
            [
                new GastoJornada
                {
                    Fecha = new DateTime(2026, 08, 07),
                    CategoriaId = materiales.CategoriaId,
                    Descripcion = "Resina",
                    Monto = 30m,
                    SeDescuentaCaja = true
                },
                new GastoJornada
                {
                    Fecha = new DateTime(2026, 08, 07),
                    CategoriaId = servicios.CategoriaId,
                    Descripcion = "Internet",
                    Monto = 20m,
                    SeDescuentaCaja = false
                }
            ]
        };

        repository.SaveDia(dia);

        var loaded = repository.GetDia(dia.Fecha);

        Assert.Contains(loaded.Gastos, gasto => gasto.Descripcion == "Resina" && gasto.SeDescuentaCaja);
        Assert.Contains(loaded.Gastos, gasto => gasto.Descripcion == "Internet" && !gasto.SeDescuentaCaja);
    }

    [Fact]
    public void SaveDia_PersistsEditedDoctorTotal_WhenDifferentFromSum()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dra. Editada");

        var dia = new Dia
        {
            Fecha = new DateTime(2026, 08, 07),
            Doctores =
            [
                new JornadaDoctor
                {
                    Fecha = new DateTime(2026, 08, 07),
                    DoctorId = doctor.DoctorId,
                    NombreDoctor = doctor.Nombre,
                    GananciaDoctor = 150m,
                    GananciaConsultorio = 100m,
                    GananciaTotal = 400m
                }
            ]
        };

        repository.SaveDia(dia);

        var loaded = repository.GetDia(dia.Fecha);

        var stored = Assert.Single(loaded.Doctores);
        Assert.Equal(400m, stored.GananciaTotal);
        Assert.Equal(150m, stored.GananciaDoctor);
        Assert.Equal(100m, stored.GananciaConsultorio);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, recursive: true);
        }
    }

    private ConsultorioRepository CreateRepository()
    {
        _databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");
        DatabaseInitializer.EnsureCreated(_databasePath);
        return new ConsultorioRepository(_databasePath);
    }

    [Fact]
    public void GetActiveSenias_ReturnsOnlyActiveSenias()
    {
        var repository = CreateRepository();
        InsertSenia("Paciente A", 50m, activa: true);
        InsertSenia("Paciente B", 80m, activa: false);
        InsertSenia("Paciente C", 30m, activa: true);

        var senias = repository.GetActiveSenias();

        Assert.Equal(2, senias.Count);
        Assert.Contains(senias, senia => senia.NombrePaciente == "Paciente A" && senia.Monto == 50m);
        Assert.Contains(senias, senia => senia.NombrePaciente == "Paciente C" && senia.Monto == 30m);
        Assert.DoesNotContain(senias, senia => senia.NombrePaciente == "Paciente B");
    }

    [Fact]
    public void SaveDia_PersistsPaymentSplit()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dra. Pagos");
        InsertSenia("Paciente Senia", 40m, activa: true);
        var senia = Assert.Single(repository.GetActiveSenias());

        var dia = new Dia
        {
            Fecha = new DateTime(2026, 08, 07),
            Doctores =
            [
                new JornadaDoctor
                {
                    Fecha = new DateTime(2026, 08, 07),
                    DoctorId = doctor.DoctorId,
                    NombreDoctor = doctor.Nombre,
                    GananciaDoctor = 200m,
                    GananciaConsultorio = 100m,
                    GananciaTotal = 300m,
                    MontoGananciaEfectivo = 180m,
                    MontoGananciaTransferencia = 80m,
                    MontoGananciaSenia = senia
                }
            ]
        };

        repository.SaveDia(dia);

        var loaded = repository.GetDia(dia.Fecha);
        var stored = Assert.Single(loaded.Doctores);

        Assert.Equal(180m, stored.MontoGananciaEfectivo);
        Assert.Equal(80m, stored.MontoGananciaTransferencia);
        Assert.NotNull(stored.MontoGananciaSenia);
        Assert.Equal(senia.SeniaId, stored.MontoGananciaSenia!.SeniaId);
        Assert.Equal(40m, stored.MontoGananciaSenia.Monto);
    }

    [Fact]
    public void AddCategory_PersistsActiveCategory()
    {
        var repository = CreateRepository();
        var category = repository.AddCategory("Equipamiento");

        Assert.True(category.CategoriaId > 0);
        Assert.Equal("Equipamiento", category.Nombre);
        Assert.True(category.Activo);

        var active = repository.GetActiveCategories();
        Assert.Contains(active, c => c.CategoriaId == category.CategoriaId && c.Nombre == "Equipamiento");
    }

    [Fact]
    public void UpdateCategory_ChangesNameSuccessfully()
    {
        var repository = CreateRepository();
        var category = repository.AddCategory("Varios");

        repository.UpdateCategory(category.CategoriaId, "Gastos Varios");

        var all = repository.GetAllCategories();
        var updated = Assert.Single(all, c => c.CategoriaId == category.CategoriaId);
        Assert.Equal("Gastos Varios", updated.Nombre);
    }

    [Fact]
    public void DeactivateCategory_ExcludesFromActiveCategories()
    {
        var repository = CreateRepository();
        var category = repository.AddCategory("Temporal");

        repository.DeactivateCategory(category.CategoriaId);

        var active = repository.GetActiveCategories();
        Assert.DoesNotContain(active, c => c.CategoriaId == category.CategoriaId);

        var all = repository.GetAllCategories();
        var deactivated = Assert.Single(all, c => c.CategoriaId == category.CategoriaId);
        Assert.False(deactivated.Activo);
    }

    [Fact]
    public void GetExpensesByDateRange_ReturnsExpensesWithinRange()
    {
        var repository = CreateRepository();
        var categories = repository.GetActiveCategories();
        var materiales = Assert.Single(categories, c => c.Nombre == "Materiales");
        var servicios = Assert.Single(categories, c => c.Nombre == "Servicios");

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 01),
            Gastos = [new GastoJornada { Fecha = new DateTime(2026, 08, 01), CategoriaId = materiales.CategoriaId, Descripcion = "Algodón", Monto = 50m }]
        });

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 15),
            Gastos = [new GastoJornada { Fecha = new DateTime(2026, 08, 15), CategoriaId = servicios.CategoriaId, Descripcion = "Luz", Monto = 120m }]
        });

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 30),
            Gastos = [new GastoJornada { Fecha = new DateTime(2026, 08, 30), CategoriaId = materiales.CategoriaId, Descripcion = "Guantes", Monto = 40m }]
        });

        var results = repository.GetExpensesByDateRange(new DateTime(2026, 08, 01), new DateTime(2026, 08, 20));

        Assert.Equal(2, results.Count);
        Assert.Contains(results, g => g.Descripcion == "Algodón" && g.NombreCategoria == "Materiales" && g.Monto == 50m);
        Assert.Contains(results, g => g.Descripcion == "Luz" && g.NombreCategoria == "Servicios" && g.Monto == 120m);
        Assert.DoesNotContain(results, g => g.Descripcion == "Guantes");
    }

    [Fact]
    public void GetExpenseTotalsByCategory_GroupsAndCalculatesSums()
    {
        var repository = CreateRepository();
        var categories = repository.GetActiveCategories();
        var materiales = Assert.Single(categories, c => c.Nombre == "Materiales");
        var servicios = Assert.Single(categories, c => c.Nombre == "Servicios");

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 05),
            Gastos =
            [
                new GastoJornada { Fecha = new DateTime(2026, 08, 05), CategoriaId = materiales.CategoriaId, Descripcion = "Gasto 1", Monto = 100m },
                new GastoJornada { Fecha = new DateTime(2026, 08, 05), CategoriaId = materiales.CategoriaId, Descripcion = "Gasto 2", Monto = 50m },
                new GastoJornada { Fecha = new DateTime(2026, 08, 05), CategoriaId = servicios.CategoriaId, Descripcion = "Gasto 3", Monto = 80m }
            ]
        });

        var totals = repository.GetExpenseTotalsByCategory(new DateTime(2026, 08, 01), new DateTime(2026, 08, 31));

        var matTotal = Assert.Single(totals, t => t.NombreCategoria == "Materiales");
        Assert.Equal(150m, matTotal.TotalMonto);
        Assert.Equal(2, matTotal.CantidadGastos);

        var servTotal = Assert.Single(totals, t => t.NombreCategoria == "Servicios");
        Assert.Equal(80m, servTotal.TotalMonto);
        Assert.Equal(1, servTotal.CantidadGastos);
    }

    private void InsertSenia(string nombrePaciente, decimal monto, bool activa)
    {
        using var connection = new SqliteConnection($"Data Source={_databasePath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO Senia (FechaIngreso, FechaEgreso, Monto, NombrePaciente, Notas, Activo)
VALUES ('2026-01-01', '2026-01-02', $monto, $nombre, '', $activa);
";
        command.Parameters.AddWithValue("$monto", monto);
        command.Parameters.AddWithValue("$nombre", nombrePaciente);
        command.Parameters.AddWithValue("$activa", activa ? 1 : 0);
        command.ExecuteNonQuery();
    }
}

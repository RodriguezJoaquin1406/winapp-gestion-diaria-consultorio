using Microsoft.Data.Sqlite;
using WinAppConsultorio.Data;
using WinAppConsultorio.Domain;

namespace WinAppConsultorio.Tests;

public sealed class ConsultorioRepositoryTests : IDisposable
{
    private readonly string _tempDirectory = Path.Combine(Path.GetTempPath(), $"WinAppConsultorio.RepositoryTests.{Guid.NewGuid():N}");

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
        var databasePath = Path.Combine(_tempDirectory, "data", "consultorio.db");
        DatabaseInitializer.EnsureCreated(databasePath);
        return new ConsultorioRepository(databasePath);
    }
}

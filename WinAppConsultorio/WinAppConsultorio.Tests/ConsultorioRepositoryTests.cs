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

    [Fact]
    public void GetAnnualHistory_Returns12MonthsWithCorrectAggregations()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dr. Test");
        var category = repository.GetActiveCategories().First();

        // Save day in August 2026
        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 10),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2026, 08, 10), DoctorId = doctor.DoctorId, NombreDoctor = doctor.Nombre, GananciaTotal = 200m, GananciaDoctor = 100m, GananciaConsultorio = 100m }
            ],
            Gastos =
            [
                new GastoJornada { Fecha = new DateTime(2026, 08, 10), CategoriaId = category.CategoriaId, Descripcion = "Gasto 1", Monto = 50m }
            ]
        });

        // Save second day in August 2026
        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 11),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2026, 08, 11), DoctorId = doctor.DoctorId, NombreDoctor = doctor.Nombre, GananciaTotal = 300m, GananciaDoctor = 150m, GananciaConsultorio = 150m }
            ],
            Gastos =
            [
                new GastoJornada { Fecha = new DateTime(2026, 08, 11), CategoriaId = category.CategoriaId, Descripcion = "Gasto 2", Monto = 70m }
            ]
        });

        var history = repository.GetAnnualHistory(2026, new DateTime(2026, 08, 15));

        Assert.Equal(12, history.Count);

        var august = history.Single(m => m.Mes == 8);
        Assert.Equal(2, august.DiasTrabajados);
        Assert.Equal(500m, august.RecaudacionTotal);
        Assert.Equal(120m, august.GastosTotales);
        Assert.Equal(380m, august.GananciaNeta);
        Assert.Equal(EstadoMesHistorico.Actual, august.Estado);

        var july = history.Single(m => m.Mes == 7);
        Assert.Equal(0, july.DiasTrabajados);
        Assert.Equal(0m, july.RecaudacionTotal);
        Assert.Equal(0m, july.GastosTotales);
        Assert.Equal(EstadoMesHistorico.Pasado, july.Estado);

        var september = history.Single(m => m.Mes == 9);
        Assert.Equal(EstadoMesHistorico.Futuro, september.Estado);
    }

    [Fact]
    public void GetAnnualHistory_IsolatesRequestedYear()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dr. Test");

        // Save in 2025
        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2025, 05, 10),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2025, 05, 10), DoctorId = doctor.DoctorId, NombreDoctor = doctor.Nombre, GananciaTotal = 500m }
            ]
        });

        // Save in 2026
        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 05, 10),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2026, 05, 10), DoctorId = doctor.DoctorId, NombreDoctor = doctor.Nombre, GananciaTotal = 800m }
            ]
        });

        var history2026 = repository.GetAnnualHistory(2026, new DateTime(2026, 12, 31));
        var may2026 = history2026.Single(m => m.Mes == 5);
        Assert.Equal(800m, may2026.RecaudacionTotal);

        var history2025 = repository.GetAnnualHistory(2025, new DateTime(2026, 12, 31));
        var may2025 = history2025.Single(m => m.Mes == 5);
        Assert.Equal(500m, may2025.RecaudacionTotal);
    }

    [Fact]
    public void GetAvailableYears_ReturnsUniqueYearsIncludingCurrent()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dr. Test");

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2024, 03, 10),
            Doctores = [new JornadaDoctor { Fecha = new DateTime(2024, 03, 10), DoctorId = doctor.DoctorId, NombreDoctor = doctor.Nombre, GananciaTotal = 100m }]
        });

        var years = repository.GetAvailableYears(currentYear: 2026);

        Assert.Contains(2024, years);
        Assert.Contains(2026, years);
        Assert.True(years.SequenceEqual(years.OrderByDescending(y => y)));
    }

    [Fact]
    public void GetDoctorStatistics_CalculatesDaysAndEarningsForActiveDoctors()
    {
        var repository = CreateRepository();
        var drAna = repository.AddDoctor("Dra. Ana");
        var drJuan = repository.AddDoctor("Dr. Juan");
        var drCarlos = repository.AddDoctor("Dr. Carlos");

        // Dr. Ana worked on 2 days
        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 01),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2026, 08, 01), DoctorId = drAna.DoctorId, NombreDoctor = drAna.Nombre, GananciaDoctor = 200m, GananciaConsultorio = 100m, GananciaTotal = 300m },
                new JornadaDoctor { Fecha = new DateTime(2026, 08, 01), DoctorId = drJuan.DoctorId, NombreDoctor = drJuan.Nombre, GananciaDoctor = 150m, GananciaConsultorio = 150m, GananciaTotal = 300m }
            ]
        });

        repository.SaveDia(new Dia
        {
            Fecha = new DateTime(2026, 08, 02),
            Doctores =
            [
                new JornadaDoctor { Fecha = new DateTime(2026, 08, 02), DoctorId = drAna.DoctorId, NombreDoctor = drAna.Nombre, GananciaDoctor = 100m, GananciaConsultorio = 50m, GananciaTotal = 150m }
            ]
        });

        // Deactivate Dr. Carlos
        repository.DeactivateDoctor(drCarlos.DoctorId);

        var stats = repository.GetDoctorStatistics();

        // Only active doctors returned (Ana and Juan)
        Assert.Equal(2, stats.Count);

        var anaStat = Assert.Single(stats, s => s.DoctorId == drAna.DoctorId);
        Assert.Equal(2, anaStat.DiasTrabajados);
        Assert.Equal(300m, anaStat.TotalGananciaDoctor);
        Assert.Equal(150m, anaStat.TotalGananciaConsultorio);
        Assert.Equal(450m, anaStat.TotalRecaudado);

        var juanStat = Assert.Single(stats, s => s.DoctorId == drJuan.DoctorId);
        Assert.Equal(1, juanStat.DiasTrabajados);
        Assert.Equal(150m, juanStat.TotalGananciaDoctor);
        Assert.Equal(150m, juanStat.TotalGananciaConsultorio);
        Assert.Equal(300m, juanStat.TotalRecaudado);
    }

    [Fact]
    public void GetDoctorStatistics_ReturnsZerosForNewDoctorWithoutActivity()
    {
        var repository = CreateRepository();
        var drNuevo = repository.AddDoctor("Dra. Nueva");

        var stats = repository.GetDoctorStatistics();
        var stat = Assert.Single(stats, s => s.DoctorId == drNuevo.DoctorId);

        Assert.Equal(0, stat.DiasTrabajados);
        Assert.Equal(0m, stat.TotalGananciaDoctor);
        Assert.Equal(0m, stat.TotalGananciaConsultorio);
        Assert.Equal(0m, stat.TotalRecaudado);
    }

    [Fact]
    public void GetAllDoctors_ReturnsBothActiveAndInactiveDoctors()
    {
        var repository = CreateRepository();
        var active = repository.AddDoctor("Dr. Activo");
        var inactive = repository.AddDoctor("Dr. Inactivo");
        repository.DeactivateDoctor(inactive.DoctorId);

        var all = repository.GetAllDoctors();

        Assert.Equal(2, all.Count);
        Assert.True(all.Single(d => d.DoctorId == active.DoctorId).Activo);
        Assert.False(all.Single(d => d.DoctorId == inactive.DoctorId).Activo);
    }

    [Fact]
    public void UpdateDoctor_ModifiesDoctorName_AndEnforcesValidation()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dr. Nombre Original");

        repository.UpdateDoctor(doctor.DoctorId, "Dr. Nombre Modificado");

        var updated = repository.GetActiveDoctors().Single(d => d.DoctorId == doctor.DoctorId);
        Assert.Equal("Dr. Nombre Modificado", updated.Nombre);

        Assert.Throws<ArgumentException>(() => repository.UpdateDoctor(doctor.DoctorId, "   "));
        Assert.Throws<ArgumentException>(() => repository.UpdateDoctor(doctor.DoctorId, new string('A', 101)));
    }

    [Fact]
    public void ReactivateDoctor_SetsDoctorActive()
    {
        var repository = CreateRepository();
        var doctor = repository.AddDoctor("Dr. Temporal");
        repository.DeactivateDoctor(doctor.DoctorId);

        Assert.Empty(repository.GetActiveDoctors());

        repository.ReactivateDoctor(doctor.DoctorId);

        var active = Assert.Single(repository.GetActiveDoctors());
        Assert.Equal(doctor.DoctorId, active.DoctorId);
        Assert.True(active.Activo);
    }

    [Fact]
    public void AddSenia_CreatesActiveSeniaWithValidation()
    {
        var repository = CreateRepository();
        var senia = repository.AddSenia("Juan Perez", 500m, new DateTime(2026, 08, 01), "Seña para ortodoncia");

        Assert.True(senia.SeniaId > 0);
        Assert.Equal("Juan Perez", senia.NombrePaciente);
        Assert.Equal(500m, senia.Monto);
        Assert.Equal(new DateTime(2026, 08, 01), senia.FechaIngreso);
        Assert.True(senia.Activa);
        Assert.Equal("Seña para ortodoncia", senia.Notas);

        Assert.Throws<ArgumentException>(() => repository.AddSenia(" ", 500m, DateTime.Today));
        Assert.Throws<ArgumentException>(() => repository.AddSenia("Juan", 0m, DateTime.Today));
        Assert.Throws<ArgumentException>(() => repository.AddSenia("Juan", -50m, DateTime.Today));
    }

    [Fact]
    public void UpdateSenia_ModifiesDataCorrectly()
    {
        var repository = CreateRepository();
        var senia = repository.AddSenia("Juan Perez", 500m, new DateTime(2026, 08, 01), "Nota inicial");

        repository.UpdateSenia(senia.SeniaId, "Juan Carlos Perez", 600m, new DateTime(2026, 08, 02), "Nota actualizada");

        var all = repository.GetAllSenias();
        var updated = Assert.Single(all, s => s.SeniaId == senia.SeniaId);
        Assert.Equal("Juan Carlos Perez", updated.NombrePaciente);
        Assert.Equal(600m, updated.Monto);
        Assert.Equal(new DateTime(2026, 08, 02), updated.FechaIngreso);
        Assert.Equal("Nota actualizada", updated.Notas);
    }

    [Fact]
    public void DeactivateSenia_MarksSeniaInactive()
    {
        var repository = CreateRepository();
        var senia = repository.AddSenia("Maria Gomez", 300m, new DateTime(2026, 08, 01));

        repository.DeactivateSenia(senia.SeniaId);

        Assert.Empty(repository.GetActiveSenias());
        var all = repository.GetAllSenias();
        var inactive = Assert.Single(all, s => s.SeniaId == senia.SeniaId);
        Assert.False(inactive.Activa);
    }

    [Fact]
    public void ConsumeSenia_SetsInactiveAndUpdatesFechaEgreso()
    {
        var repository = CreateRepository();
        var senia = repository.AddSenia("Carlos Diaz", 450m, new DateTime(2026, 08, 01));

        var fechaConsumo = new DateTime(2026, 08, 10);
        repository.ConsumeSenia(senia.SeniaId, fechaConsumo);

        Assert.Empty(repository.GetActiveSenias());
        var all = repository.GetAllSenias();
        var consumed = Assert.Single(all, s => s.SeniaId == senia.SeniaId);
        Assert.False(consumed.Activa);
        Assert.Equal(fechaConsumo, consumed.FechaEgreso);
    }

    [Fact]
    public void GetAllSenias_ReturnsAllSeniasOrdered()
    {
        var repository = CreateRepository();
        var s1 = repository.AddSenia("Paciente 1", 100m, new DateTime(2026, 08, 01));
        var s2 = repository.AddSenia("Paciente 2", 200m, new DateTime(2026, 08, 02));
        repository.DeactivateSenia(s1.SeniaId);

        var all = repository.GetAllSenias();
        Assert.Equal(2, all.Count);
        // Active should come first, then inactive
        Assert.True(all[0].Activa);
        Assert.False(all[1].Activa);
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

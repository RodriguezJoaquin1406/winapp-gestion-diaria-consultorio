using System.Collections;
using System.Reflection;

namespace WinAppConsultorio.Tests;

public sealed class DomainModelTests
{
    private static readonly Assembly AppAssembly = Assembly.Load("WinAppConsultorio");

    [Fact]
    public void JornadaDoctorGananciaTotal_StoresAssignedValue()
    {
        var jornadaDoctorType = GetRequiredType("WinAppConsultorio.Domain.JornadaDoctor");
        var jornadaDoctor = CreateInstance(jornadaDoctorType);

        SetProperty(jornadaDoctorType, jornadaDoctor, "GananciaDoctor", 125.50m);
        SetProperty(jornadaDoctorType, jornadaDoctor, "GananciaConsultorio", 74.50m);
        SetProperty(jornadaDoctorType, jornadaDoctor, "GananciaTotal", 300m);

        Assert.Equal(300m, GetDecimalProperty(jornadaDoctorType, jornadaDoctor, "GananciaTotal"));
    }

    [Fact]
    public void DiaRecaudacionTotal_SumsAllDoctorTotals()
    {
        var diaType = GetRequiredType("WinAppConsultorio.Domain.Dia");
        var jornadaDoctorType = GetRequiredType("WinAppConsultorio.Domain.JornadaDoctor");

        var dia = CreateInstance(diaType);
        var firstDoctor = CreateInstance(jornadaDoctorType);
        var secondDoctor = CreateInstance(jornadaDoctorType);

        SetProperty(jornadaDoctorType, firstDoctor, "GananciaTotal", 150m);
        SetProperty(jornadaDoctorType, secondDoctor, "GananciaTotal", 100m);

        SetProperty(diaType, dia, "Doctores", CreateList(jornadaDoctorType, firstDoctor, secondDoctor));

        Assert.Equal(250m, GetDecimalProperty(diaType, dia, "RecaudacionTotal"));
    }

    [Fact]
    public void DiaGananciaNetaConsultorio_SubtractsExpensesFromClinicAmounts()
    {
        var diaType = GetRequiredType("WinAppConsultorio.Domain.Dia");
        var jornadaDoctorType = GetRequiredType("WinAppConsultorio.Domain.JornadaDoctor");
        var gastoType = GetRequiredType("WinAppConsultorio.Domain.GastoJornada");

        var dia = CreateInstance(diaType);
        var firstDoctor = CreateInstance(jornadaDoctorType);
        var secondDoctor = CreateInstance(jornadaDoctorType);
        var firstExpense = CreateInstance(gastoType);
        var secondExpense = CreateInstance(gastoType);

        SetProperty(jornadaDoctorType, firstDoctor, "GananciaConsultorio", 120m);
        SetProperty(jornadaDoctorType, secondDoctor, "GananciaConsultorio", 30m);
        SetProperty(gastoType, firstExpense, "Monto", 40m);
        SetProperty(gastoType, secondExpense, "Monto", 10m);

        SetProperty(diaType, dia, "Doctores", CreateList(jornadaDoctorType, firstDoctor, secondDoctor));
        SetProperty(diaType, dia, "Gastos", CreateList(gastoType, firstExpense, secondExpense));

        Assert.Equal(100m, GetDecimalProperty(diaType, dia, "GananciaNetaConsultorio"));
    }

    [Fact]
    public void DiaTotales_CalculatesCashTransfersAndNetCashSaldoCorrectly()
    {
        var senia = new WinAppConsultorio.Domain.Senia { SeniaId = 1, Monto = 50m, Activa = true };

        var dia = new WinAppConsultorio.Domain.Dia
        {
            Fecha = new DateTime(2026, 08, 07),
            Doctores =
            [
                new WinAppConsultorio.Domain.JornadaDoctor
                {
                    DoctorId = 1,
                    NombreDoctor = "Dr. Uno",
                    GananciaDoctor = 200m,
                    GananciaConsultorio = 100m,
                    GananciaTotal = 300m,
                    MontoGananciaEfectivo = 150m,
                    MontoGananciaTransferencia = 100m,
                    MontoGananciaSenia = senia
                },
                new WinAppConsultorio.Domain.JornadaDoctor
                {
                    DoctorId = 2,
                    NombreDoctor = "Dr. Dos",
                    GananciaDoctor = 100m,
                    GananciaConsultorio = 50m,
                    GananciaTotal = 150m,
                    MontoGananciaEfectivo = 100m,
                    MontoGananciaTransferencia = 50m,
                    MontoGananciaSenia = null
                }
            ],
            Gastos =
            [
                new WinAppConsultorio.Domain.GastoJornada { Monto = 60m, SeDescuentaCaja = true },
                new WinAppConsultorio.Domain.GastoJornada { Monto = 40m, SeDescuentaCaja = false }
            ]
        };

        Assert.Equal(450m, dia.RecaudacionTotal);
        Assert.Equal(250m, dia.TotalEfectivoIngresado);
        Assert.Equal(150m, dia.TotalTransferenciaIngresado);
        Assert.Equal(50m, dia.TotalSeniasIngresado);
        Assert.Equal(100m, dia.TotalGastos);
        Assert.Equal(60m, dia.TotalGastosEfectivoCaja);
        Assert.Equal(40m, dia.TotalGastosTransferencia);
        Assert.Equal(190m, dia.SaldoEfectivoEnCaja); // 250 - 60 = 190
        Assert.Equal(350m, dia.GananciaNetaGlobal); // 450 - 100 = 350
    }

    private static object CreateInstance(Type type)
    {
        return Activator.CreateInstance(type)
            ?? throw new Xunit.Sdk.XunitException($"No se pudo crear una instancia de '{type.FullName}'.");
    }

    private static object CreateList(Type itemType, params object[] items)
    {
        var listType = typeof(List<>).MakeGenericType(itemType);
        var list = (IList)Activator.CreateInstance(listType)!;

        foreach (var item in items)
        {
            list.Add(item);
        }

        return list;
    }

    private static decimal GetDecimalProperty(Type type, object instance, string propertyName)
    {
        var property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property);

        return Convert.ToDecimal(property!.GetValue(instance));
    }

    private static Type GetRequiredType(string fullName)
    {
        return AppAssembly.GetType(fullName)
            ?? throw new Xunit.Sdk.XunitException($"No se encontro el tipo '{fullName}'.");
    }

    private static void SetProperty(Type type, object instance, string propertyName, object value)
    {
        var property = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(property);
        property!.SetValue(instance, value);
    }
}

using System.Collections;
using System.Reflection;

namespace WinAppConsultorio.Tests;

public sealed class DomainModelTests
{
    private static readonly Assembly AppAssembly = Assembly.Load("WinAppConsultorio");

    [Fact]
    public void JornadaDoctorGananciaTotal_SumsDoctorAndClinicAmounts()
    {
        var jornadaDoctorType = GetRequiredType("WinAppConsultorio.Domain.JornadaDoctor");
        var jornadaDoctor = CreateInstance(jornadaDoctorType);

        SetProperty(jornadaDoctorType, jornadaDoctor, "GananciaDoctor", 125.50m);
        SetProperty(jornadaDoctorType, jornadaDoctor, "GananciaConsultorio", 74.50m);

        Assert.Equal(200m, GetDecimalProperty(jornadaDoctorType, jornadaDoctor, "GananciaTotal"));
    }

    [Fact]
    public void DiaRecaudacionTotal_SumsAllDoctorTotals()
    {
        var diaType = GetRequiredType("WinAppConsultorio.Domain.Dia");
        var jornadaDoctorType = GetRequiredType("WinAppConsultorio.Domain.JornadaDoctor");

        var dia = CreateInstance(diaType);
        var firstDoctor = CreateInstance(jornadaDoctorType);
        var secondDoctor = CreateInstance(jornadaDoctorType);

        SetProperty(jornadaDoctorType, firstDoctor, "GananciaDoctor", 100m);
        SetProperty(jornadaDoctorType, firstDoctor, "GananciaConsultorio", 50m);
        SetProperty(jornadaDoctorType, secondDoctor, "GananciaDoctor", 80m);
        SetProperty(jornadaDoctorType, secondDoctor, "GananciaConsultorio", 20m);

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

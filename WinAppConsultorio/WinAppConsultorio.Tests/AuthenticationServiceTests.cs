using System.Reflection;

namespace WinAppConsultorio.Tests;

public sealed class AuthenticationServiceTests
{
    private static readonly Assembly AppAssembly = Assembly.Load("WinAppConsultorio");

    [Fact]
    public void AreValidCredentials_ReturnsTrueForConfiguredCredentials()
    {
        Assert.True(InvokeAreValidCredentials("consultorio", "9f5j5a.bcn"));
    }

    [Theory]
    [InlineData("consultorio", "incorrecta")]
    [InlineData("otro", "9f5j5a.bcn")]
    [InlineData("", "")]
    public void AreValidCredentials_ReturnsFalseForInvalidCredentials(string username, string password)
    {
        Assert.False(InvokeAreValidCredentials(username, password));
    }

    private static bool InvokeAreValidCredentials(string username, string password)
    {
        var serviceType = GetRequiredType("WinAppConsultorio.Services.AuthenticationService");
        var method = serviceType.GetMethod(
            "AreValidCredentials",
            BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(method);

        return (bool)method!.Invoke(null, new object[] { username, password })!;
    }

    private static Type GetRequiredType(string fullName)
    {
        return AppAssembly.GetType(fullName)
            ?? throw new Xunit.Sdk.XunitException($"No se encontro el tipo '{fullName}'.");
    }
}

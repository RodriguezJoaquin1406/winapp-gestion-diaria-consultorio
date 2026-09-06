namespace WinAppConsultorio.Services;

public static class AuthenticationService
{
    private const string Username = "consultorio";
    //private const string Username = "123";
    private const string Password = "9f5j5a.bcn";
    //private const string Password = "123";
    public static bool AreValidCredentials(string username, string password)
    {
        return username == Username && password == Password;
    }
}

namespace WinAppConsultorio.Services;

public static class AuthenticationService
{
    private const string Username = "admin";
    //private const string Username = "123";
    private const string Password = "admin";
    //private const string Password = "123";
    public static bool AreValidCredentials(string username, string password)
    {
        return username == Username && password == Password;
    }
}

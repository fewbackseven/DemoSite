namespace DemoSite.Security;

public sealed class PasswordDecryptionException : Exception
{
    public PasswordDecryptionException(string message)
        : base(message)
    {
    }
}

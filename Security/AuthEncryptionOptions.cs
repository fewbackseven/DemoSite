namespace DemoSite.Security;

public sealed class AuthEncryptionOptions
{
    public const string SectionName = "AuthEncryption";

    public string PrivateKey { get; set; } = string.Empty;
    public int MinimumKeySize { get; set; } = 2048;
    public int MaxPasswordLength { get; set; } = 128;
}

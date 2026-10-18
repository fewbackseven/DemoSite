namespace DemoSite.Security;

public interface IPasswordDecryptionService
{
    string Decrypt(string encryptedPassword);
    string GetPublicKeyPem();
}

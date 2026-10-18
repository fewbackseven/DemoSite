using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace DemoSite.Security;

public sealed class RsaPasswordDecryptionService : IPasswordDecryptionService, IDisposable
{
    private readonly RSA _rsa;
    private readonly AuthEncryptionOptions _options;

    public RsaPasswordDecryptionService(IOptions<AuthEncryptionOptions> options)
    {
        _options = options.Value;

        if (_options.MinimumKeySize < 2048)
            throw new InvalidOperationException("AuthEncryption:MinimumKeySize must be at least 2048 bits.");

        if (_options.MaxPasswordLength <= 0)
            throw new InvalidOperationException("AuthEncryption:MaxPasswordLength must be greater than zero.");

        var privateKey = _options.PrivateKey?.Trim();
        if (string.IsNullOrWhiteSpace(privateKey))
            throw new InvalidOperationException("AuthEncryption:PrivateKey must contain an RSA PEM private key in configuration.");

        _rsa = RSA.Create();
        try
        {
            _rsa.ImportFromPem(privateKey);
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            _rsa.Dispose();
            throw new InvalidOperationException("AuthEncryption:PrivateKey is not a valid RSA PEM private key.", ex);
        }

        if (_rsa.KeySize < _options.MinimumKeySize)
        {
            _rsa.Dispose();
            throw new InvalidOperationException($"AuthEncryption:PrivateKey must use RSA-{_options.MinimumKeySize} or stronger.");
        }
    }

    public string Decrypt(string encryptedPassword)
    {
        if (string.IsNullOrWhiteSpace(encryptedPassword))
            throw new PasswordDecryptionException("The password payload is required.");

        byte[] ciphertext;
        try
        {
            ciphertext = Convert.FromBase64String(encryptedPassword);
        }
        catch (FormatException)
        {
            throw new PasswordDecryptionException("The password payload is not valid Base64.");
        }

        if (ciphertext.Length != _rsa.KeySize / 8)
            throw new PasswordDecryptionException("The password payload is not valid RSA ciphertext.");

        byte[]? plaintext = null;
        try
        {
            plaintext = _rsa.Decrypt(ciphertext, RSAEncryptionPadding.OaepSHA256);
            var password = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(plaintext);

            if (string.IsNullOrEmpty(password))
                throw new PasswordDecryptionException("The decrypted password payload is invalid.");

            if (password.Length > _options.MaxPasswordLength)
                throw new PasswordDecryptionException("The decrypted password payload is too long.");

            var maximumPlaintextBytes = (_rsa.KeySize / 8) - 2 - (2 * 32);
            if (Encoding.UTF8.GetByteCount(password) > maximumPlaintextBytes)
                throw new PasswordDecryptionException("The decrypted password payload is too long.");

            return password;
        }
        catch (PasswordDecryptionException)
        {
            throw;
        }
        catch (CryptographicException)
        {
            throw new PasswordDecryptionException("The password payload could not be decrypted.");
        }
        catch (DecoderFallbackException)
        {
            throw new PasswordDecryptionException("The decrypted password payload is not valid UTF-8.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(ciphertext);
            if (plaintext is not null)
                CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public string GetPublicKeyPem() => _rsa.ExportSubjectPublicKeyInfoPem();

    public void Dispose() => _rsa.Dispose();
}

using System.Security.Cryptography;

if (args.Length is < 1 or > 2 ||
    !int.TryParse(args[0], out var keySize) ||
    keySize is not (2048 or 3072))
{
    Console.Error.WriteLine("Usage: AuthKeyGen <2048|3072> [output-directory]");
    return 1;
}

var outputDirectory = args.Length == 2
    ? Path.GetFullPath(args[1])
    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "secrets"));

Directory.CreateDirectory(outputDirectory);
var privatePath = Path.Combine(outputDirectory, "auth-private-key.pem");
var publicPath = Path.Combine(outputDirectory, "auth-public-key.pem");

using var rsa = RSA.Create(keySize);
File.WriteAllText(privatePath, rsa.ExportPkcs8PrivateKeyPem());
File.WriteAllText(publicPath, rsa.ExportSubjectPublicKeyInfoPem());

Console.WriteLine($"Private key written to (keep secret): {privatePath}");
Console.WriteLine($"Public key written to: {publicPath}");
Console.WriteLine(File.ReadAllText(publicPath));
return 0;

# Encrypted authentication passwords

The API accepts RSA-OAEP/SHA-256 ciphertext, Base64-encoded in the existing JSON `password` property. HTTPS remains required; RSA encryption is defense-in-depth and does not replace TLS.

## Generate keys

From the repository root, run:

```powershell
.\scripts\Generate-AuthRsaKeys.ps1 -KeySize 3072
```

The script prints the public key in the exact SubjectPublicKeyInfo format required by Web Crypto:

```text
-----BEGIN PUBLIC KEY-----
...generated base64...
-----END PUBLIC KEY-----
```

Copy the complete output, including both header and footer, to the frontend environment as `REACT_APP_AUTH_PUBLIC_KEY`. Do not edit, wrap, or Base64-encode the PEM value again. The generated private key is written to `secrets/auth-private-key.pem`, which is ignored by Git.

The backend loads the private key from the `AuthEncryption:PrivateKey` configuration value. For local development, set the environment variable using the ASP.NET Core nested-key convention:

```powershell
$env:AuthEncryption__PrivateKey = Get-Content .\secrets\auth-private-key.pem -Raw
 dotnet run --launch-profile https
```

The private key must never be committed, returned by an API, included in the frontend bundle, or logged. The anonymous `GET /api/auth/public-key` endpoint returns only the public key for operational convenience; the frontend may instead use the copied environment value.

## Production secret storage

Store the complete private PEM as a secret named `AuthEncryption--PrivateKey` (or an equivalent application setting mapped to `AuthEncryption:PrivateKey`) in Azure Key Vault, AWS Secrets Manager, or the deployment platform's secret store. Grant only the API workload identity read access, inject it as `AuthEncryption__PrivateKey`, and rotate the key by coordinating a frontend public-key deployment with the backend private key. Never put this value in `appsettings.json` or source control.

The configured key must be RSA-2048 or RSA-3072. With RSA-3072 and OAEP/SHA-256, the maximum UTF-8 plaintext is 318 bytes. Registration retains the existing 12–128 character password rule, and the backend also rejects passwords exceeding the RSA byte limit.

## CORS and HTTPS

No CORS change is required: the existing `AllowFrontend` policy already permits the configured frontend origin, JSON headers, and credentials. Keep the frontend origin restricted to the deployed HTTPS origin. Keep `UseHttpsRedirection`, and serve the API over HTTPS in every non-development environment.

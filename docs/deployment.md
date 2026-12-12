# Deploying to a Linux VPS

The `Build and deploy to VPS` GitHub Actions workflow publishes the API for Linux x64 and deploys it whenever `special-funicular` is updated. It can also be started manually from the repository's **Actions** tab. The workflow copies files over SSH and restarts an existing systemd service; it does not install or configure the VPS.

## GitHub configuration

The workflow is currently configured with these non-secret VPS details:

| Variable | Value |
| --- | --- |
| `VPS_HOST` | `95.135.166.15` |
| `VPS_USER` | `deploy` |
| `VPS_PORT` | `22` |
| `VPS_DEPLOY_PATH` | `/opt/webapp/releases/20261017T1003Z` |
| `VPS_SERVICE_NAME` | `webapp` |

Add these repository **Actions secrets** under **Settings → Secrets and variables → Actions → Secrets**:

| Secret | Value |
| --- | --- |
| `VPS_SSH_KEY` | Private key for a deployment-only SSH key authorized for `VPS_USER` |
| `VPS_KNOWN_HOSTS` | Verified SSH host-key line(s) for the VPS |

Obtain the VPS host key through a trusted channel and verify its fingerprint before saving it. The deployment user needs write access to `VPS_DEPLOY_PATH`, permission to run `systemctl restart <VPS_SERVICE_NAME>` without an interactive password, and `rsync` installed on the VPS.

For the currently deployed VPS, the observed systemd unit is `webapp.service`, its working directory is `/etc/webapp`, and it starts `/opt/webapp/releases/20261017T1003Z/DemoSite.dll`. The workflow deploys into this existing release directory and restarts the existing service. Prefer a dedicated deployment SSH account over root, granting it write access to the release directory and narrowly scoped permission to restart `webapp.service`.

## VPS prerequisites

- Install the **.NET 10 ASP.NET Core Runtime**; the currently reported runtime is .NET 8, which cannot run this .NET 10 app. Verify that `dotnet --list-runtimes` lists `Microsoft.AspNetCore.App 10.x`. Ensure MongoDB is reachable from the API.
- Keep the existing service configured to run `dotnet <VPS_DEPLOY_PATH>/DemoSite.dll`. The workflow deliberately excludes published `appsettings*.json` files so deployment does not overwrite server-side appsettings. Keep production settings in the existing protected configuration (or a protected environment file); at minimum configure `Mongo__ConnectionString`, `Jwt__Key`, and `AuthEncryption__PrivateKey`, and set the production JWT issuer/audience as appropriate. Never use the development JWT key or put secrets in GitHub variables or the repository.
- Put the API behind HTTPS and configure its frontend CORS origin. The current CORS policy in `Program.cs` allows only `https://localhost:3000`, so update it for the deployed frontend before browser clients use the API.

Once configured, pushing a commit to `special-funicular` starts the deployment. The workflow can also be run manually, but it always deploys the current `special-funicular` branch.

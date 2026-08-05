# Azure Free-Tier Deployment

Date: July 9, 2026

## Recommended Shape

Use Azure Container Apps for the six .NET deployables and one Azure Database for PostgreSQL Flexible Server for the four product databases.

Deployables:

- `AxiPlus.API`
- `AxiPlus.Web`
- `AxiForge.API`
- `AxiForge.Web`
- `AxiHire.API`
- `AxiHire.Web`

Databases on one PostgreSQL server:

- `AxiCoreDb`
- `AxiPlusDb`
- `AxiForgeDb`
- `AxiHireDb`

## Free-Tier Note

Azure Container Apps has always-free monthly usage allowances. Azure Database for PostgreSQL Flexible Server and Azure Container Registry Standard are free for 12 months for eligible new Azure accounts, not permanently free. If permanent free database hosting is required later, move the data layer to Azure Cosmos DB free tier or an external free PostgreSQL provider.

## Code Changes For Azure

- Added Dockerfiles for every API and web app.
- Added `.dockerignore`.
- Added production appsettings templates for environment-variable driven deployment.
- Added proxy header handling for Azure TLS termination.
- Added environment-driven CORS origins for hosted web apps.
- Added Azure-safe data-protection key paths using `HOME` when available.
- Added `/api/health` to AxiPlus API so all APIs expose health checks.
- Added AxiHire passport analytics wiring so AxiHire API receives read connections to `AxiPlusDb` and `AxiForgeDb` in addition to `AxiCoreDb` and `AxiHireDb`.

## Prerequisites

- Azure CLI signed in with `az login`.
- Docker running locally.
- An Azure subscription with the Container Apps extension available.
- A unique Azure Container Registry name.
- A unique PostgreSQL Flexible Server name.

Install or update the Container Apps extension:

```powershell
az extension add --name containerapp --upgrade
```

## Local Verification

Before creating Azure resources, verify the solution and all deployable publish outputs:

```powershell
dotnet build .\AxiCore.sln
.\scripts\Test-AzurePublish.ps1
```

The publish script writes to `%TEMP%\axicore-azure-publish-check` by default and does not create cloud resources.

If PowerShell blocks local scripts, use:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Test-AzurePublish.ps1
```

Check deployment prerequisites:

```powershell
az account show
docker version
```

If `az` is not recognized, install Azure CLI first and run `az login`.

## Deploy

Run from the repository root:

```powershell
.\scripts\deploy-azure-container-apps.ps1 `
  -ResourceGroup axicore-free-rg `
  -Location centralindia `
  -AcrName axicorefreeacr123 `
  -PostgresServerName axicore-free-pg-123 `
  -PostgresAdminPassword "Use-A-Strong-Password-Here" `
  -JwtKey "Use-A-Long-Random-Jwt-Key-At-Least-32-Chars" `
  -SignedTokenKey "Use-A-Long-Random-Launch-Key-At-Least-32-Chars" `
  -EmailDeliveryMode Console
```

If PowerShell blocks the deployment script, run the same command through:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\deploy-azure-container-apps.ps1 `
  -ResourceGroup axicore-free-rg `
  -Location centralindia `
  -AcrName axicorefreeacr123 `
  -PostgresServerName axicore-free-pg-123 `
  -PostgresAdminPassword "Use-A-Strong-Password-Here" `
  -JwtKey "Use-A-Long-Random-Jwt-Key-At-Least-32-Chars" `
  -SignedTokenKey "Use-A-Long-Random-Launch-Key-At-Least-32-Chars" `
  -EmailDeliveryMode Console
```

To send real registration credentials through SMTP, pass the same deployment command with:

```powershell
  -EmailDeliveryMode Smtp `
  -EmailFromEmail "no-reply@yourdomain.com" `
  -SmtpHost "smtp.yourprovider.com" `
  -SmtpPort 587 `
  -SmtpUsername "smtp-user" `
  -SmtpPassword "smtp-password"
```

The script:

- Creates a resource group.
- Creates Azure Container Registry.
- Builds and pushes all six container images.
- Creates PostgreSQL Flexible Server.
- Creates the four databases.
- Creates an Azure Container Apps environment.
- Deploys the three APIs and three web apps.
- Wires web API base URLs, CORS origins, and the AxiPlus-to-AxiForge launch URL.

## Environment Variables

The script sets these through Azure Container Apps:

- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection`
- `ConnectionStrings__AxiCoreDb`
- `ConnectionStrings__AxiForgeDb`
- `ConnectionStrings__AxiHireDb`
- `ApiSettings__BaseUrl`
- `Jwt__Key`
- `SignedTokens__SigningKey`
- `Cors__AllowedOrigins__0`
- `Integrations__AxiForge__BaseUrl`
- `EmailDelivery__Mode`
- `EmailDelivery__FromEmail`
- `EmailDelivery__Smtp__Host`
- `EmailDelivery__Smtp__Port`
- `EmailDelivery__Smtp__Username`
- `EmailDelivery__Smtp__Password`
- `EmailDelivery__Smtp__EnableSsl`
- `EmailDelivery__AppBaseUrl`

For AxiHire API, `ConnectionStrings__DefaultConnection` points to `AxiPlusDb`, `ConnectionStrings__AxiForgeDb` points to `AxiForgeDb`, and calculated AxiPassport snapshots are stored in `AxiHireDb`.

## Cost Controls

- Container apps use `--min-replicas 0` and `--max-replicas 1`.
- PostgreSQL uses burstable `Standard_B1ms` with 32 GB storage.
- Keep traffic low to stay within free monthly Container Apps usage.
- Delete the resource group when finished testing:

```powershell
az group delete --name axicore-free-rg
```

## Production Hardening Later

- Move PostgreSQL public access behind private networking.
- Store secrets in Key Vault.
- Use managed identity for Azure Container Registry pulls.
- Configure SMTP provider for real email delivery.
- Configure custom domains and SSL.
- Add backup/restore policy before real customer data.

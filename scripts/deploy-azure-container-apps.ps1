param(
    [Parameter(Mandatory = $true)]
    [string]$ResourceGroup,

    [string]$Location = "centralindia",

    [string]$ContainerAppsEnvironment = "axicore-env",

    [Parameter(Mandatory = $true)]
    [string]$AcrName,

    [Parameter(Mandatory = $true)]
    [string]$PostgresServerName,

    [string]$PostgresAdminUser = "axiadmin",

    [Parameter(Mandatory = $true)]
    [string]$PostgresAdminPassword,

    [Parameter(Mandatory = $true)]
    [string]$JwtKey,

    [Parameter(Mandatory = $true)]
    [string]$SignedTokenKey,

    [string]$EmailDeliveryMode = "Console",

    [string]$EmailFromEmail = "no-reply@axionora.local",

    [string]$SmtpHost = "",

    [int]$SmtpPort = 587,

    [string]$SmtpUsername = "",

    [string]$SmtpPassword = "",

    [bool]$SmtpEnableSsl = $true,

    [string]$ImageTag = "latest"
)

$ErrorActionPreference = "Stop"

function Assert-CommandAvailable {
    param([string]$CommandName)

    if (-not (Get-Command $CommandName -ErrorAction SilentlyContinue)) {
        throw "Required command '$CommandName' was not found. Install it before running this deployment script."
    }
}

function Invoke-PreflightChecks {
    Write-Host "==> Preflight checks"

    Assert-CommandAvailable "az"
    Assert-CommandAvailable "docker"

    if ([string]::IsNullOrWhiteSpace($env:DOCKER_CONFIG)) {
        $env:DOCKER_CONFIG = Join-Path $env:TEMP "axicore-docker-config"
        New-Item -ItemType Directory -Path $env:DOCKER_CONFIG -Force | Out-Null
    }

    $account = az account show --query "id" --output tsv 2>$null
    if ([string]::IsNullOrWhiteSpace($account)) {
        throw "Azure CLI is not logged in. Run 'az login' first."
    }

    docker version --format "{{.Server.Version}}" | Out-Null

    $containerAppExtension = az extension show --name containerapp --query "name" --output tsv 2>$null
    if ([string]::IsNullOrWhiteSpace($containerAppExtension)) {
        throw "Azure Container Apps CLI extension is missing. Run 'az extension add --name containerapp --upgrade'."
    }
}

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Action
    )

    Write-Host "==> $Name"
    & $Action
}

function Get-PostgresConnectionString {
    param([string]$Database)

    return "Host=$PostgresServerName.postgres.database.azure.com;Port=5432;Database=$Database;Username=$PostgresAdminUser;Password=$PostgresAdminPassword;Ssl Mode=Require;Trust Server Certificate=true"
}

function Get-ContainerAppUrl {
    param([string]$Name)

    $fqdn = az containerapp show `
        --resource-group $ResourceGroup `
        --name $Name `
        --query "properties.configuration.ingress.fqdn" `
        --output tsv

    return "https://$fqdn"
}

Invoke-PreflightChecks

Invoke-Step "Create resource group" {
    az group create `
        --name $ResourceGroup `
        --location $Location `
        --output table
}

Invoke-Step "Create Azure Container Registry" {
    az acr create `
        --resource-group $ResourceGroup `
        --name $AcrName `
        --sku Standard `
        --admin-enabled true `
        --output table
}

$acrLoginServer = az acr show `
    --resource-group $ResourceGroup `
    --name $AcrName `
    --query "loginServer" `
    --output tsv

$acrUsername = az acr credential show `
    --name $AcrName `
    --query "username" `
    --output tsv

$acrPassword = az acr credential show `
    --name $AcrName `
    --query "passwords[0].value" `
    --output tsv

Invoke-Step "Login to Azure Container Registry" {
    $acrPassword | docker login $acrLoginServer --username $acrUsername --password-stdin
}

Invoke-Step "Build and push container images" {
    $images = @(
        @{ Name = "axiplus-api"; Dockerfile = "AxiPlus/AxiPlus.API/Dockerfile" },
        @{ Name = "axiplus-web"; Dockerfile = "AxiPlus/AxiPlus.Web/Dockerfile" },
        @{ Name = "axiforge-api"; Dockerfile = "AxiForge/AxiForge.API/Dockerfile" },
        @{ Name = "axiforge-web"; Dockerfile = "AxiForge/AxiForge.Web/Dockerfile" },
        @{ Name = "axihire-api"; Dockerfile = "AxiHire/AxiHire.API/Dockerfile" },
        @{ Name = "axihire-web"; Dockerfile = "AxiHire/AxiHire.Web/Dockerfile" }
    )

    foreach ($image in $images) {
        $tag = "$acrLoginServer/$($image.Name):$ImageTag"
        docker build -f $image.Dockerfile -t $tag .
        docker push $tag
    }
}

Invoke-Step "Create PostgreSQL Flexible Server" {
    az postgres flexible-server create `
        --resource-group $ResourceGroup `
        --name $PostgresServerName `
        --location $Location `
        --admin-user $PostgresAdminUser `
        --admin-password $PostgresAdminPassword `
        --tier Burstable `
        --sku-name Standard_B1ms `
        --storage-size 32 `
        --version 16 `
        --public-access 0.0.0.0 `
        --output table
}

Invoke-Step "Create product databases" {
    foreach ($database in @("AxiCoreDb", "AxiPlusDb", "AxiForgeDb", "AxiHireDb")) {
        az postgres flexible-server db create `
            --resource-group $ResourceGroup `
            --server-name $PostgresServerName `
            --database-name $database `
            --output table
    }
}

Invoke-Step "Create Container Apps environment" {
    az containerapp env create `
        --resource-group $ResourceGroup `
        --name $ContainerAppsEnvironment `
        --location $Location `
        --output table
}

$axiCoreDb = Get-PostgresConnectionString "AxiCoreDb"
$axiPlusDb = Get-PostgresConnectionString "AxiPlusDb"
$axiForgeDb = Get-PostgresConnectionString "AxiForgeDb"
$axiHireDb = Get-PostgresConnectionString "AxiHireDb"
$smtpEnableSslValue = $SmtpEnableSsl.ToString().ToLowerInvariant()

Invoke-Step "Deploy API container apps" {
    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axiplus-api `
        --image "$acrLoginServer/axiplus-api:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ConnectionStrings__DefaultConnection="$axiPlusDb" ConnectionStrings__AxiCoreDb="$axiCoreDb" ConnectionStrings__AxiForgeDb="$axiForgeDb" ConnectionStrings__AxiHireDb="$axiHireDb" Jwt__Key="$JwtKey" SignedTokens__SigningKey="$SignedTokenKey" SeedData__Mode=Demo EmailDelivery__Mode="$EmailDeliveryMode" EmailDelivery__FromEmail="$EmailFromEmail" EmailDelivery__Smtp__Host="$SmtpHost" EmailDelivery__Smtp__Port="$SmtpPort" EmailDelivery__Smtp__Username="$SmtpUsername" EmailDelivery__Smtp__Password="$SmtpPassword" EmailDelivery__Smtp__EnableSsl="$smtpEnableSslValue" `
        --output table

    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axiforge-api `
        --image "$acrLoginServer/axiforge-api:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ConnectionStrings__AxiCoreDb="$axiCoreDb" ConnectionStrings__AxiForgeDb="$axiForgeDb" Jwt__Key="$JwtKey" SignedTokens__SigningKey="$SignedTokenKey" Judge0__Enabled=false EmailDelivery__Mode="$EmailDeliveryMode" EmailDelivery__FromEmail="$EmailFromEmail" EmailDelivery__Smtp__Host="$SmtpHost" EmailDelivery__Smtp__Port="$SmtpPort" EmailDelivery__Smtp__Username="$SmtpUsername" EmailDelivery__Smtp__Password="$SmtpPassword" EmailDelivery__Smtp__EnableSsl="$smtpEnableSslValue" `
        --output table

    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axihire-api `
        --image "$acrLoginServer/axihire-api:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ConnectionStrings__AxiCoreDb="$axiCoreDb" ConnectionStrings__AxiHireDb="$axiHireDb" ConnectionStrings__DefaultConnection="$axiPlusDb" ConnectionStrings__AxiForgeDb="$axiForgeDb" `
        --output table
}

$axiPlusApiUrl = Get-ContainerAppUrl "axiplus-api"
$axiForgeApiUrl = Get-ContainerAppUrl "axiforge-api"
$axiHireApiUrl = Get-ContainerAppUrl "axihire-api"

Invoke-Step "Deploy web container apps" {
    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axiplus-web `
        --image "$acrLoginServer/axiplus-web:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ApiSettings__BaseUrl="$axiPlusApiUrl" `
        --output table

    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axiforge-web `
        --image "$acrLoginServer/axiforge-web:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ApiSettings__BaseUrl="$axiForgeApiUrl" `
        --output table

    az containerapp create `
        --resource-group $ResourceGroup `
        --environment $ContainerAppsEnvironment `
        --name axihire-web `
        --image "$acrLoginServer/axihire-web:$ImageTag" `
        --target-port 8080 `
        --ingress external `
        --min-replicas 0 `
        --max-replicas 1 `
        --registry-server $acrLoginServer `
        --registry-username $acrUsername `
        --registry-password $acrPassword `
        --env-vars ASPNETCORE_ENVIRONMENT=Production ApiSettings__BaseUrl="$axiHireApiUrl" `
        --output table
}

$axiPlusWebUrl = Get-ContainerAppUrl "axiplus-web"
$axiForgeWebUrl = Get-ContainerAppUrl "axiforge-web"
$axiHireWebUrl = Get-ContainerAppUrl "axihire-web"

Invoke-Step "Wire hosted origins and cross-product URLs" {
    az containerapp update `
        --resource-group $ResourceGroup `
        --name axiplus-api `
        --set-env-vars Cors__AllowedOrigins__0="$axiPlusWebUrl" Integrations__AxiForge__BaseUrl="$axiForgeWebUrl" `
        --output table

    az containerapp update `
        --resource-group $ResourceGroup `
        --name axiforge-api `
        --set-env-vars Cors__AllowedOrigins__0="$axiForgeWebUrl" EmailDelivery__AppBaseUrl="$axiForgeWebUrl" `
        --output table

    az containerapp update `
        --resource-group $ResourceGroup `
        --name axihire-api `
        --set-env-vars Cors__AllowedOrigins__0="$axiHireWebUrl" `
        --output table
}

Write-Host ""
Write-Host "Azure deployment created:"
Write-Host "AxiPlus Web:  $axiPlusWebUrl"
Write-Host "AxiPlus API:  $axiPlusApiUrl/api/health"
Write-Host "AxiForge Web: $axiForgeWebUrl"
Write-Host "AxiForge API: $axiForgeApiUrl/api/health"
Write-Host "AxiHire Web:  $axiHireWebUrl"
Write-Host "AxiHire API:  $axiHireApiUrl/api/health"

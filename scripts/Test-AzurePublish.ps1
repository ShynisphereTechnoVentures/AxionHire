param(
    [string]$Configuration = "Release",
    [string]$OutputRoot = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $env:TEMP "axicore-azure-publish-check"
}

$projects = @(
    "AxiPlus/AxiPlus.API/AxiPlus.API.csproj",
    "AxiPlus/AxiPlus.Web/AxiPlus.Web.csproj",
    "AxiForge/AxiForge.API/AxiForge.API.csproj",
    "AxiForge/AxiForge.Web/AxiForge.Web.csproj",
    "AxiHire/AxiHire.API/AxiHire.API.csproj",
    "AxiHire/AxiHire.Web/AxiHire.Web.csproj"
)

Write-Host "Azure publish verification output: $OutputRoot"

foreach ($project in $projects) {
    $projectName = [System.IO.Path]::GetFileNameWithoutExtension($project)
    $projectOutput = Join-Path $OutputRoot $projectName

    Write-Host "Publishing $project"
    dotnet publish $project `
        --configuration $Configuration `
        --no-restore `
        --output $projectOutput `
        /p:UseAppHost=false
}

Write-Host "Azure publish verification complete."

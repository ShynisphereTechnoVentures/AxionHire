param(
    [Parameter(Mandatory)] [string]$Container,
    [Parameter(Mandatory)] [string]$SourceDatabase,
    [Parameter(Mandatory)] [string]$RestoreDatabase,
    [string]$DatabaseUser = "postgres"
)

$ErrorActionPreference = "Stop"
if (-not $RestoreDatabase.StartsWith("axicore_restore_", [StringComparison]::OrdinalIgnoreCase)) {
    throw "RestoreDatabase must start with 'axicore_restore_' to prevent accidental overwrite."
}

$dump = "/tmp/$SourceDatabase-$([Guid]::NewGuid().ToString('N')).dump"
docker exec $Container pg_dump -U $DatabaseUser -Fc -d $SourceDatabase -f $dump
docker exec $Container psql -U $DatabaseUser -d postgres -v ON_ERROR_STOP=1 -c "CREATE DATABASE `"$RestoreDatabase`";"
docker exec $Container pg_restore -U $DatabaseUser -d $RestoreDatabase $dump

$query = "SELECT count(*) FROM pg_tables WHERE schemaname='public'"
$sourceTables = docker exec $Container psql -U $DatabaseUser -d $SourceDatabase -Atc $query
$restoreTables = docker exec $Container psql -U $DatabaseUser -d $RestoreDatabase -Atc $query
if ($sourceTables -ne $restoreTables) {
    throw "Backup validation failed: source has $sourceTables public tables; restore has $restoreTables."
}

Write-Host "PASS backup/restore: $SourceDatabase -> $RestoreDatabase ($sourceTables public tables)"

# Creates the local development secrets that are still missing (existing values are kept):
#   TokenOptions:SecurityKey  - random JWT signing key
#   AdminSeed:Email           - first admin account email (admin@ems.test)
#   AdminSeed:Password        - random first admin password
# Values are never printed. Read them later with: dotnet user-secrets list --project .\EnergyManagementApi
$project = Join-Path $PSScriptRoot "..\EnergyManagementApi"

$existing = @{}
dotnet user-secrets list --project $project | ForEach-Object {
    if ($_ -match '^(.+?) = ') { $existing[$Matches[1]] = $true }
}

function New-RandomString([int]$byteCount) {
    $bytes = New-Object byte[] $byteCount
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($bytes)
    $rng.Dispose()
    return ([Convert]::ToBase64String($bytes) -replace '[+/=]', 'x')
}

function Set-SecretIfMissing([string]$key, [string]$value) {
    if ($existing.ContainsKey($key)) {
        Write-Host "kept:    $key"
        return
    }
    dotnet user-secrets set $key $value --project $project | Out-Null
    Write-Host "created: $key"
}

Set-SecretIfMissing "TokenOptions:SecurityKey" (New-RandomString 48)
Set-SecretIfMissing "AdminSeed:Email" "admin@ems.test"
Set-SecretIfMissing "AdminSeed:Password" ("Adm1n-" + (New-RandomString 12))

if (-not $existing.ContainsKey("Settings:ConnectionString")) {
    Write-Host "missing: Settings:ConnectionString (run .\tools\set-connection-string.ps1)" -ForegroundColor Yellow
}

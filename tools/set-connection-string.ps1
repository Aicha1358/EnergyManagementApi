# Stores the local MySQL connection string in user-secrets (never in appsettings.json).
# Usage: & .\tools\set-connection-string.ps1
param(
    [string]$Server = "localhost",
    [int]$Port = 3306,
    [string]$Database = "energy_management",
    [string]$User = "root"
)

$project = Join-Path $PSScriptRoot "..\EnergyManagementApi"
$secure = Read-Host "MySQL password for '$User'@$Server" -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

$connectionString = "Server=$Server;Port=$Port;Database=$Database;User=$User;Password=$password;"
dotnet user-secrets set "Settings:ConnectionString" $connectionString --project $project | Out-Null
if ($LASTEXITCODE -eq 0) {
    Write-Host "Settings:ConnectionString saved to user-secrets." -ForegroundColor Green
}
else {
    Write-Host "Saving the connection string failed." -ForegroundColor Red
}

# Shows where user-secrets are stored and which keys are set (values are never printed).
$project = Join-Path $PSScriptRoot "..\EnergyManagementApi"
Write-Host "APPDATA: $env:APPDATA"
Get-ChildItem (Join-Path $env:APPDATA "Microsoft\UserSecrets") -ErrorAction SilentlyContinue |
    ForEach-Object { Write-Host "store: $($_.Name)  modified: $($_.LastWriteTime)" }
dotnet user-secrets list --project $project | ForEach-Object {
    if ($_ -match '^(.+?) = ') { Write-Host "key: $($Matches[1])" } else { Write-Host $_ }
}

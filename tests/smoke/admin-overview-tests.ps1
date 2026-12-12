# Smoke tests for the admin system overview. Run it in a terminal tab (it reads the AdminSeed user-secrets).
# Needs the API running on http://localhost:5196 and the AdminSeed secrets (see tools/init-dev-secrets.ps1).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\admin-overview-tests.ps1
$ErrorActionPreference = 'Stop'
$api = "http://localhost:5196/api"
$stamp = Get-Date -Format "HHmmss"
$script:pass = 0; $script:fail = 0

# Admin credentials come from user-secrets and are never printed.
$project = Join-Path $PSScriptRoot "..\..\EnergyManagementApi"
$secrets = dotnet user-secrets list --project $project
$adminEmail = (($secrets | Where-Object { $_ -like 'AdminSeed:Email = *' }) -replace '^AdminSeed:Email = ', '')
$adminPassword = (($secrets | Where-Object { $_ -like 'AdminSeed:Password = *' }) -replace '^AdminSeed:Password = ', '')
function Invoke-Api($method, $path, $body = $null, $token = $null) {
    $headers = @{}
    if ($token) { $headers["Authorization"] = "Bearer $token" }
    $params = @{ Method = $method; Uri = "$api/$path"; Headers = $headers; ContentType = "application/json"; UseBasicParsing = $true }
    if ($null -ne $body) { $params["Body"] = [Text.Encoding]::UTF8.GetBytes(($body | ConvertTo-Json -Depth 5)) }
    try {
        $r = Invoke-WebRequest @params
        $content = [Text.Encoding]::UTF8.GetString($r.RawContentStream.ToArray())
        $data = if ($content) { $content | ConvertFrom-Json } else { $null }
        return [pscustomobject]@{ Status = [int]$r.StatusCode; Data = $data; Raw = $content }
    } catch [System.Net.WebException] {
        $resp = $_.Exception.Response
        $content = (New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd()
        return [pscustomobject]@{ Status = [int]$resp.StatusCode; Data = $null; Raw = $content }
    }
}
function Check($name, $condition, $detail = "") {
    if ($condition) { $script:pass++; Write-Host "[PASS] $name" }
    else { $script:fail++; Write-Host "[FAIL] $name  $detail" -ForegroundColor Red }
}
function Expect($name, $expected, $result) {
    $snippet = if ($result.Raw -and $result.Raw.Length -gt 200) { $result.Raw.Substring(0, 200) } else { $result.Raw }
    Check "$name -> $($result.Status)" ($result.Status -eq $expected) "(expected $expected) $snippet"
    return $result
}

$admin = (Invoke-Api POST "Auth/Login" @{ email = $adminEmail; password = $adminPassword }).Data.accessToken
$o = (Expect "Admin opens the system overview" 200 (Invoke-Api GET "Overview/System" $null $admin)).Data
Write-Host ("  {0} users ({1} active), {2} houses, {3} appliances, {4} simulations, {5} readings, {6} kWh" -f $o.userCount, $o.activeUserCount, $o.houseCount, $o.applianceCount, $o.simulationCount, $o.readingCount, $o.simulatedKwh)
Write-Host ("  roles: {0}; top cities: {1}" -f (($o.usersByRole | ForEach-Object { "$($_.name) $($_.count)" }) -join ", "), (($o.housesByCity | ForEach-Object { "$($_.name) $($_.count)" }) -join ", "))
Check "  users by role add up" ((($o.usersByRole | Measure-Object -Property count -Sum).Sum) -eq $o.userCount -and $o.activeUserCount -le $o.userCount)
Check "  completed + failed <= all simulations" ($o.completedSimulationCount + $o.failedSimulationCount -le $o.simulationCount)
Check "  at most 5 recent users and simulations, newest first" (@($o.recentUsers).Count -le 5 -and @($o.recentSimulations).Count -le 5 -and ([datetime]$o.recentUsers[0].createdAt -ge [datetime]$o.recentUsers[-1].createdAt))
Check "  at most 5 cities" (@($o.housesByCity).Count -le 5)
$pub = (Invoke-Api GET "Overview/Home").Data
Check "  same figures as the public page" ($pub.houseCount -eq $o.houseCount -and $pub.applianceCount -eq $o.applianceCount -and $pub.simulationCount -eq $o.completedSimulationCount)

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

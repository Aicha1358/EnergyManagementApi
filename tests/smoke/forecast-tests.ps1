# Smoke tests for the 7-day consumption forecast (feature 13).
# Needs the API running on http://localhost:5196 (and internet for Open-Meteo; without it seasonal temperatures are used).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\forecast-tests.ps1
$ErrorActionPreference = 'Stop'
$api = "http://localhost:5196/api"
$stamp = Get-Date -Format "HHmmss"
$script:pass = 0; $script:fail = 0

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
        $reader = New-Object IO.StreamReader($resp.GetResponseStream())
        $content = $reader.ReadToEnd()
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

function New-Owner($label) {
    $r = Invoke-Api POST "Auth/Register" @{ fullName = "Owner $label"; email = "owner$label.$stamp@ems.test"; password = "Test1234-$stamp" }
    if ($r.Status -ne 200) { throw "Could not register owner $label : $($r.Raw)" }
    return $r.Data.accessToken
}


function Near($x, $y, $tolerance = 0.05) { [math]::Abs([double]$x - [double]$y) -le $tolerance }

Write-Host "--- Setup ---"
$a = New-Owner "fcA"
$b = New-Owner "fcB"
$h = (Invoke-Api POST "House" @{ houseName = "Forecast Ev"; city = "Ankara"; areaM2 = 90; residentCount = 2; houseType = "Apartment"; heatingType = "ElectricHeater"; tariffId = 2 } $a).Data.houseId
$room = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Living"; roomType = "LivingRoom"; posX = 0; posY = 0; width = 60; height = 50 } $a).Data.roomId
function Add-Device($template, $name, $type) {
    $outlet = (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "$name outlet"; outletType = $type } $a).Data.outletId
    $null = Invoke-Api POST "Device" @{ houseId = $h; templateId = $template; deviceName = $name; outletId = $outlet } $a
}
Add-Device 1 "Fridge" "FixedAppliance"
Add-Device 12 "Heater" "Free"
Add-Device 15 "TV" "Free"
Expect "Forecast before any simulation" 404 (Invoke-Api GET "Forecast/$h" $null $a) | Out-Null
$sim = (Expect "Run Normal 2025-12-01 .. 2026-02-28 (electric heating)" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2025-12-01"; endDate = "2026-02-28"; scenario = "Normal" } $a)).Data

Write-Host "`n--- 10 days of data: moving average ---"
$f = (Expect "Forecast as of 2025-12-10" 200 (Invoke-Api GET "Forecast/$($h)?asOf=2025-12-10" $null $a)).Data
Check "  method MovingAverage, 10 training days, no line" ($f.method -eq "MovingAverage" -and $f.trainingDays -eq 10 -and $null -eq $f.slope)
Check "  7 days from 2025-12-11 to 2025-12-17" (@($f.days).Count -eq 7 -and $f.days[0].date -eq "2025-12-11" -and $f.days[6].date -eq "2025-12-17")
$week = (Invoke-Api GET "Dashboard/$($h)?asOf=2025-12-10" $null $a).Data.week
$avg = ($week | Measure-Object -Property totalKwh -Average).Average
Check "  every day = average of the last 7 days" (@($f.days | Where-Object { -not (Near $_.predictedKwh $avg 0.01) }).Count -eq 0) "avg $avg, first $($f.days[0].predictedKwh)"
Check "  tested on the 3 days that have 7 earlier days" ($f.mapeDays -eq 3 -and $null -ne $f.mapePercent)
Check "  nothing tracked yet" (@($f.tracked).Count -eq 0)
$again = (Invoke-Api GET "Forecast/$($h)?asOf=2025-12-10" $null $a).Data
Check "  same request, same forecast" ((($again.days | ForEach-Object predictedKwh) -join ",") -eq (($f.days | ForEach-Object predictedKwh) -join ","))

Write-Host "`n--- Ten days later: saved forecasts meet actual use ---"
$g = (Expect "Forecast as of 2025-12-20" 200 (Invoke-Api GET "Forecast/$($h)?asOf=2025-12-20" $null $a)).Data
Check "  method LinearRegression with 20 days" ($g.method -eq "LinearRegression" -and $g.trainingDays -eq 20)
Check "  the 7 forecasts of 2025-12-11..17 are tracked" (@($g.tracked).Count -eq 7 -and $g.tracked[0].date -eq "2025-12-11")
Check "  tracked predictions are the ones made on 2025-12-10 (stored to 2 decimals)" (Near $g.tracked[0].predictedKwh $f.days[0].predictedKwh 0.006)
$dec = (Invoke-Api GET "Dashboard/$($h)?asOf=2025-12-17" $null $a).Data.week
Check "  actual values = simulated use of those days" (@(0..6 | Where-Object { -not (Near $g.tracked[$_].actualKwh $dec[$_].totalKwh 0.002) }).Count -eq 0)
Check "  tracked accuracy given" ($null -ne $g.trackedMapePercent)
foreach ($t in $g.tracked) { Write-Host ("  {0}  predicted {1,7}  actual {2,7}  error {3}%" -f $t.date, $t.predictedKwh, $t.actualKwh, $t.errorPercent) }

Write-Host "`n--- 60 days of data: regression on temperature ---"
$r = (Expect "Forecast as of 2026-01-31" 200 (Invoke-Api GET "Forecast/$($h)?asOf=2026-01-31" $null $a)).Data
Write-Host ("  kWh = {0} + ({1}) x temperature; MAPE {2}% over {3} days" -f $r.intercept, $r.slope, $r.mapePercent, $r.mapeDays)
foreach ($x in $r.days) { Write-Host ("  {0}  {1,5} C ({2})  {3,7} kWh  {4,7} TL" -f $x.date, $x.temperatureC, $x.temperatureSource, $x.predictedKwh, $x.predictedCostTl) }
Check "  LinearRegression with 60 training days" ($r.method -eq "LinearRegression" -and $r.trainingDays -eq 60)
Check "  colder days use more (electric heating): slope < 0" ($r.slope -lt 0)
Check "  predictions follow the line" (@($r.days | Where-Object { -not (Near $_.predictedKwh ([math]::Max([double]0, [double]($r.intercept + $r.slope * $_.temperatureC))) 0.2) }).Count -eq 0)
Check "  accuracy over 30 days, below 30% error" ($r.mapeDays -eq 30 -and $r.mapePercent -lt 30) "MAPE $($r.mapePercent)"
Check "  same TL per kWh for every day" (@($r.days | Where-Object { $_.predictedKwh -gt 0 -and -not (Near ($_.predictedCostTl / $_.predictedKwh) ($r.days[0].predictedCostTl / $r.days[0].predictedKwh) 0.01) }).Count -eq 0)
Check "  temperatures come from Open-Meteo (observed)" (@($r.days | Where-Object temperatureSource -eq "Observed").Count -eq 7) "sources: $(($r.days | ForEach-Object temperatureSource) -join ',')"

Write-Host "`n--- Access and input ---"
Expect "B cannot see A's forecast" 404 (Invoke-Api GET "Forecast/$h" $null $b) | Out-Null
Expect "Anonymous" 401 (Invoke-Api GET "Forecast/$h") | Out-Null
Expect "Date outside the simulation" 400 (Invoke-Api GET "Forecast/$($h)?asOf=2026-03-15" $null $a) | Out-Null
Expect "Default date (simulation end)" 200 (Invoke-Api GET "Forecast/$h" $null $a) | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

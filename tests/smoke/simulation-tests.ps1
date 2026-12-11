# Smoke tests for the consumption simulation (feature 9).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\simulation-tests.ps1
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



function Run-Sim($houseId, $start, $end, $scenario, $token, $unidentified = $true) {
    Invoke-Api POST "Simulation/Run" @{ houseId = $houseId; startDate = $start; endDate = $end; scenario = $scenario; includeUnidentifiedLoads = $unidentified } $token
}

Write-Host "--- Setup ---"
$a = New-Owner "simA"
$b = New-Owner "simB"
$h = (Expect "A creates house (three-rate tariff)" 200 (Invoke-Api POST "House" @{ houseName = "Sim Ev"; city = "Ankara"; areaM2 = 100; residentCount = 3; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 2 } $a)).Data.houseId
$empty = (Expect "A creates a second house without appliances" 200 (Invoke-Api POST "House" @{ houseName = "Bos Ev"; city = "Izmir"; areaM2 = 60; residentCount = 1; houseType = "Apartment"; heatingType = "AirConditioner"; tariffId = 1 } $a)).Data.houseId
$kitchen = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Kitchen"; roomType = "Kitchen"; posX = 0; posY = 0; width = 40; height = 50 } $a).Data.roomId
$living = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Living"; roomType = "LivingRoom"; posX = 40; posY = 0; width = 60; height = 50 } $a).Data.roomId
function New-Outlet($room, $name, $type) { (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = $name; outletType = $type } $a).Data.outletId }
function New-Device($template, $name, $outlet) { (Invoke-Api POST "Device" @{ houseId = $h; templateId = $template; deviceName = $name; outletId = $outlet } $a).Data.deviceId }
$null = New-Device 1 "Fridge" (New-Outlet $kitchen "Fridge outlet" "FixedAppliance")
$null = New-Device 3 "Washing machine" (New-Outlet $kitchen "Washer outlet" "FixedAppliance")
$null = New-Device 7 "Oven" (New-Outlet $kitchen "Oven outlet" "FixedAppliance")
$null = New-Device 11 "Air conditioner" (New-Outlet $living "AC outlet" "FixedAppliance")
$null = New-Device 12 "Heater" (New-Outlet $living "Heater outlet" "Free")
$null = New-Device 15 "TV" (New-Outlet $living "TV outlet" "Free")
$null = New-Device 14 "Lights" (New-Outlet $living "Lights" "LightingCircuit")
$null = New-Device 19 "Router" (New-Outlet $living "Router outlet" "Free")
$null = New-Device 9 "Kettle" $null
$null = New-Outlet $living "Spare outlet" "Free"
$r = Invoke-Api GET "Device/GetByHouse/$h" $null $a
Check "  9 appliances registered" (@($r.Data).Count -eq 9) $r.Raw

Write-Host "`n--- Validation and access ---"
Expect "End before start" 400 (Run-Sim $h "2026-01-10" "2026-01-01" "Normal" $a) | Out-Null
Expect "More than 366 days" 400 (Run-Sim $h "2025-01-01" "2026-01-02" "Normal" $a) | Out-Null
Expect "Unknown scenario" 400 (Run-Sim $h "2026-01-01" "2026-01-02" "Apocalypse" $a) | Out-Null
Expect "House without appliances or free outlets" 400 (Run-Sim $empty "2026-01-01" "2026-01-02" "Normal" $a) | Out-Null
Expect "B cannot simulate A's house" 404 (Run-Sim $h "2026-01-01" "2026-01-02" "Normal" $b) | Out-Null
Expect "Anonymous cannot simulate" 401 (Run-Sim $h "2026-01-01" "2026-01-02" "Normal" $null) | Out-Null

Write-Host "`n--- January 2026 (archive weather) ---"
$sw = [Diagnostics.Stopwatch]::StartNew()
$jan = (Expect "Run Normal, 31 days" 200 (Run-Sim $h "2026-01-01" "2026-01-31" "Normal" $a)).Data
Write-Host ("  took {0:N1} s, {1} readings, {2} kWh, {3} TL" -f $sw.Elapsed.TotalSeconds, $jan.readingCount, $jan.totalKwh, $jan.totalCostTl)
Check "  status Completed" ($jan.status -eq "Completed")
Check "  readings stored" ($jan.readingCount -gt 31 * 24)
Check "  plausible January kWh (150-600)" ($jan.totalKwh -gt 150 -and $jan.totalKwh -lt 600) "got $($jan.totalKwh)"
$daily = (Expect "Daily totals" 200 (Invoke-Api GET "Simulation/$($jan.simulationId)/Daily" $null $a)).Data
Check "  31 days" (@($daily).Count -eq 31)
$dailySum = ($daily | Measure-Object -Property totalKwh -Sum).Sum
Check "  daily totals add up to the simulation total" ([math]::Abs($dailySum - $jan.totalKwh) -lt 0.05) "sum $dailySum vs $($jan.totalKwh)"
$janSummer = (Expect "Run Summer, January" 200 (Run-Sim $h "2026-01-01" "2026-01-31" "Summer" $a)).Data
Check "  Summer in January differs from Normal (heater off, AC on)" ($janSummer.totalKwh -ne $jan.totalKwh) "normal $($jan.totalKwh) summer $($janSummer.totalKwh)"

Write-Host "`n--- July 2026: scenarios ---"
$results = @{}
foreach ($s in "Normal", "Winter", "Summer", "Holiday", "Saving") {
    $results[$s] = (Expect "Run $s, July" 200 (Run-Sim $h "2026-07-01" "2026-07-31" $s $a)).Data
    Write-Host ("  {0,-8} {1,9} kWh {2,9} TL  {3:N3} TL/kWh" -f $s, $results[$s].totalKwh, $results[$s].totalCostTl, ($results[$s].totalCostTl / $results[$s].totalKwh))
}
Check "Winter > Normal in July (heater runs)" ($results.Winter.totalKwh -gt $results.Normal.totalKwh)
Check "Holiday < 40% of Normal" ($results.Holiday.totalKwh -lt 0.4 * $results.Normal.totalKwh)
Check "Saving < Normal" ($results.Saving.totalKwh -lt $results.Normal.totalKwh)
Check "Saving pays less per kWh (laundry moved to night tariff)" (($results.Saving.totalCostTl / $results.Saving.totalKwh) -lt ($results.Normal.totalCostTl / $results.Normal.totalKwh))

Write-Host "`n--- Unidentified loads only ---"
$room = (Invoke-Api POST "Room" @{ houseId = $empty; roomName = "Room"; roomType = "Bedroom"; posX = 0; posY = 0; width = 50; height = 50 } $a).Data.roomId
$null = Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "Free 1"; outletType = "Free" } $a
$null = Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "Free 2"; outletType = "Free" } $a
$u = (Expect "House with only empty free outlets runs" 200 (Run-Sim $empty "2026-03-01" "2026-03-31" "Normal" $a)).Data
Check "  some unknown loads appear" ($u.readingCount -gt 0)
Expect "Same house without unidentified loads" 400 (Run-Sim $empty "2026-03-01" "2026-03-31" "Normal" $a $false) | Out-Null

Write-Host "`n--- Listing, reading and deleting ---"
$list = (Expect "List A's simulations" 200 (Invoke-Api GET "Simulation/GetByHouse/$h" $null $a)).Data
Check "  7 simulations, newest first" (@($list).Count -eq 7 -and $list[0].simulationId -gt $list[-1].simulationId)
Expect "B cannot list A's simulations" 404 (Invoke-Api GET "Simulation/GetByHouse/$h" $null $b) | Out-Null
Expect "B cannot read A's simulation" 404 (Invoke-Api GET "Simulation/GetById/$($jan.simulationId)" $null $b) | Out-Null
Expect "B cannot read A's daily totals" 404 (Invoke-Api GET "Simulation/$($jan.simulationId)/Daily" $null $b) | Out-Null
Expect "B cannot delete A's simulation" 404 (Invoke-Api DELETE "Simulation/$($jan.simulationId)" $null $b) | Out-Null
Expect "A deletes a simulation" 204 (Invoke-Api DELETE "Simulation/$($jan.simulationId)" $null $a) | Out-Null
Expect "Deleted simulation is gone" 404 (Invoke-Api GET "Simulation/GetById/$($jan.simulationId)" $null $a) | Out-Null

Write-Host "`n--- One full year ---"
$sw = [Diagnostics.Stopwatch]::StartNew()
$year = (Expect "Run Normal, 365 days" 200 (Run-Sim $h "2025-12-01" "2026-11-30" "Normal" $a)).Data
Write-Host ("  took {0:N1} s, {1} readings, {2} kWh, {3} TL" -f $sw.Elapsed.TotalSeconds, $year.readingCount, $year.totalKwh, $year.totalCostTl)
Check "  plausible yearly kWh (2000-5000)" ($year.totalKwh -gt 2000 -and $year.totalKwh -lt 5000) "got $($year.totalKwh)"

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

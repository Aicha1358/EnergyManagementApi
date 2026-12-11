# Smoke tests for the dashboard (feature 10) and floor plan heat map (feature 11).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\dashboard-tests.ps1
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
function Sum($items, $prop) { [double](($items | Measure-Object -Property $prop -Sum).Sum) }

Write-Host "--- Setup ---"
$a = New-Owner "dashA"
$b = New-Owner "dashB"
$h = (Invoke-Api POST "House" @{ houseName = "Dash Ev"; city = "Ankara"; areaM2 = 100; residentCount = 3; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 2 } $a).Data.houseId
$kitchen = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Kitchen"; roomType = "Kitchen"; posX = 0; posY = 0; width = 40; height = 50 } $a).Data.roomId
$living = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Living"; roomType = "LivingRoom"; posX = 40; posY = 0; width = 60; height = 50 } $a).Data.roomId
$bedroom = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Bedroom"; roomType = "Bedroom"; posX = 0; posY = 50; width = 50; height = 50 } $a).Data.roomId
function New-Outlet($room, $name, $type) { (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = $name; outletType = $type } $a).Data.outletId }
function New-Device($template, $name, $outlet) { (Invoke-Api POST "Device" @{ houseId = $h; templateId = $template; deviceName = $name; outletId = $outlet } $a).Data.deviceId }
$null = New-Device 1 "Fridge" (New-Outlet $kitchen "Fridge outlet" "FixedAppliance")
$null = New-Device 3 "Washing machine" (New-Outlet $kitchen "Washer outlet" "FixedAppliance")
$null = New-Device 7 "Oven" (New-Outlet $kitchen "Oven outlet" "FixedAppliance")
$null = New-Device 12 "Heater" (New-Outlet $living "Heater outlet" "Free")
$null = New-Device 15 "TV" (New-Outlet $living "TV outlet" "Free")
$null = New-Device 14 "Lights" (New-Outlet $living "Lights" "LightingCircuit")
$null = New-Device 19 "Router" (New-Outlet $living "Router outlet" "Free")
$null = New-Outlet $living "Spare outlet" "Free"
Write-Host "  house $h with 3 rooms (bedroom empty), 7 appliances"

Write-Host "`n--- Before any simulation ---"
Expect "Dashboard without data" 404 (Invoke-Api GET "Dashboard/$h" $null $a) | Out-Null
Expect "Heat map without data" 404 (Invoke-Api GET "HeatMap/$h" $null $a) | Out-Null

$sim1 = (Expect "Run Normal 2026-01-01 .. 2026-02-20" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-02-20"; scenario = "Normal" } $a)).Data

Write-Host "`n--- Dashboard (default: last simulated day) ---"
$d = (Expect "Get dashboard" 200 (Invoke-Api GET "Dashboard/$h" $null $a)).Data
Write-Host ("  asOf {0}, month {1} kWh / {2} TL, bill ~{3} TL, standby {4}%, today {5} kWh, week {6} kWh" -f $d.asOf, $d.monthKwh, $d.monthCostTl, $d.estimatedBillTl, $d.standbySharePercent, $d.todayKwh, $d.weekKwh)
Check "  uses the simulation just run" ($d.simulationId -eq $sim1.simulationId)
Check "  asOf = 2026-02-20, month starts 2026-02-01" ($d.asOf -eq "2026-02-20" -and $d.monthStart -eq "2026-02-01")
Check "  week has 7 days ending on asOf" (@($d.week).Count -eq 7 -and $d.week[-1].date -eq "2026-02-20")
Check "  month chart has 20 days" (@($d.monthDays).Count -eq 20)
Check "  month total = sum of month chart" (Near $d.monthKwh (Sum $d.monthDays totalKwh))
Check "  week total = sum of week chart" (Near $d.weekKwh (Sum $d.week totalKwh))
Check "  today = last day of the week chart" (Near $d.todayKwh $d.week[-1].totalKwh 0.001)
Check "  February bill is a projection (20 of 28 days)" ($d.isBillEstimated -and (Near $d.estimatedBillTl ($d.monthCostTl / 20 * 28) 0.05))
Check "  standby share between 0 and 100" ($d.standbySharePercent -gt 0 -and $d.standbySharePercent -lt 100)
Check "  two months in the history (31 + 20 days)" (@($d.months).Count -eq 2 -and $d.months[0].daysCovered -eq 31 -and $d.months[1].daysCovered -eq 20)
Check "  history total = simulation total" (Near (Sum $d.months totalKwh) $sim1.totalKwh 0.1)
Check "  February history = month card" (Near $d.months[1].totalKwh $d.monthKwh)
Check "  top appliances: at most 5, largest first" (@($d.topAppliances).Count -le 5 -and @($d.topAppliances).Count -gt 0 -and $d.topAppliances[0].totalKwh -ge $d.topAppliances[-1].totalKwh)
Write-Host ("  top: " + (($d.topAppliances | ForEach-Object { "$($_.deviceName) $($_.totalKwh) kWh ($($_.sharePercent)%)" }) -join ", "))
Check "  no goal set yet" ($null -eq $d.goal)

$j = (Expect "Dashboard as of 2026-01-31" 200 (Invoke-Api GET "Dashboard/$($h)?asOf=2026-01-31" $null $a)).Data
Check "  full January: actual bill, not estimated" (-not $j.isBillEstimated -and (Near $j.estimatedBillTl $j.monthCostTl 0.01))
Check "  January card = January history" (Near $j.monthKwh $d.months[0].totalKwh)
$e = (Expect "Dashboard as of 2026-01-03" 200 (Invoke-Api GET "Dashboard/$($h)?asOf=2026-01-03" $null $a)).Data
Check "  week cut at simulation start (3 days)" (@($e.week).Count -eq 3)
Expect "Date outside the simulation" 400 (Invoke-Api GET "Dashboard/$($h)?asOf=2026-03-01" $null $a) | Out-Null

$sim2 = (Expect "Run a second simulation (Holiday, January)" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-01-31"; scenario = "Holiday" } $a)).Data
$d2 = (Invoke-Api GET "Dashboard/$h" $null $a).Data
Check "Default now follows the newest simulation" ($d2.simulationId -eq $sim2.simulationId -and $d2.scenario -eq "Holiday")
$d1 = (Expect "Pick the first simulation explicitly" 200 (Invoke-Api GET "Dashboard/$($h)?simulationId=$($sim1.simulationId)&asOf=2026-01-31" $null $a)).Data
Check "  same figures as before" (Near $d1.monthKwh $j.monthKwh 0.001)
Check "Holiday January < Normal January" ($d2.monthKwh -lt $j.monthKwh)

Write-Host "`n--- Access ---"
Expect "B cannot see A's dashboard" 404 (Invoke-Api GET "Dashboard/$h" $null $b) | Out-Null
Expect "Anonymous cannot see dashboards" 401 (Invoke-Api GET "Dashboard/$h") | Out-Null
Expect "Unknown simulation id" 404 (Invoke-Api GET "Dashboard/$($h)?simulationId=999999" $null $a) | Out-Null
Expect "B cannot see A's heat map" 404 (Invoke-Api GET "HeatMap/$h" $null $b) | Out-Null
Expect "B cannot open A's room panel" 404 (Invoke-Api GET "HeatMap/Room/$kitchen" $null $b) | Out-Null
Expect "Unknown room" 404 (Invoke-Api GET "HeatMap/Room/999999" $null $a) | Out-Null

Write-Host "`n--- Heat map (February, first simulation) ---"
$q = "simulationId=$($sim1.simulationId)"
$m = (Expect "Get heat map" 200 (Invoke-Api GET "HeatMap/$($h)?$q" $null $a)).Data
foreach ($r in $m.rooms) { Write-Host ("  {0,-8} {1,8} kWh {2,5}%  intensity {3}  change {4}%" -f $r.roomName, $r.totalKwh, $r.sharePercent, $r.intensity, $r.changePercent) }
Check "  3 rooms with their layout" (@($m.rooms).Count -eq 3 -and ($m.rooms | Where-Object roomId -eq $living).width -eq 60)
$fd = (Invoke-Api GET "Dashboard/$($h)?$q" $null $a).Data
Check "  total = February dashboard total" (Near $m.totalKwh $fd.monthKwh)
Check "  rooms + unassigned = total" (Near ((Sum $m.rooms totalKwh) + $m.unassignedKwh) $m.totalKwh)
Check "  empty bedroom: 0 kWh, intensity 0" ((($m.rooms | Where-Object roomId -eq $bedroom).totalKwh -eq 0) -and (($m.rooms | Where-Object roomId -eq $bedroom).intensity -eq 0))
Check "  the biggest room has intensity 1" (($m.rooms | Measure-Object -Property intensity -Maximum).Maximum -eq 1)
Check "  January exists, so changes are shown" ($m.hasPreviousMonth -and $null -ne ($m.rooms | Where-Object roomId -eq $kitchen).changePercent)
$mj = (Expect "Heat map for January" 200 (Invoke-Api GET "HeatMap/$($h)?$q&asOf=2026-01-31" $null $a)).Data
Check "  no previous month, no change" (-not $mj.hasPreviousMonth -and $null -eq ($mj.rooms | Where-Object roomId -eq $kitchen).changePercent)

Write-Host "`n--- Room panel ---"
$k = (Expect "Kitchen panel" 200 (Invoke-Api GET "HeatMap/Room/$($kitchen)?$q" $null $a)).Data
foreach ($x in $k.appliances) { Write-Host ("  {0,-16} {1,8} kWh {2,5}%  change {3}%" -f $x.deviceName, $x.totalKwh, $x.sharePercent, $x.changePercent) }
Check "  total matches the heat map" (Near $k.totalKwh ($m.rooms | Where-Object roomId -eq $kitchen).totalKwh 0.001)
Check "  3 kitchen appliances adding up to the room" (@($k.appliances).Count -eq 3 -and (Near (Sum $k.appliances totalKwh) $k.totalKwh))
Check "  previous month and change given" ($null -ne $k.previousMonthKwh -and $null -ne $k.changePercent)
Check "  recommendations list present (empty until feature 14)" ($null -ne $k.recommendations -and @($k.recommendations).Count -eq 0)
$bp = (Expect "Bedroom panel" 200 (Invoke-Api GET "HeatMap/Room/$($bedroom)?$q" $null $a)).Data
Check "  empty room: nothing listed" ($bp.totalKwh -eq 0 -and @($bp.appliances).Count -eq 0)

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

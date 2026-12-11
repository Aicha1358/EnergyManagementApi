# Smoke tests for this month vs last month (feature 12).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\comparison-tests.ps1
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
function SumDays($days, $prop, $from, $to) { [double](($days | Where-Object { $_.day -ge $from -and $_.day -le $to } | Measure-Object -Property $prop -Sum).Sum) }

Write-Host "--- Setup ---"
$a = New-Owner "cmpA"
$b = New-Owner "cmpB"
$h = (Invoke-Api POST "House" @{ houseName = "Cmp Ev"; city = "Ankara"; areaM2 = 90; residentCount = 2; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 2 } $a).Data.houseId
$room = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Living"; roomType = "LivingRoom"; posX = 0; posY = 0; width = 60; height = 50 } $a).Data.roomId
function Add-Device($template, $name, $type) {
    $outlet = (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "$name outlet"; outletType = $type } $a).Data.outletId
    $null = Invoke-Api POST "Device" @{ houseId = $h; templateId = $template; deviceName = $name; outletId = $outlet } $a
}
Add-Device 1 "Fridge" "FixedAppliance"
Add-Device 12 "Heater" "Free"
Add-Device 15 "TV" "Free"
$sim = (Expect "Run Normal 2026-01-15 .. 2026-03-10 (starts mid-month)" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-15"; endDate = "2026-03-10"; scenario = "Normal" } $a)).Data

Write-Host "`n--- March (10 days) vs February (full) ---"
$c = (Expect "Get comparison" 200 (Invoke-Api GET "Comparison/$h" $null $a)).Data
Write-Host ("  March 1-10: {0} kWh / {1} TL; February: {2} kWh / {3} TL; difference over {4} days: {5} kWh, {6} TL ({7}%)" -f $c.currentKwh, $c.currentCostTl, $c.previousKwh, $c.previousCostTl, $c.comparedDays, $c.differenceKwh, $c.differenceTl, $c.differencePercent)
Check "  as of 2026-03-10, previous month from 2026-02-01" ($c.asOf -eq "2026-03-10" -and $c.currentMonthStart -eq "2026-03-01" -and $c.previousMonthStart -eq "2026-02-01" -and $c.hasPreviousMonth)
Check "  chart has 31 rows (longer of the two months)" (@($c.days).Count -eq 31)
Check "  day 5: both months" ($null -ne $c.days[4].currentKwh -and $null -ne $c.days[4].previousKwh)
Check "  day 15: only February" ($null -eq $c.days[14].currentKwh -and $null -ne $c.days[14].previousKwh)
Check "  day 30: neither (February has 28 days)" ($null -eq $c.days[29].currentKwh -and $null -eq $c.days[29].previousKwh)
Check "  compares 10 days" ($c.comparedDays -eq 10)
Check "  difference = March 1-10 minus February 1-10" (Near $c.differenceKwh ((SumDays $c.days currentKwh 1 10) - (SumDays $c.days previousKwh 1 10)))
Check "  TL difference = March 1-10 minus February 1-10" (Near $c.differenceTl ((SumDays $c.days currentCostTl 1 10) - (SumDays $c.days previousCostTl 1 10)))
Check "  February total = whole February on the chart" (Near $c.previousKwh (SumDays $c.days previousKwh 1 31))
$d = (Invoke-Api GET "Dashboard/$h" $null $a).Data
Check "  March total = dashboard month total" (Near $c.currentKwh $d.monthKwh 0.001)
Check "  appliances with their change" (@($c.appliances).Count -eq 3 -and @($c.appliances | Where-Object { $null -eq $_.changePercent }).Count -eq 0)
foreach ($x in $c.appliances) { Write-Host ("  {0,-8} {1,8} kWh  change {2}%" -f $x.deviceName, $x.totalKwh, $x.changePercent) }

Write-Host "`n--- February vs January (January covered from the 15th) ---"
$f = (Expect "Comparison as of 2026-02-20" 200 (Invoke-Api GET "Comparison/$($h)?asOf=2026-02-20" $null $a)).Data
Check "  previous month starts where the simulation starts" ($f.previousMonthStart -eq "2026-01-15")
Check "  compares only days 15-20" ($f.comparedDays -eq 6)
Check "  February 1-14 has no January partner" ($null -eq $f.days[0].previousKwh -and $null -ne $f.days[0].currentKwh)
Check "  difference over days 15-20" (Near $f.differenceKwh ((SumDays $f.days currentKwh 15 20) - (SumDays $f.days previousKwh 15 20)))

Write-Host "`n--- First month: nothing to compare ---"
$j = (Expect "Comparison as of 2026-01-31" 200 (Invoke-Api GET "Comparison/$($h)?asOf=2026-01-31" $null $a)).Data
Check "  no previous month" (-not $j.hasPreviousMonth -and $null -eq $j.previousKwh -and $j.comparedDays -eq 0)
Check "  no difference given" ($null -eq $j.differenceKwh -and $null -eq $j.differenceTl -and $null -eq $j.differencePercent)
Check "  chart: January days 15-31 only" ((@($j.days | Where-Object { $null -ne $_.currentKwh }).Count -eq 17) -and (@($j.days | Where-Object { $null -ne $_.previousKwh }).Count -eq 0))

Write-Host "`n--- Access ---"
Expect "B cannot compare A's house" 404 (Invoke-Api GET "Comparison/$h" $null $b) | Out-Null
Expect "Anonymous" 401 (Invoke-Api GET "Comparison/$h") | Out-Null
Expect "Date outside the simulation" 400 (Invoke-Api GET "Comparison/$($h)?asOf=2026-04-01" $null $a) | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

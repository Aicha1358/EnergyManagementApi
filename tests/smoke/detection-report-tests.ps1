# Smoke tests for power-signature detection (feature 8), the PDF report (17) and the public home figures (20).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\detection-report-tests.ps1 [-PdfOut <file.pdf>]
param([string]$PdfOut)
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


function Near($x, $y, $tolerance = 0.02) { [math]::Abs([double]$x - [double]$y) -le $tolerance }
function Sum($items, $prop) { [double](($items | Measure-Object -Property $prop -Sum).Sum) }

Write-Host "--- Setup ---"
$a = New-Owner "drA"
$b = New-Owner "drB"
$h = (Invoke-Api POST "House" @{ houseName = "Rapor Evi"; city = "Izmir"; address = "Alsancak"; areaM2 = 75; residentCount = 2; houseType = "Apartment"; heatingType = "AirConditioner"; tariffId = 2 } $a).Data.houseId
$kitchen = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Kitchen"; roomType = "Kitchen"; posX = 0; posY = 0; width = 30; height = 30 } $a).Data.roomId
$living = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Living room"; roomType = "LivingRoom"; posX = 30; posY = 0; width = 40; height = 30 } $a).Data.roomId
function Add-Outlet($room, $name) { (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = $name; outletType = "Free" } $a).Data.outletId }
$fridgeOutlet = Add-Outlet $kitchen "Fridge outlet"
$fridge = (Invoke-Api POST "Device" @{ houseId = $h; templateId = 1; deviceName = "Fridge"; energyClass = "A+"; outletId = $fridgeOutlet } $a).Data.deviceId
$null = Invoke-Api POST "Device" @{ houseId = $h; templateId = 15; deviceName = "TV"; energyClass = "A"; outletId = (Add-Outlet $living "TV outlet") } $a
$spares = @(Add-Outlet $kitchen "Kitchen spare"; Add-Outlet $living "Sofa spare"; Add-Outlet $living "Window spare")
$null = Expect "Simulate January-March" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-03-31"; scenario = "Normal" } $a)
$sim = @((Invoke-Api GET "Simulation/GetByHouse/$h" $null $a).Data)[0]
$days = @((Invoke-Api GET "Simulation/$($sim.simulationId)/Daily" $null $a).Data)
$templates = @((Invoke-Api GET "Catalogue/GetTemplates" $null $a).Data)

Write-Host "`n--- Power-signature detection ---"
$d = (Expect "Unknown loads of the last 30 days" 200 (Invoke-Api GET "Detection/$h" $null $a)).Data
Check "  window 2026-03-02 .. 2026-03-31" ($d.from -eq "2026-03-02" -and $d.to -eq "2026-03-31")
Check "  only spare outlets (registered appliances are not unknown)" (@($d.outlets).Count -ge 1 -and @($d.outlets | Where-Object { $spares -notcontains $_.outletId }).Count -eq 0)
$loads = @($d.outlets | ForEach-Object { $_.loads })
foreach ($o in $d.outlets) { foreach ($l in $o.loads) {
    $best = if ($l.candidates) { "$($l.candidates[0].templateName) ($($l.candidates[0].score))" } else { "unidentified" }
    Write-Host ("  {0,-14} {1,5} W x{2,-2} {3,6} kWh  -> {4}" -f $o.outletName, $l.avgPowerW, $l.days, $l.totalKwh, $best) } }
$badRange = @($loads | Where-Object { $l = $_; @($l.candidates | Where-Object { $l.avgPowerW -lt $_.minPowerW -or $l.avgPowerW -gt $_.maxPowerW }).Count -gt 0 })
Check "  every candidate's power range contains the measured power" ($badRange.Count -eq 0)
$badScore = @($loads | Where-Object { $l = $_; @($l.candidates | Where-Object { -not (Near $_.score (1 - [math]::Abs($l.avgPowerW - $_.typicalPowerW) / $_.typicalPowerW) 0.001) }).Count -gt 0 })
Check "  score = 1 - |measured - typical| / typical" ($badScore.Count -eq 0)
$unsorted = @($loads | Where-Object { $s = @($_.candidates | ForEach-Object { $_.score }); ($s -join ",") -ne ((@($s | Sort-Object -Descending)) -join ",") })
Check "  best candidate first, at most 3" ($unsorted.Count -eq 0 -and @($loads | Where-Object { @($_.candidates).Count -gt 3 }).Count -eq 0)
Check "  unidentified exactly when no catalogue model matches" (@($loads | Where-Object { $_.isUnidentified -ne (@($_.candidates).Count -eq 0) }).Count -eq 0)
$janD = (Invoke-Api GET "Detection/$h`?asOf=2026-01-31" $null $a).Data
Check "  any date can be analysed (asOf=2026-01-31 -> from 2026-01-02)" ($janD.from -eq "2026-01-02")

$target = @($d.outlets | Where-Object { @($_.loads | Where-Object { -not $_.isUnidentified }).Count -gt 0 })[0]
$load = @($target.loads | Where-Object { -not $_.isUnidentified })[0]
$cand = $load.candidates[0]
$dev = (Expect "Confirm '$($cand.templateName)' on $($target.outletName)" 200 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $target.outletId; templateId = $cand.templateId } $a)).Data
Check "  appliance created from the model and plugged into the outlet" ($dev.templateId -eq $cand.templateId -and $dev.deviceName -eq $cand.templateName -and $dev.currentOutletId -eq $target.outletId)
$after = (Invoke-Api GET "Detection/$h" $null $a).Data
Check "  outlet now shows the registered appliance" (@($after.outlets | Where-Object { $_.outletId -eq $target.outletId })[0].currentDeviceName -eq $cand.templateName)
Expect "Confirm again on the occupied outlet" 409 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $target.outletId; templateId = $cand.templateId } $a) | Out-Null

$other = @($d.outlets | Where-Object { $_.outletId -ne $target.outletId })
if ($other.Count -gt 0) {
    $dryer = (Invoke-Api POST "Device" @{ houseId = $h; templateId = 21; deviceName = "My hair dryer" } $a).Data.deviceId
    $moved = (Expect "Confirm an existing appliance on $($other[0].outletName)" 200 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $other[0].outletId; deviceId = $dryer } $a)).Data
    Check "  existing appliance plugged in, no new one" ($moved.deviceId -eq $dryer -and $moved.currentOutletId -eq $other[0].outletId)
}
Expect "Outlet without unknown loads" 400 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $fridgeOutlet; templateId = 1 } $a) | Out-Null
Expect "Both a model and an appliance" 400 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $spares[0]; templateId = 1; deviceId = $fridge } $a) | Out-Null
Expect "Neither" 400 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $spares[0] } $a) | Out-Null
Expect "B cannot see A's detections" 404 (Invoke-Api GET "Detection/$h" $null $b) | Out-Null
Expect "B cannot confirm on A's house" 404 (Invoke-Api POST "Detection/Confirm/$h" @{ outletId = $spares[0]; templateId = 1 } $b) | Out-Null

Write-Host "`n--- Report ---"
$null = Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-02-01"; targetKwh = 150 } $a
$null = Invoke-Api POST "Recommendation/Generate/$h" $null $a
$r = (Expect "Report for the latest month (default)" 200 (Invoke-Api GET "Report/$h" $null $a)).Data
Write-Host ("  {0} .. {1}: {2} kWh, {3} TL, {4} rooms, {5} appliances, {6} recommendations" -f $r.from, $r.to, $r.totalKwh, $r.totalCostTl, @($r.rooms).Count, @($r.appliances).Count, @($r.recommendations).Count)
$marDays = @($days | Where-Object { $_.date -like "2026-03-*" })
Check "  March 1-31, house details filled" ($r.from -eq "2026-03-01" -and $r.to -eq "2026-03-31" -and $r.days -eq 31 -and $r.houseName -eq "Rapor Evi" -and $r.tariffName -eq "Three-rate" -and $r.ownerName -eq "Owner drA")
Check "  total = daily totals of March" ((Near $r.totalKwh (Sum $marDays "totalKwh") 0.05) -and (Near $r.totalCostTl (Sum $marDays "totalCostTl") 0.05)) "report $($r.totalKwh), daily $(Sum $marDays 'totalKwh')"
Check "  rooms and appliances add up to the total" ((Near (Sum $r.rooms "totalKwh") $r.totalKwh 0.05) -and (Near (Sum $r.appliances "totalKwh") $r.totalKwh 0.05) -and (Near (Sum $r.appliances "costTl") $r.totalCostTl 0.05))
Check "  unknown loads listed as 'Unidentified loads'" (@($r.rooms | Where-Object { $_.roomName -eq "Unidentified loads" }).Count -le 1 -and @($r.appliances | Where-Object { $_.deviceName -eq "Fridge" -and $_.roomName -eq "Kitchen" -and $_.energyClass -eq "A+" }).Count -eq 1)
Check "  daily average = total / days" (Near $r.dailyAverageKwh ($r.totalKwh / 31) 0.002)
$q = (Expect "Report for 1-28 February" 200 (Invoke-Api GET "Report/$h`?from=2026-02-01&asOf=2026-02-28" $null $a)).Data
Check "  one month row with its goal" (@($q.months).Count -eq 1 -and $q.months[0].goalKwh -eq 150 -and $q.months[0].days -eq 28 -and (Near $q.totalKwh (Sum @($days | Where-Object { $_.date -like "2026-02-*" }) "totalKwh") 0.05))
$all = (Expect "Report for the whole simulation" 200 (Invoke-Api GET "Report/$h`?from=2026-01-01" $null $a)).Data
Check "  three month rows summing to the total" (@($all.months).Count -eq 3 -and (Near (Sum $all.months "totalKwh") $all.totalKwh 0.05))
Expect "Start before the simulation" 400 (Invoke-Api GET "Report/$h`?from=2025-12-01" $null $a) | Out-Null
Expect "Start after the end date" 400 (Invoke-Api GET "Report/$h`?from=2026-03-10&asOf=2026-03-05" $null $a) | Out-Null

$pdf = Invoke-WebRequest -Uri "$api/Report/$h/Pdf?from=2026-01-01" -Headers @{ Authorization = "Bearer $a" } -UseBasicParsing
$bytes = $pdf.RawContentStream.ToArray()
Check "PDF download -> $($pdf.StatusCode), $([math]::Round($bytes.Length / 1KB)) KB" ($pdf.StatusCode -eq 200 -and $pdf.Headers["Content-Type"] -eq "application/pdf" -and [Text.Encoding]::ASCII.GetString($bytes, 0, 4) -eq "%PDF")
Check "  file name energy-report-rapor-evi-20260101-20260331.pdf" ($pdf.Headers["Content-Disposition"] -like "*energy-report-rapor-evi-20260101-20260331.pdf*") $pdf.Headers["Content-Disposition"]
if ($PdfOut) { [IO.File]::WriteAllBytes($PdfOut, $bytes) }
Expect "B cannot get A's report" 404 (Invoke-Api GET "Report/$h" $null $b) | Out-Null
Expect "Anonymous report" 401 (Invoke-Api GET "Report/$h/Pdf") | Out-Null

Write-Host "`n--- Public home page figures ---"
$s = (Expect "Home figures without signing in" 200 (Invoke-Api GET "Overview/Home")).Data
Write-Host ("  {0} houses in {1} cities, {2} appliances, {3} simulations, {4} kWh simulated" -f $s.houseCount, $s.cityCount, $s.applianceCount, $s.simulationCount, $s.simulatedKwh)
Check "  counts include this test's data" ($s.houseCount -ge 2 -and $s.cityCount -ge 1 -and $s.applianceCount -ge 4 -and $s.catalogueModelCount -eq $templates.Count -and $s.simulatedKwh -ge $all.totalKwh)
Check "  no personal data" (-not ($s.PSObject.Properties.Name | Where-Object { $_ -match "email|name|user" }))
Expect "Homeowner cannot open the admin overview" 403 (Invoke-Api GET "Overview/System" $null $a) | Out-Null
Expect "Anonymous admin overview" 401 (Invoke-Api GET "Overview/System") | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

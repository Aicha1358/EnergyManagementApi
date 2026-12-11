# Smoke tests for saving recommendations (feature 14).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\recommendation-tests.ps1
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


function Find-Rec($list, $type, $deviceId) { , @($list.items | Where-Object { $_.recType -eq $type -and $_.deviceId -eq $deviceId }) }

Write-Host "--- Setup ---"
$a = New-Owner "recA"
$b = New-Owner "recB"
function New-House($name, $tariff) { (Invoke-Api POST "House" @{ houseName = $name; city = "Ankara"; areaM2 = 90; residentCount = 3; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = $tariff } $a).Data.houseId }
function New-Room($house) { (Invoke-Api POST "Room" @{ houseId = $house; roomName = "Room"; roomType = "LivingRoom"; posX = 0; posY = 0; width = 60; height = 50 } $a).Data.roomId }
function Add-Device($house, $room, $template, $name, $class) {
    $outlet = (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "$name outlet"; outletType = "Free" } $a).Data.outletId
    (Invoke-Api POST "Device" @{ houseId = $house; templateId = $template; deviceName = $name; energyClass = $class; outletId = $outlet } $a).Data.deviceId
}
$h = New-House "Rec Ev" 2
$kitchen = New-Room $h
$washer = Add-Device $h $kitchen 3 "Washing machine" "C"
$dish = Add-Device $h $kitchen 6 "Dishwasher" "A+++"
$fridge = Add-Device $h $kitchen 1 "Fridge" "D"
$study = New-Room $h
$pc = Add-Device $h $study 17 "Desktop computer" $null
$tv = Add-Device $h $study 15 "TV" $null
$router = Add-Device $h $study 19 "Router" $null
Write-Host "  three-rate house: washer (C), dishwasher (A+++), fridge (D), PC, TV, router"
Expect "Generate before any simulation" 404 (Invoke-Api POST "Recommendation/Generate/$h" $null $a) | Out-Null
$null = Expect "Simulate January 2026" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-01-31"; scenario = "Normal" } $a)

Write-Host "`n--- Generate ---"
$r = (Expect "Generate recommendations" 200 (Invoke-Api POST "Recommendation/Generate/$h" $null $a)).Data
foreach ($x in $r.items) { Write-Host ("  {0,-20} {1,-17} {2,6} kWh {3,7} TL  {4}" -f $x.recType, $x.deviceName, $x.estSavingKwh, $x.estSavingTl, $x.message) }
Write-Host ("  pending saving: {0} kWh, {1} TL a month" -f $r.pendingSavingKwh, $r.pendingSavingTl)
Check "Time shifting: washing machine and dishwasher" ((Find-Rec $r "TimeShifting" $washer).Count -eq 1 -and (Find-Rec $r "TimeShifting" $dish).Count -eq 1)
Check "  time shifting saves money, not energy" (@($r.items | Where-Object { $_.recType -eq "TimeShifting" -and ($_.estSavingKwh -ne 0 -or $_.estSavingTl -le 0) }).Count -eq 0)
Check "  message names peak and night hours" ((Find-Rec $r "TimeShifting" $washer)[0].message -like "*17:00-22:00*22:00-06:00*")
Check "Standby: desktop computer" ((Find-Rec $r "Standby" $pc).Count -eq 1)
Check "  not for the fridge or the router (always on)" ((Find-Rec $r "Standby" $fridge).Count -eq 0 -and (Find-Rec $r "Standby" $router).Count -eq 0)
Check "  not for the TV (under 1 kWh a month)" ((Find-Rec $r "Standby" $tv).Count -eq 0)
Check "Replacement: washing machine (C) and fridge (D)" ((Find-Rec $r "ApplianceReplacement" $washer).Count -eq 1 -and (Find-Rec $r "ApplianceReplacement" $fridge).Count -eq 1)
Check "  not for the A+++ dishwasher or unknown classes" ((Find-Rec $r "ApplianceReplacement" $dish).Count -eq 0 -and (Find-Rec $r "ApplianceReplacement" $pc).Count -eq 0)
Check "  fridge D -> A+++ saves 68% of its active use" ((Find-Rec $r "ApplianceReplacement" $fridge)[0].message -like "*68% less*")
Check "No tariff change: shifting on the three-rate tariff beats single-rate" (@($r.items | Where-Object recType -eq "TariffChange").Count -eq 0)
Check "Pending total = sum of items" ([math]::Abs($r.pendingSavingTl - ($r.items | Measure-Object -Property estSavingTl -Sum).Sum) -lt 0.01)
Check "Largest saving first" ($r.items[0].estSavingTl -ge $r.items[-1].estSavingTl)

$again = (Expect "Generate again" 200 (Invoke-Api POST "Recommendation/Generate/$h" $null $a)).Data
Check "  no duplicates, same ids" ((($again.items | ForEach-Object recommendationId | Sort-Object) -join ",") -eq (($r.items | ForEach-Object recommendationId | Sort-Object) -join ","))

Write-Host "`n--- Applied / rejected ---"
$shiftId = (Find-Rec $r "TimeShifting" $washer)[0].recommendationId
$fridgeId = (Find-Rec $r "ApplianceReplacement" $fridge)[0].recommendationId
$x = (Expect "Reject washing machine time shift" 200 (Invoke-Api PUT "Recommendation/$shiftId/Status" @{ status = "Rejected" } $a)).Data
Check "  status Rejected" ($x.status -eq "Rejected")
$x = (Expect "Apply fridge replacement" 200 (Invoke-Api PUT "Recommendation/$fridgeId/Status" @{ status = "Applied" } $a)).Data
$g = (Expect "Generate after decisions" 200 (Invoke-Api POST "Recommendation/Generate/$h" $null $a)).Data
Check "  rejected advice stays rejected, not suggested again" ((Find-Rec $g "TimeShifting" $washer).Count -eq 1 -and (Find-Rec $g "TimeShifting" $washer)[0].status -eq "Rejected")
Check "  applied saving counted" ($g.appliedSavingTl -eq (Find-Rec $g "ApplianceReplacement" $fridge)[0].estSavingTl)
$p = (Expect "List only pending" 200 (Invoke-Api GET "Recommendation/GetByHouse/$($h)?status=Pending" $null $a)).Data
Check "  pending list has no decided items" (@($p.items | Where-Object status -ne "Pending").Count -eq 0 -and @($p.items).Count -eq @($g.items).Count - 2)
Expect "Invalid status" 400 (Invoke-Api PUT "Recommendation/$shiftId/Status" @{ status = "Maybe" } $a) | Out-Null
Expect "Back to pending" 200 (Invoke-Api PUT "Recommendation/$shiftId/Status" @{ status = "Pending" } $a) | Out-Null

Write-Host "`n--- Heat map room panel ---"
$panel = (Expect "Study room panel" 200 (Invoke-Api GET "HeatMap/Room/$study" $null $a)).Data
Check "  shows the PC standby advice" (@($panel.recommendations | Where-Object { $_.recType -eq "Standby" -and $_.deviceId -eq $pc }).Count -eq 1)

Write-Host "`n--- Advice that no longer holds is removed ---"
Expect "Unplug the desktop computer" 200 (Invoke-Api POST "Device/$pc/Unplug" $null $a) | Out-Null
$null = Expect "Simulate February" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-02-01"; endDate = "2026-02-28"; scenario = "Normal" } $a)
$n = (Expect "Generate on the new simulation" 200 (Invoke-Api POST "Recommendation/Generate/$h" $null $a)).Data
Check "  PC standby advice removed" ((Find-Rec $n "Standby" $pc).Count -eq 0)
Check "  applied fridge advice kept" ((Find-Rec $n "ApplianceReplacement" $fridge)[0].status -eq "Applied")

Write-Host "`n--- Single-rate house ---"
$s = New-House "Tek Zamanli" 1
$sr = New-Room $s
$sw = Add-Device $s $sr 3 "Washing machine" "A++"
$null = Expect "Simulate single-rate house" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $s; startDate = "2026-01-01"; endDate = "2026-01-31"; scenario = "Normal" } $a)
$sl = (Expect "Generate" 200 (Invoke-Api POST "Recommendation/Generate/$s" $null $a)).Data
foreach ($x in $sl.items) { Write-Host ("  {0,-20} {1,7} TL  {2}" -f $x.recType, $x.estSavingTl, $x.message) }
Check "  no time shifting on a single-rate tariff" (@($sl.items | Where-Object recType -eq "TimeShifting").Count -eq 0)
$st = @($sl.items | Where-Object recType -eq "TariffChange")
Check "  three-rate tariff recommended together with running the washer at night" ($st.Count -eq 1 -and $st[0].message -like "*Three-rate*washing machine*22:00-06:00*" -and $null -eq $st[0].deviceId)

Write-Host "`n--- Evening-heavy house without shiftable appliances ---"
$e = New-House "Aksam Ev" 2
$er = New-Room $e
$null = Add-Device $e $er 7 "Oven" "A+"
$null = Add-Device $e $er 15 "TV" "A+"
$null = Add-Device $e $er 16 "Game console" "A+"
$null = Expect "Simulate evening-heavy house" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $e; startDate = "2026-01-01"; endDate = "2026-01-31"; scenario = "Normal" } $a)
$el = (Expect "Generate" 200 (Invoke-Api POST "Recommendation/Generate/$e" $null $a)).Data
foreach ($x in $el.items) { Write-Host ("  {0,-20} {1,7} TL  {2}" -f $x.recType, $x.estSavingTl, $x.message) }
$et = @($el.items | Where-Object recType -eq "TariffChange")
Check "  single-rate recommended, nothing to shift" ($et.Count -eq 1 -and $et[0].message -like "*Single-rate*" -and $et[0].message -notlike "*running the*" -and $et[0].estSavingTl -gt 0)

Write-Host "`n--- Access ---"
Expect "B cannot generate for A's house" 404 (Invoke-Api POST "Recommendation/Generate/$h" $null $b) | Out-Null
Expect "B cannot list A's recommendations" 404 (Invoke-Api GET "Recommendation/GetByHouse/$h" $null $b) | Out-Null
Expect "B cannot change A's recommendation" 404 (Invoke-Api PUT "Recommendation/$fridgeId/Status" @{ status = "Rejected" } $b) | Out-Null
Expect "Unknown recommendation" 404 (Invoke-Api PUT "Recommendation/999999/Status" @{ status = "Rejected" } $a) | Out-Null
Expect "Anonymous" 401 (Invoke-Api GET "Recommendation/GetByHouse/$h") | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

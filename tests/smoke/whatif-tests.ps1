# Smoke tests for the What If simulator (feature 15).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\whatif-tests.ps1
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
function Calc($actions, $token = $a) { Invoke-Api POST "WhatIf/Calculate/$h" @{ actions = $actions } $token }

Write-Host "--- Setup ---"
$a = New-Owner "wiA"
$b = New-Owner "wiB"
$h = (Invoke-Api POST "House" @{ houseName = "WhatIf Ev"; city = "Ankara"; areaM2 = 90; residentCount = 3; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 2 } $a).Data.houseId
$room = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Room"; roomType = "LivingRoom"; posX = 0; posY = 0; width = 60; height = 50 } $a).Data.roomId
function Add-Device($template, $name, $class, $plug = $true) {
    $outlet = if ($plug) { (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "$name outlet"; outletType = "Free" } $a).Data.outletId } else { $null }
    (Invoke-Api POST "Device" @{ houseId = $h; templateId = $template; deviceName = $name; energyClass = $class; outletId = $outlet } $a).Data.deviceId
}
$washer = Add-Device 3 "Washing machine" "C"
$fridge = Add-Device 1 "Fridge" "D"
$tv = Add-Device 15 "TV" "A+"
$spare = Add-Device 9 "Kettle" "A+" $false
$null = Expect "Simulate January 2026" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-01-31"; scenario = "Normal" } $a)
$recs = (Invoke-Api POST "Recommendation/Generate/$h" $null $a).Data

Write-Host "`n--- Single changes ---"
$r = (Expect "Washing machine at night (default hour)" 200 (Calc @(@{ actionType = "ShiftToNight"; deviceId = $washer }))).Data
Write-Host ("  {0} kWh / {1} TL  ->  {2} kWh / {3} TL  (saves {4} TL, {5}%)" -f $r.baselineKwh, $r.baselineCostTl, $r.resultKwh, $r.resultCostTl, $r.savingTl, $r.savingPercentTl)
Check "  starts at 22:00, the three-rate night period" ($r.actions[0].newStartHour -eq 22)
Check "  saves money, not energy" ($r.savingTl -gt 0 -and (Near $r.savingKwh 0 0.01))
Check "  evening use moves to the night (20:00 down, 22:00 up)" ($r.resultKwhByHour[20] -lt $r.baselineKwhByHour[20] -and $r.resultKwhByHour[22] -gt $r.baselineKwhByHour[22])
Check "  24 hourly values before and after" (@($r.baselineKwhByHour).Count -eq 24 -and @($r.resultKwhByHour).Count -eq 24)

$r = (Expect "TV 2 hours less a day" 200 (Calc @(@{ actionType = "ReduceUsage"; deviceId = $tv; hoursReduced = 2 }))).Data
Check "  saves 2 h x 120 W x 30 days minus standby = 7.14 kWh" (Near $r.savingKwh 7.14 0.02) "got $($r.savingKwh)"

$r = (Expect "Fridge D -> A+++" 200 (Calc @(@{ actionType = "ReplaceDevice"; deviceId = $fridge }))).Data
$rec = @($recs.items | Where-Object { $_.recType -eq "ApplianceReplacement" -and $_.deviceId -eq $fridge })[0]
Check "  same saving as the replacement recommendation" ((Near $r.savingKwh $rec.estSavingKwh 0.02) -and (Near $r.savingTl $rec.estSavingTl 0.02)) "what-if $($r.savingKwh) kWh $($r.savingTl) TL, recommendation $($rec.estSavingKwh) kWh $($rec.estSavingTl) TL"
$r = (Expect "Fridge replaced by the catalogue deep freezer model (120 W)" 200 (Calc @(@{ actionType = "ReplaceDevice"; deviceId = $fridge; newTemplateId = 2 }))).Data
Check "  model named, saves more than the class change alone" ($r.actions[0].newTemplateName -eq "Deep freezer" -and $r.savingKwh -gt $rec.estSavingKwh)

$r = (Expect "Switch to single-rate" 200 (Calc @(@{ actionType = "ChangeTariff"; newTariffId = 1 }))).Data
Check "  same energy, different bill" ((Near $r.savingKwh 0 0.01) -and $r.savingTl -ne 0 -and $r.actions[0].newTariffName -eq "Single-rate")

Write-Host "`n--- Combined scenario ---"
$combo = @(
    @{ actionType = "ShiftToNight"; deviceId = $washer },
    @{ actionType = "ReduceUsage"; deviceId = $tv; hoursReduced = 2 },
    @{ actionType = "ReplaceDevice"; deviceId = $fridge }
)
$c = (Expect "Three changes together" 200 (Calc $combo)).Data
foreach ($x in $c.actions) { Write-Host ("  {0,-14} {1,-16} {2,7} kWh {3,7} TL" -f $x.actionType, $x.deviceName, $x.savingKwh, $x.savingTl) }
Write-Host ("  total: {0} kWh / {1} TL ({2}%)" -f $c.savingKwh, $c.savingTl, $c.savingPercentTl)
Check "  total = sum of the steps" ((Near $c.savingTl (($c.actions | Measure-Object -Property savingTl -Sum).Sum) 0.05) -and (Near $c.savingKwh (($c.actions | Measure-Object -Property savingKwh -Sum).Sum) 0.05))
Check "  result = baseline - saving" (Near $c.resultCostTl ($c.baselineCostTl - $c.savingTl) 0.02)

Write-Host "`n--- Saving scenarios ---"
$s = (Expect "Save the scenario" 200 (Invoke-Api POST "WhatIf/$h" @{ scenarioName = "Winter plan"; actions = $combo } $a)).Data
Check "  id and name returned, same figures as the calculation" ($s.scenarioId -gt 0 -and $s.scenarioName -eq "Winter plan" -and (Near $s.savingTl $c.savingTl 0.02))
$list = (Expect "List saved scenarios" 200 (Invoke-Api GET "WhatIf/GetByHouse/$h" $null $a)).Data
Check "  one scenario with 3 actions and names" (@($list).Count -eq 1 -and @($list[0].actions).Count -eq 3 -and $list[0].actions[0].deviceName -eq "Washing machine")
$one = (Expect "Get saved scenario" 200 (Invoke-Api GET "WhatIf/GetById/$($s.scenarioId)" $null $a)).Data
Check "  stored figures kept" ((Near $one.resultCostTl $s.resultCostTl 0.01) -and $one.actions[0].newStartHour -eq 22 -and $one.actions[1].hoursReduced -eq 2)

Write-Host "`n--- Validation ---"
Expect "No changes" 400 (Calc @()) | Out-Null
Expect "Reduce without hours" 400 (Calc @(@{ actionType = "ReduceUsage"; deviceId = $tv })) | Out-Null
Expect "Start hour 25" 400 (Calc @(@{ actionType = "ShiftToNight"; deviceId = $washer; newStartHour = 25 })) | Out-Null
Expect "Unknown tariff" 400 (Calc @(@{ actionType = "ChangeTariff"; newTariffId = 999 })) | Out-Null
Expect "Unknown catalogue model" 400 (Calc @(@{ actionType = "ReplaceDevice"; deviceId = $fridge; newTemplateId = 999 })) | Out-Null
Expect "Appliance of another house" 400 (Calc @(@{ actionType = "ReplaceDevice"; deviceId = 999999 })) | Out-Null
Expect "Appliance that used nothing (not plugged in)" 400 (Calc @(@{ actionType = "ReduceUsage"; deviceId = $spare; hoursReduced = 1 })) | Out-Null
Expect "Save without a name" 400 (Invoke-Api POST "WhatIf/$h" @{ scenarioName = ""; actions = $combo } $a) | Out-Null

Write-Host "`n--- Access ---"
Expect "B cannot calculate on A's house" 404 (Calc @(@{ actionType = "ChangeTariff"; newTariffId = 1 }) $b) | Out-Null
Expect "B cannot read A's scenario" 404 (Invoke-Api GET "WhatIf/GetById/$($s.scenarioId)" $null $b) | Out-Null
Expect "B cannot delete A's scenario" 404 (Invoke-Api DELETE "WhatIf/$($s.scenarioId)" $null $b) | Out-Null
Expect "Anonymous" 401 (Invoke-Api POST "WhatIf/Calculate/$h" @{ actions = @(@{ actionType = "ChangeTariff"; newTariffId = 1 }) }) | Out-Null
Expect "A deletes the scenario" 204 (Invoke-Api DELETE "WhatIf/$($s.scenarioId)" $null $a) | Out-Null
Expect "Deleted scenario is gone" 404 (Invoke-Api GET "WhatIf/GetById/$($s.scenarioId)" $null $a) | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

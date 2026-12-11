# Smoke tests for goals and alerts (feature 16).
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\goal-alert-tests.ps1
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


function Alerts($type = $null) {
    $items = @((Invoke-Api GET "Alert/GetByHouse/$h" $null $a).Data.items)
    if ($type) { $items = @($items | Where-Object { $_.alertType -eq $type }) }
    $items  # unrolled: wrap calls in @()
}
function Crossing($days, $prop, $threshold) {
    $sum = 0.0
    foreach ($d in $days) { $sum += [double]$d.$prop; if ($sum -ge $threshold) { return $d.date } }
    $null
}
# The abnormal-day rule computed here from the daily totals, to compare with the API.
function Expected-Abnormal($days, $from, $to) {
    $byDate = @{}; foreach ($d in $days) { $byDate[$d.date] = [double]$d.totalKwh }
    $result = @()
    foreach ($d in $days | Where-Object { $_.date -ge $from -and $_.date -le $to }) {
        $base = @(1..14 | ForEach-Object { ([datetime]$d.date).AddDays(-$_).ToString("yyyy-MM-dd") } | Where-Object { $byDate.ContainsKey($_) } | ForEach-Object { $byDate[$_] })
        if ($base.Count -lt 7) { continue }
        $usual = ($base | Measure-Object -Average).Average
        if ([double]$d.totalKwh -ge $usual * 1.5 -and [double]$d.totalKwh - $usual -ge 2) { $result += $d.date }
    }
    , $result
}
function Alert-Dates($items) { , @($items | ForEach-Object { if ($_.message -match '(\d{4}-\d{2}-\d{2})') { $Matches[1] } } | Sort-Object) }

Write-Host "--- Setup ---"
$a = New-Owner "gaA"
$b = New-Owner "gaB"
$h = (Invoke-Api POST "House" @{ houseName = "Goal Ev"; city = "Ankara"; areaM2 = 40; residentCount = 1; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 1 } $a).Data.houseId
$room = (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Room"; roomType = "LivingRoom"; posX = 0; posY = 0; width = 40; height = 40 } $a).Data.roomId
$fixed = (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "Fridge outlet"; outletType = "Free" } $a).Data.outletId
$null = Invoke-Api POST "Device" @{ houseId = $h; templateId = 1; deviceName = "Fridge"; energyClass = "A+"; outletId = $fixed } $a
$free = @(1..3 | ForEach-Object { (Invoke-Api POST "Outlet" @{ roomId = $room; outletName = "Spare $_"; outletType = "Free" } $a).Data.outletId })

Write-Host "`n--- Goals ---"
$g = (Expect "Set a February goal (any day of the month)" 200 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-02-15"; targetKwh = 1 } $a)).Data
Check "  stored for the 1st, all alert switches on by default" ($g.goalMonth -eq "2026-02-01" -and $g.alertAt80 -and $g.alertOnExceed -and $g.alertUnidentified)
Check "  no data yet, so no alert" (@(Alerts).Count -eq 0)
$m = (Expect "Set a March goal with unidentified-load alerts off" 200 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-03-01"; targetKwh = 100000; alertUnidentified = $false } $a)).Data
Expect "Goal without a target" 400 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-04-01" } $a) | Out-Null
Expect "Negative target" 400 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-04-01"; targetCostTl = -5 } $a) | Out-Null

$sim = (Expect "Simulate January-March with unknown loads" 200 (Invoke-Api POST "Simulation/Run" @{ houseId = $h; startDate = "2026-01-01"; endDate = "2026-03-31"; scenario = "Normal"; includeUnidentifiedLoads = $true } $a)).Data
$days = @((Invoke-Api GET "Simulation/$($sim.simulationId)/Daily" $null $a).Data | Sort-Object date)

Write-Host "`n--- Alerts raised by the simulation (last 30 days: March 2-31) ---"
$auto = @(Alerts)
Write-Host "  $($auto.Count) alerts"
Check "  none for the February goal yet (outside the window)" (@($auto | Where-Object { $_.message -match "February" }).Count -eq 0)
Check "  no unidentified-load alert in March (switched off)" (@($auto | Where-Object { $_.alertType -eq "UnidentifiedLoad" }).Count -eq 0)
Check "  emailed (notifications on by default)" (@($auto | Where-Object { -not $_.emailSent }).Count -eq 0)

Write-Host "`n--- Checking earlier months ---"
$feb = @((Expect "Check up to 28 February" 200 (Invoke-Api POST "Alert/Check/$h`?asOf=2026-02-28" $null $a)).Data)
$febDays = @($days | Where-Object { $_.date -like "2026-02-*" })
$warn = Crossing $febDays "totalKwh" 0.8
$over = Crossing $febDays "totalKwh" 1
Check "  80% alert dated the day the 0.8 kWh was reached ($warn)" (@($feb | Where-Object { $_.alertType -eq "GoalReached80" -and $_.message -eq "On $warn you used 80% of your February 2026 goal of 1 kWh." }).Count -eq 1)
Check "  exceeded alert dated $over" (@($feb | Where-Object { $_.alertType -eq "GoalExceeded" -and $_.message -like "On $over you exceeded your February 2026 goal of 1 kWh." }).Count -eq 1)
$jan = @((Expect "Check up to 31 January" 200 (Invoke-Api POST "Alert/Check/$h`?asOf=2026-01-31" $null $a)).Data)
$again = @((Expect "Check 28 February again" 200 (Invoke-Api POST "Alert/Check/$h`?asOf=2026-02-28" $null $a)).Data)
Check "  nothing raised twice" ($again.Count -eq 0)

$janTotal = ($days | Where-Object { $_.date -like "2026-01-*" } | Measure-Object -Property totalKwh -Sum).Sum
$target = [math]::Round($janTotal * 1.1, 1)
$null = Expect "January goal of $target kWh (110% of the month)" 200 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-01-01"; targetKwh = $target } $a)
$janWarn = Crossing @($days | Where-Object { $_.date -like "2026-01-*" }) "totalKwh" ($target * 0.8)
$janAlerts = @(Alerts | Where-Object { $_.message -match "January 2026 goal" })
Check "  saving the goal checks it: 80% on $janWarn, not exceeded" ($janAlerts.Count -eq 1 -and $janAlerts[0].alertType -eq "GoalReached80" -and $janAlerts[0].message -like "On $janWarn *") ($janAlerts.message -join "; ")

Write-Host "`n--- Abnormal days and unidentified loads ---"
$abn = @(Alerts "AbnormalConsumption")
$expected = (Expected-Abnormal $days "2026-01-02" "2026-01-31") + (Expected-Abnormal $days "2026-01-30" "2026-02-28") + (Expected-Abnormal $days "2026-03-02" "2026-03-31") | Sort-Object -Unique
Write-Host "  abnormal days: $((Alert-Dates $abn) -join ', ')"
Check "  exactly the days the rule gives from the daily totals" (((Alert-Dates $abn) -join ",") -eq (@($expected) -join ",")) "expected $(@($expected) -join ',')"
$unk = @(Alerts "UnidentifiedLoad")
foreach ($u in $unk) { Write-Host "  $($u.message)" }
Check "  at least one unidentified load found" ($unk.Count -ge 1)
Check "  all on spare outlets, named, about 3500 W (no catalogue match)" (@($unk | Where-Object { $free -notcontains $_.outletId -or $_.outletName -notlike "Spare *" -or -not ($_.message -match 'about (\d+) W' -and [int]$Matches[1] -ge 3300 -and [int]$Matches[1] -le 3700) }).Count -eq 0)
Check "  none dated in March (switched off for March)" (@($unk | Where-Object { $_.message -match " on 2026-03-" }).Count -eq 0)

Write-Host "`n--- Reading and deleting ---"
$all = @(Alerts)
$list = (Invoke-Api GET "Alert/GetByHouse/$h`?unreadOnly=true" $null $a).Data
Check "  all unread" ($list.unreadCount -eq $all.Count -and @($list.items).Count -eq $all.Count)
Expect "Mark one read" 204 (Invoke-Api PUT "Alert/$($all[0].alertId)/Read" $null $a) | Out-Null
Check "  unread count drops by one" ((Invoke-Api GET "Alert/GetByHouse/$h" $null $a).Data.unreadCount -eq $all.Count - 1)
$n = (Expect "Mark all read" 200 (Invoke-Api PUT "Alert/ReadAll/$h" $null $a)).Data
Check "  the rest were marked" ($n -eq $all.Count - 1 -and (Invoke-Api GET "Alert/GetByHouse/$h" $null $a).Data.unreadCount -eq 0)
Expect "Delete an alert" 204 (Invoke-Api DELETE "Alert/$($all[0].alertId)" $null $a) | Out-Null
Check "  gone" (@(Alerts).Count -eq $all.Count - 1)
$goals = @((Expect "List goals" 200 (Invoke-Api GET "Goal/GetByHouse/$h" $null $a)).Data)
Check "  three goals, newest month first" ($goals.Count -eq 3 -and $goals[0].goalMonth -eq "2026-03-01")
Expect "Delete the March goal" 204 (Invoke-Api DELETE "Goal/$($m.goalId)" $null $a) | Out-Null

Write-Host "`n--- Email preference ---"
$null = Invoke-Api PUT "Profile" @{ fullName = "gaA owner"; emailNotifications = $false } $a
$null = Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-03-01"; targetCostTl = 1 } $a
$quiet = @(Alerts | Where-Object { $_.message -match "March 2026 goal" })
Check "  March goal alerts raised but not emailed" ($quiet.Count -eq 2 -and @($quiet | Where-Object { $_.emailSent }).Count -eq 0)

Write-Host "`n--- Access ---"
Expect "B cannot list A's alerts" 404 (Invoke-Api GET "Alert/GetByHouse/$h" $null $b) | Out-Null
Expect "B cannot check A's house" 404 (Invoke-Api POST "Alert/Check/$h" $null $b) | Out-Null
Expect "B cannot mark A's alert" 404 (Invoke-Api PUT "Alert/$($all[1].alertId)/Read" $null $b) | Out-Null
Expect "B cannot set A's goal" 404 (Invoke-Api PUT "Goal/$h" @{ goalMonth = "2026-05-01"; targetKwh = 5 } $b) | Out-Null
Expect "B cannot delete A's goal" 404 (Invoke-Api DELETE "Goal/$($g.goalId)" $null $b) | Out-Null
Expect "Anonymous" 401 (Invoke-Api GET "Alert/GetByHouse/$h") | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

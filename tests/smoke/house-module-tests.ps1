# Smoke tests for houses, rooms, outlets, appliances, catalogue and tariffs.
# Needs the API running on http://localhost:5196. Registers two throw-away homeowners.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\house-module-tests.ps1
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

$a = New-Owner "a"
$b = New-Owner "b"

Write-Host "`n--- Lookups ---"
$r = Expect "Tariff GetAll" 200 (Invoke-Api GET "Tariff/GetAll" $null $a)
Check "  2 tariffs, three-rate has 3 periods" ($r.Data.Count -eq 2 -and ($r.Data | Where-Object tariffName -eq "Three-rate").rates.Count -eq 3)
$r = Expect "Catalogue GetCategories" 200 (Invoke-Api GET "Catalogue/GetCategories" $null $a)
Check "  9 categories" ($r.Data.Count -eq 9) "got $($r.Data.Count)"
$r = Expect "Catalogue GetTemplates" 200 (Invoke-Api GET "Catalogue/GetTemplates" $null $a)
Check "  22 templates" ($r.Data.Count -eq 22) "got $($r.Data.Count)"
$r = Expect "Catalogue GetTemplates?categoryId=2 (laundry)" 200 (Invoke-Api GET "Catalogue/GetTemplates?categoryId=2" $null $a)
Check "  3 laundry templates" ($r.Data.Count -eq 3) "got $($r.Data.Count)"
Expect "Homeowner cannot add catalogue template" 403 (Invoke-Api POST "Catalogue/Template" @{ categoryId = 1; templateName = "X"; ratedPowerW = 100; minPowerW = 50; maxPowerW = 150; standbyPowerW = 1; avgDailyHours = 1 } $a) | Out-Null
Expect "Homeowner cannot list all houses" 403 (Invoke-Api GET "House/GetAll" $null $a) | Out-Null
Expect "Anonymous cannot list houses" 401 (Invoke-Api GET "House/GetMyHouses") | Out-Null

Write-Host "`n--- Houses ---"
$houseBody = @{ houseName = "Ankara Daire"; city = "Ankara"; address = "Cankaya"; areaM2 = 110; residentCount = 3; houseType = "Apartment"; heatingType = "NaturalGasBoiler"; tariffId = 2 }
$r = Expect "A creates house" 200 (Invoke-Api POST "House" $houseBody $a)
$house = $r.Data
Check "  enum returned as text (houseType=Apartment)" ($house.houseType -eq "Apartment") "got $($house.houseType)"
Check "  tariff name filled (Three-rate)" ($house.tariffName -eq "Three-rate")
$bad = $houseBody.Clone(); $bad.areaM2 = 0
Expect "Create house with area 0" 400 (Invoke-Api POST "House" $bad $a) | Out-Null
$bad = $houseBody.Clone(); $bad.tariffId = 99
Expect "Create house with unknown tariff" 400 (Invoke-Api POST "House" $bad $a) | Out-Null
$bad = $houseBody.Clone(); $bad.heatingType = "Volcano"
Expect "Create house with unknown heating type" 400 (Invoke-Api POST "House" $bad $a) | Out-Null
$r = Expect "A GetMyHouses" 200 (Invoke-Api GET "House/GetMyHouses" $null $a)
Check "  A has 1 house" (@($r.Data).Count -eq 1)
Expect "B cannot see A's house" 404 (Invoke-Api GET "House/GetById/$($house.houseId)" $null $b) | Out-Null
Expect "B cannot update A's house" 404 (Invoke-Api PUT "House/$($house.houseId)" $houseBody $b) | Out-Null
Expect "B cannot delete A's house" 404 (Invoke-Api DELETE "House/$($house.houseId)" $null $b) | Out-Null
$upd = $houseBody.Clone(); $upd.houseName = "Ankara Daire (guncel)"
$r = Expect "A updates house" 200 (Invoke-Api PUT "House/$($house.houseId)" $upd $a)
Check "  name changed" ($r.Data.houseName -eq "Ankara Daire (guncel)")

Write-Host "`n--- Rooms / floor plan ---"
$h = $house.houseId
$kitchen = (Expect "Create kitchen" 200 (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Mutfak"; roomType = "Kitchen"; floorNo = 0; posX = 0; posY = 0; width = 40; height = 50 } $a)).Data
$living = (Expect "Create living room" 200 (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Salon"; roomType = "LivingRoom"; floorNo = 0; posX = 40; posY = 0; width = 60; height = 50 } $a)).Data
$r = Expect "Room outside the plan (PosX 80 + Width 30)" 400 (Invoke-Api POST "Room" @{ houseId = $h; roomName = "Overflow"; roomType = "Bedroom"; posX = 80; posY = 0; width = 30; height = 20 } $a)
Check "  error mentions Width" ($r.Raw -match "Width")
Expect "B cannot add room to A's house" 404 (Invoke-Api POST "Room" @{ houseId = $h; roomName = "X"; roomType = "Bedroom"; posX = 0; posY = 60; width = 10; height = 10 } $b) | Out-Null
$r = Expect "Update layout (drag both rooms)" 200 (Invoke-Api PUT "Room/UpdateLayout" @{ houseId = $h; rooms = @(@{ roomId = $kitchen.roomId; posX = 0; posY = 10; width = 40; height = 50 }, @{ roomId = $living.roomId; posX = 40; posY = 10; width = 60; height = 50 }) } $a)
Check "  positions saved (posY = 10)" (@($r.Data | Where-Object posY -eq 10).Count -eq 2)
Expect "Update layout with a foreign room id" 400 (Invoke-Api PUT "Room/UpdateLayout" @{ houseId = $h; rooms = @(@{ roomId = 999999; posX = 0; posY = 0; width = 10; height = 10 }) } $a) | Out-Null
$r = Expect "Rename kitchen" 200 (Invoke-Api PUT "Room/$($kitchen.roomId)" @{ roomName = "Mutfak 2"; roomType = "Kitchen"; floorNo = 0; posX = 0; posY = 10; width = 40; height = 50 } $a)
Check "  Turkish characters kept" ((Invoke-Api GET "Room/GetByHouse/$h" $null $a).Data.roomName -contains "Mutfak 2")

Write-Host "`n--- Outlets ---"
$fixed = (Expect "Fixed-appliance outlet in kitchen" 200 (Invoke-Api POST "Outlet" @{ roomId = $kitchen.roomId; outletName = "Buzdolabi prizi"; outletType = "FixedAppliance" } $a)).Data
$free = (Expect "Free outlet in living room" 200 (Invoke-Api POST "Outlet" @{ roomId = $living.roomId; outletName = "Serbest priz"; outletType = "Free" } $a)).Data
$light = (Expect "Lighting circuit in living room" 200 (Invoke-Api POST "Outlet" @{ roomId = $living.roomId; outletName = "Aydinlatma"; outletType = "LightingCircuit" } $a)).Data
Expect "B cannot add outlet to A's room" 404 (Invoke-Api POST "Outlet" @{ roomId = $living.roomId; outletName = "X"; outletType = "Free" } $b) | Out-Null

Write-Host "`n--- Appliances ---"
$r = Expect "Fridge from template, plugged into fixed outlet" 200 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 1; deviceName = "Buzdolabi"; brand = "Arcelik"; energyClass = "a+"; outletId = $fixed.outletId } $a)
$fridge = $r.Data
Check "  power copied from template (150 W, 8 h)" ($fridge.ratedPowerW -eq 150 -and $fridge.avgDailyHours -eq 8)
Check "  energy class normalised to A+" ($fridge.energyClass -eq "A+")
Check "  shown as plugged into fixed outlet" ($fridge.currentOutletId -eq $fixed.outletId -and $fridge.currentRoomName -eq "Mutfak 2")
$laptop = (Expect "Laptop from template with power override 90 W" 200 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 18; deviceName = "Laptop"; ratedPowerW = 90 } $a)).Data
Check "  override kept (90 W), portable from template" ($laptop.ratedPowerW -eq 90 -and $laptop.isPortable)
$iron = (Expect "Iron from template" 200 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 5; deviceName = "Utu" } $a)).Data
Expect "Plug laptop into free outlet" 200 (Invoke-Api POST "Device/$($laptop.deviceId)/Plug" @{ outletId = $free.outletId } $a) | Out-Null
$r = Expect "Plug iron into occupied free outlet" 409 (Invoke-Api POST "Device/$($iron.deviceId)/Plug" @{ outletId = $free.outletId } $a)
Check "  message names the occupant" ($r.Raw -match "Laptop")
Expect "Plug laptop into fridge's fixed outlet" 409 (Invoke-Api POST "Device/$($laptop.deviceId)/Plug" @{ outletId = $fixed.outletId } $a) | Out-Null
$r = Expect "Unplug laptop" 200 (Invoke-Api POST "Device/$($laptop.deviceId)/Unplug" $null $a)
Check "  laptop now unplugged" ($null -eq $r.Data.currentOutletId)
Expect "Unplug laptop again" 400 (Invoke-Api POST "Device/$($laptop.deviceId)/Unplug" $null $a) | Out-Null
Expect "Plug iron into now-free outlet" 200 (Invoke-Api POST "Device/$($iron.deviceId)/Plug" @{ outletId = $free.outletId } $a) | Out-Null
$lamp1 = (Expect "Lamp 1 on lighting circuit" 200 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 14; deviceName = "Tavan lambasi"; outletId = $light.outletId } $a)).Data
$lamp2 = (Expect "Lamp 2 on same lighting circuit" 200 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 14; deviceName = "Abajur"; outletId = $light.outletId } $a)).Data
Expect "Change lighting circuit with 2 lamps to Free" 400 (Invoke-Api PUT "Outlet/$($light.outletId)" @{ outletName = "Aydinlatma"; outletType = "Free"; isActive = $true } $a) | Out-Null
Expect "Custom appliance without template or power" 400 (Invoke-Api POST "Device" @{ houseId = $h; categoryId = 6; deviceName = "Projeksiyon" } $a) | Out-Null
$r = Expect "Custom appliance with category and power" 200 (Invoke-Api POST "Device" @{ houseId = $h; categoryId = 6; deviceName = "Projeksiyon"; ratedPowerW = 250 } $a)
Check "  no template, category Entertainment" ($null -eq $r.Data.templateId -and $r.Data.categoryName -eq "Entertainment")
Expect "Unknown energy class Z" 400 (Invoke-Api POST "Device" @{ houseId = $h; templateId = 1; deviceName = "X"; energyClass = "Z" } $a) | Out-Null
Expect "B cannot unplug A's iron" 404 (Invoke-Api POST "Device/$($iron.deviceId)/Unplug" $null $b) | Out-Null

$bHouse = (Invoke-Api POST "House" $houseBody $b).Data
$bRoom = (Invoke-Api POST "Room" @{ houseId = $bHouse.houseId; roomName = "Oda"; roomType = "Bedroom"; posX = 0; posY = 0; width = 50; height = 50 } $b).Data
$bOutlet = (Invoke-Api POST "Outlet" @{ roomId = $bRoom.roomId; outletName = "B prizi"; outletType = "Free" } $b).Data
Expect "A cannot plug into B's outlet" 400 (Invoke-Api POST "Device/$($laptop.deviceId)/Plug" @{ outletId = $bOutlet.outletId } $a) | Out-Null

$r = Expect "Outlets of house" 200 (Invoke-Api GET "Outlet/GetByHouse/$h" $null $a)
Check "  lighting circuit lists 2 lamps" ((($r.Data | Where-Object outletId -eq $light.outletId).connectedDevices).Count -eq 2)
Check "  free outlet holds the iron" ((($r.Data | Where-Object outletId -eq $free.outletId).connectedDevices).deviceName -eq "Utu")
$r = Expect "Appliances of house" 200 (Invoke-Api GET "Device/GetByHouse/$h" $null $a)
Check "  6 appliances" (@($r.Data).Count -eq 6) "got $(@($r.Data).Count)"
$r = Expect "House summary counts" 200 (Invoke-Api GET "House/GetById/$h" $null $a)
Check "  2 rooms, 6 appliances" ($r.Data.roomCount -eq 2 -and $r.Data.deviceCount -eq 6)

Write-Host "`n--- Deletes ---"
Expect "Delete living room" 204 (Invoke-Api DELETE "Room/$($living.roomId)" $null $a) | Out-Null
$r = Invoke-Api GET "Outlet/GetByHouse/$h" $null $a
Check "  its outlets are gone (1 left)" (@($r.Data).Count -eq 1) "got $(@($r.Data).Count)"
$r = Invoke-Api GET "Device/GetById/$($iron.deviceId)" $null $a
Check "  iron still exists, now unplugged" ($r.Status -eq 200 -and $null -eq $r.Data.currentOutletId)
Expect "Delete appliance" 204 (Invoke-Api DELETE "Device/$($lamp1.deviceId)" $null $a) | Out-Null
Expect "B deletes own house" 204 (Invoke-Api DELETE "House/$($bHouse.houseId)" $null $b) | Out-Null
Expect "B's deleted house is gone" 404 (Invoke-Api GET "House/GetById/$($bHouse.houseId)" $null $b) | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

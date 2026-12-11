# Smoke tests for user management, role management and profile endpoints.
# Needs the API running on http://localhost:5196 and the AdminSeed secrets (see tools/init-dev-secrets.ps1).
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\smoke\user-role-tests.ps1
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

function New-Owner($label) {
    $email = "user$label.$stamp@ems.test"
    $password = "Test1234-$stamp"
    $r = Invoke-Api POST "Auth/Register" @{ fullName = "User $label"; email = $email; password = $password }
    if ($r.Status -ne 200) { throw "Could not register $label : $($r.Raw)" }
    return [pscustomobject]@{ Id = $r.Data.user.userId; Email = $email; Password = $password; Token = $r.Data.accessToken }
}

Write-Host "--- Setup ---"
$r = Expect "Admin login" 200 (Invoke-Api POST "Auth/Login" @{ email = $adminEmail; password = $adminPassword })
$admin = $r.Data.accessToken
$adminId = $r.Data.user.userId
Check "  role Admin with 6 permissions" ($r.Data.user.roleName -eq "Admin" -and $r.Data.user.permissions.Count -eq 6)
$x = New-Owner "x"
$y = New-Owner "y"

Write-Host "`n--- Access control ---"
Expect "Homeowner cannot list users" 403 (Invoke-Api GET "User/GetAll" $null $x.Token) | Out-Null
Expect "Homeowner cannot list roles" 403 (Invoke-Api GET "Role/GetAll" $null $x.Token) | Out-Null
Expect "Anonymous cannot list users" 401 (Invoke-Api GET "User/GetAll") | Out-Null

Write-Host "`n--- User management ---"
$r = Expect "Admin lists users" 200 (Invoke-Api GET "User/GetAll" $null $admin)
Check "  list contains the new users" (@($r.Data | Where-Object { $_.email -in @($x.Email, $y.Email) }).Count -eq 2)
$r = Expect "Search by email" 200 (Invoke-Api GET "User/GetAll?search=$($x.Email)" $null $admin)
Check "  exactly 1 match" (@($r.Data).Count -eq 1 -and $r.Data[0].email -eq $x.Email)
$r = Expect "Filter role=Homeowner, active" 200 (Invoke-Api GET "User/GetAll?roleId=2&isActive=true" $null $admin)
Check "  only active homeowners" (@($r.Data | Where-Object { $_.roleName -ne "Homeowner" -or -not $_.isActive }).Count -eq 0)
Expect "Get user by id" 200 (Invoke-Api GET "User/GetById/$($x.Id)" $null $admin) | Out-Null
Expect "Get unknown user" 404 (Invoke-Api GET "User/GetById/999999" $null $admin) | Out-Null

$zEmail = "userz.$stamp@ems.test"
$r = Expect "Admin adds user" 200 (Invoke-Api POST "User" @{ fullName = "User z"; email = $zEmail; password = "Test1234-$stamp"; roleId = 2 } $admin)
$zId = $r.Data.userId
Expect "Add user with existing email" 409 (Invoke-Api POST "User" @{ fullName = "Dup"; email = $zEmail; password = "Test1234-$stamp"; roleId = 2 } $admin) | Out-Null
Expect "Add user with weak password" 400 (Invoke-Api POST "User" @{ fullName = "Weak"; email = "weak.$stamp@ems.test"; password = "123"; roleId = 2 } $admin) | Out-Null
Expect "Add user with unknown role" 400 (Invoke-Api POST "User" @{ fullName = "R"; email = "role.$stamp@ems.test"; password = "Test1234-$stamp"; roleId = 999 } $admin) | Out-Null
$z = (Expect "Added user can log in" 200 (Invoke-Api POST "Auth/Login" @{ email = $zEmail; password = "Test1234-$stamp" })).Data.accessToken

Write-Host "`n--- Activate / deactivate ---"
$r = Expect "Deactivate user x" 200 (Invoke-Api PUT "User/$($x.Id)/Status" @{ isActive = $false } $admin)
Check "  isActive is false" ($r.Data.isActive -eq $false)
Expect "x's existing token is rejected at once" 401 (Invoke-Api GET "Auth/Me" $null $x.Token) | Out-Null
Expect "Deactivated x cannot log in" 403 (Invoke-Api POST "Auth/Login" @{ email = $x.Email; password = $x.Password }) | Out-Null
Expect "Reactivate user x" 200 (Invoke-Api PUT "User/$($x.Id)/Status" @{ isActive = $true } $admin) | Out-Null
Expect "Reactivated x can log in" 200 (Invoke-Api POST "Auth/Login" @{ email = $x.Email; password = $x.Password }) | Out-Null
Expect "Admin cannot deactivate self" 400 (Invoke-Api PUT "User/$adminId/Status" @{ isActive = $false } $admin) | Out-Null
Expect "Admin cannot change own role" 400 (Invoke-Api PUT "User/$adminId/Role" @{ roleId = 2 } $admin) | Out-Null

Write-Host "`n--- Role management ---"
$r = Expect "List roles" 200 (Invoke-Api GET "Role/GetAll" $null $admin)
Check "  Admin 6 / Homeowner 14 permissions" ((($r.Data | Where-Object roleName -eq "Admin").permissionKeys.Count -eq 6) -and (($r.Data | Where-Object roleName -eq "Homeowner").permissionKeys.Count -eq 14))
$r = Expect "List permissions" 200 (Invoke-Api GET "Role/GetPermissions" $null $admin)
Check "  19 permissions" (@($r.Data).Count -eq 19)
$roleName = "Support$stamp"
$r = Expect "Create role Support with houses.view_all" 200 (Invoke-Api POST "Role" @{ roleName = $roleName; permissionKeys = @("houses.view_all", "profile.manage") } $admin)
$supportId = $r.Data.roleId
Check "  2 permissions stored" ($r.Data.permissionKeys.Count -eq 2)
Expect "Create duplicate role" 409 (Invoke-Api POST "Role" @{ roleName = $roleName; permissionKeys = @() } $admin) | Out-Null
Expect "Create role with unknown permission" 400 (Invoke-Api POST "Role" @{ roleName = "Other$stamp"; permissionKeys = @("nope.key") } $admin) | Out-Null
Expect "Create role with invalid name" 400 (Invoke-Api POST "Role" @{ roleName = "1-bad!"; permissionKeys = @() } $admin) | Out-Null

Expect "Homeowner z before role change: all houses" 403 (Invoke-Api GET "House/GetAll" $null $z) | Out-Null
$r = Expect "Move z to Support" 200 (Invoke-Api PUT "User/$zId/Role" @{ roleId = $supportId } $admin)
Check "  role name updated" ($r.Data.roleName -eq $roleName)
Expect "z's same token now sees all houses" 200 (Invoke-Api GET "House/GetAll" $null $z) | Out-Null
Expect "z can no longer manage own houses" 403 (Invoke-Api GET "House/GetMyHouses" $null $z) | Out-Null
Expect "Remove houses.view_all from Support" 200 (Invoke-Api PUT "Role/$supportId/Permissions" @{ permissionKeys = @("profile.manage") } $admin) | Out-Null
Expect "z loses access on the next request" 403 (Invoke-Api GET "House/GetAll" $null $z) | Out-Null
Expect "Admin cannot remove roles.manage from own role" 400 (Invoke-Api PUT "Role/1/Permissions" @{ permissionKeys = @("users.manage", "profile.manage") } $admin) | Out-Null
Expect "Delete role that still has users" 409 (Invoke-Api DELETE "Role/$supportId" $null $admin) | Out-Null
Expect "Move z back to Homeowner" 200 (Invoke-Api PUT "User/$zId/Role" @{ roleId = 2 } $admin) | Out-Null
Expect "Delete empty role" 204 (Invoke-Api DELETE "Role/$supportId" $null $admin) | Out-Null
Expect "Delete built-in Admin role" 400 (Invoke-Api DELETE "Role/1" $null $admin) | Out-Null
$r = Invoke-Api GET "Role/GetAll" $null $admin
Check "Admin role still has 6 permissions" ((($r.Data | Where-Object roleName -eq "Admin").permissionKeys.Count -eq 6))

Write-Host "`n--- Profile ---"
$r = Expect "y reads profile" 200 (Invoke-Api GET "Profile" $null $y.Token)
Check "  email and no houses" ($r.Data.email -eq $y.Email -and @($r.Data.houses).Count -eq 0)
$turkishName = "Ay$([char]0x015F)e Y$([char]0x0131)lmaz"
$r = Expect "y updates profile" 200 (Invoke-Api PUT "Profile" @{ fullName = $turkishName; phone = "+90 555 111 2233"; emailNotifications = $false } $y.Token)
Check "  name with Turkish letters, phone, notifications off" ($r.Data.fullName -eq $turkishName -and $r.Data.phone -eq "+90 555 111 2233" -and $r.Data.emailNotifications -eq $false)
Expect "Invalid phone" 400 (Invoke-Api PUT "Profile" @{ fullName = "Y"; phone = "abc"; emailNotifications = $true } $y.Token) | Out-Null
Expect "Change password with wrong current" 400 (Invoke-Api PUT "Profile/ChangePassword" @{ currentPassword = "Wrong1234"; newPassword = "NewPass987" } $y.Token) | Out-Null
Expect "Change password to the same" 400 (Invoke-Api PUT "Profile/ChangePassword" @{ currentPassword = $y.Password; newPassword = $y.Password } $y.Token) | Out-Null
Expect "Change password" 204 (Invoke-Api PUT "Profile/ChangePassword" @{ currentPassword = $y.Password; newPassword = "NewPass987-$stamp" } $y.Token) | Out-Null
Expect "Login with old password" 401 (Invoke-Api POST "Auth/Login" @{ email = $y.Email; password = $y.Password }) | Out-Null
Expect "Login with new password" 200 (Invoke-Api POST "Auth/Login" @{ email = $y.Email; password = "NewPass987-$stamp" }) | Out-Null
Expect "Admin reads own profile" 200 (Invoke-Api GET "Profile" $null $admin) | Out-Null

Write-Host "`nTOTAL: $($script:pass) passed, $($script:fail) failed"

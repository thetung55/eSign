param([int]$Port = 5079, [int]$FrontendPort = 3079, [string]$PlaywrightModule)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$infra = Join-Path $root 'ProjectCore.Infrastructure'
$dll = Join-Path $root 'ProjectCore.Presentation.API\bin\Release\net9.0\ProjectCore.Presentation.API.dll'
if (!(Test-Path $dll)) { throw 'Build API in Release first.' }
$id = [guid]::NewGuid().ToString('N')
$prefix = "ProjectCore_TenancySmoke_$id"
$server = 'Server=(localdb)\MSSQLLocalDB;Integrated Security=True;TrustServerCertificate=True'
$master = "$server;Database=${prefix}_Master"
$shared = "$server;Database=${prefix}_Shared"
$isolated = "$server;Database=${prefix}_Isolated"
$base = "http://localhost:$Port"
$frontend = "http://localhost:$FrontendPort"
$logDir = Join-Path ([IO.Path]::GetTempPath()) $prefix
$password = "Smoke!$id"
if ($PlaywrightModule -and $Port -eq $FrontendPort) { throw 'API and frontend ports must differ.' }
$ports = if ($PlaywrightModule) { @($Port, $FrontendPort) } else { @($Port) }
foreach ($testPort in $ports) {
    $listener = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, $testPort)
    try { $listener.Start() } finally { $listener.Stop() }
}
function Call-Api {
    param($Method, $Path, $Body = $null, $Token = $null, [hashtable]$Headers = @{}, [int]$Expect = 200)
    $headersToSend = $Headers.Clone()
    if ($Token) { $headersToSend.Authorization = "Bearer $Token" }
    $request = @{ Uri = "$base$Path"; Method = $Method; UseBasicParsing = $true; Headers = $headersToSend }
    if ($null -ne $Body) {
        $request.ContentType = 'application/json'
        $request.Body = ConvertTo-Json -InputObject $Body -Depth 10 -Compress
    }
    try {
        $response = Invoke-WebRequest @request
        $status = [int]$response.StatusCode
        $payload = $response.Content
    } catch {
        if (!$_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
        $payload = $_.ErrorDetails.Message
        if (!$payload -and $_.Exception.Response -is [System.Net.HttpWebResponse]) {
            $reader = [IO.StreamReader]::new($_.Exception.Response.GetResponseStream())
            try { $payload = $reader.ReadToEnd() } finally { $reader.Dispose() }
        }
    }
    if ($status -ne $Expect) { throw "$Method $Path returned $status, expected $Expect. Response: $payload. Logs: $logDir" }
    if ($payload -and $payload.TrimStart().StartsWith('{')) { return ($payload | ConvertFrom-Json).data }
}
function Login($Name, $TenantId = $null, [int]$Expect = 200) {
    Call-Api POST '/api/auth/login' @{ userNameOrEmail = "$Name@example.com"; password = $password; tenantId = $TenantId } -Expect $Expect
}
function Migrate($Context, $Connection) {
    dotnet ef database update --project $infra --context $Context --configuration Release --no-build --connection $Connection
    if ($LASTEXITCODE -ne 0) { throw "Migration failed for $Context." }
}
$api = $null
$next = $null
$settings = @{
    ASPNETCORE_ENVIRONMENT = 'TenancySmoke'
    ASPNETCORE_URLS = $base
    ConnectionStrings__DefaultConnection = $master
    ConnectionStrings__SharedTenantConnection = $shared
    AdminSeed__RunOnStartup = 'true'
    ADMIN_USERNAME = 'hostadmin'
    ADMIN_EMAIL = 'hostadmin@example.com'
    ADMIN_PASSWORD = $password
    JwtSettings__Issuer = 'ProjectCore.TenancySmoke'
    JwtSettings__Audience = 'ProjectCore.TenancySmoke'
    JwtSettings__SecretKey = [guid]::NewGuid().ToString('N') + [guid]::NewGuid().ToString('N')
    JwtSettings__AccessTokenExpirationMinutes = '15'
    Cors__AllowedOrigins__0 = $frontend
    NEXT_PUBLIC_API_URL = $base
}
$previousSettings = @{}
try {
    Migrate ApplicationDbContext $master
    Migrate TenantDbContext $shared
    Migrate TenantDbContext $isolated
    New-Item -ItemType Directory -Path $logDir | Out-Null
    foreach ($key in $settings.Keys) {
        $previousSettings[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key, $settings[$key])
    }
    $start = @{
        FilePath = 'dotnet'
        ArgumentList = ('"{0}"' -f $dll)
        WorkingDirectory = $logDir
        WindowStyle = 'Hidden'
        PassThru = $true
        RedirectStandardOutput = (Join-Path $logDir 'api.log')
        RedirectStandardError = (Join-Path $logDir 'api.err.log')
    }
    $api = Start-Process @start
    $hostSession = $null
    for ($attempt = 0; $attempt -lt 30 -and !$hostSession; $attempt++) {
        if ($api.HasExited) { throw "API stopped during startup. Logs: $logDir" }
        try { $hostSession = Login hostadmin } catch { Start-Sleep -Milliseconds 500 }
    }
    if (!$hostSession.user.isSystemAdmin -or $hostSession.user.tenantId) { throw 'Host seed failed.' }
    $hostToken = $hostSession.accessToken
    $null = Call-Api POST '/api/users' @{ userName = 'tenadmin'; email = 'tenadmin@example.com'; password = $password } $hostToken -Expect 201
    $member = Call-Api POST '/api/users' @{ userName = 'member'; email = 'member@example.com'; password = $password } $hostToken -Expect 201
    $a = Call-Api POST '/api/host/tenants' @{ name = 'Shared A'; adminEmail = 'tenadmin@example.com' } $hostToken -Expect 201
    $b = Call-Api POST '/api/host/tenants' @{ name = 'Shared B'; adminEmail = 'member@example.com' } $hostToken -Expect 201
    $c = Call-Api POST '/api/host/tenants' @{ name = 'Isolated'; adminEmail = 'tenadmin@example.com'; connectionString = $isolated } $hostToken -Expect 201
    if (!$c.isIsolated -or $a.isIsolated) { throw 'Unexpected storage mode.' }
    if (@(Login tenadmin -Expect 409).Count -ne 2) { throw 'Tenant selection did not list both memberships.' }
    $adminA = (Login tenadmin $a.id).accessToken
    $adminB = (Login member $b.id).accessToken
    $adminC = (Login tenadmin $c.id).accessToken
    $null = Call-Api POST '/api/permissions/scan' $null $adminA -Expect 403
    $rootA = Call-Api POST '/api/tenant/organizations' @{ name = 'Root A' } $adminA -Expect 201
    $branches = @('East', 'West', 'North' | ForEach-Object {
        Call-Api POST '/api/tenant/organizations' @{ name = $_; parentId = $rootA.id } $adminA -Expect 201
    })
    $rootB = Call-Api POST '/api/tenant/organizations' @{ name = 'Root B' } $adminB -Expect 201
    $rootC = Call-Api POST '/api/tenant/organizations' @{ name = 'Root C' } $adminC -Expect 201
    $seen = (Call-Api GET '/api/tenant/organizations' $null $adminA).organizations
    if ($seen.Count -ne 4 -or $rootB.id -in $seen.id -or $rootC.id -in $seen.id) { throw 'Organization isolation failed.' }
    $seenIsolated = (Call-Api GET '/api/tenant/organizations' $null $adminC).organizations
    if ($seenIsolated.Count -ne 1 -or $seenIsolated[0].id -ne $rootC.id) { throw 'Isolated DB routing failed.' }
    $null = Call-Api GET '/api/tenant/organizations' $null $adminA @{ 'X-Tenant-Id' = $b.id } -Expect 403
    $null = Call-Api GET '/api/tenant/workspace/organization' $null $adminA @{ 'X-Org-Id' = $branches[0].id }
    $null = Call-Api POST '/api/tenant/members' @{ email = 'member@example.com' } $adminA
    $null = Call-Api POST '/api/tenant/members' @{ email = 'member@example.com' } $adminA
    $memberSession = Login member $a.id
    if ($memberSession.user.isTenantAdmin) { throw 'Admin privilege leaked between tenants.' }
    $memberToken = $memberSession.accessToken
    $null = Call-Api GET '/api/tenant/workspace' $null $memberToken -Expect 403
    $permissions = Call-Api GET '/api/tenant/roles/permissions' $null $adminA
    $ids = @($permissions | Where-Object { $_.code -in 'TENANTWORKSPACE.SUMMARY', 'TENANTWORKSPACE.ORGANIZATION', 'TENANTWORKSPACE.RENAMEORGANIZATION' } | ForEach-Object id)
    if ($ids.Count -ne 3) { throw 'Workspace permissions missing.' }
    $role = Call-Api POST '/api/tenant/roles' @{ roleName = 'Reader'; permissionIds = $ids } $adminA -Expect 201
    $null = Call-Api GET "/api/tenant/roles/$($role.id)" $null $adminB -Expect 404
    $null = Call-Api PUT "/api/tenant/roles/$($role.id)" @{ name = 'Wrong tenant' } $adminB -Expect 404
    $updatedRole = Call-Api PUT "/api/tenant/roles/$($role.id)" @{ name = 'Workspace reader' } $adminA
    if ($updatedRole.name -ne 'Workspace reader') { throw 'Role update failed in tenant.' }
    $null = Call-Api PUT "/api/tenant/members/$($member.id)/roles" @{ roleIds = @($role.id) } $adminA
    $null = Call-Api GET '/api/tenant/workspace' $null $memberToken
    $null = Call-Api GET '/api/tenant/workspace/organization' $null $memberToken -Expect 403
    $null = Call-Api PATCH '/api/tenant/workspace/organization' @{ name = 'Must not change' } $memberToken -Expect 403
    $grantPath = "/api/tenant/organizations/members/$($member.id)"
    $branchIds = @($branches[0].id, $branches[1].id)
    $null = Call-Api PUT $grantPath @{ orgIds = $branchIds; defaultOrgId = $branchIds[0] } $adminA
    $null = Call-Api PUT $grantPath @{ orgIds = $branchIds; defaultOrgId = $branchIds[1] } $adminA
    $options = Call-Api GET '/api/tenant/organizations' $null $memberToken
    if ($options.defaultOrgId -ne $branchIds[1] -or $options.organizations.Count -ne 2) { throw 'Direct or default org grants failed.' }
    $null = Call-Api GET '/api/tenant/workspace/organization' $null $memberToken @{ 'X-Org-Id' = $branches[2].id } -Expect 403
    $branch = Call-Api GET '/api/tenant/workspace/organization' $null $memberToken @{ 'X-Org-Id' = $branches[0].id }
    if ($branch.name -ne 'East' -or !$branch.canEdit) { throw 'Missing-org request changed data or effective write permission.' }
    $null = Call-Api PUT $grantPath @{ orgIds = @($rootA.id); defaultOrgId = $rootA.id } $adminA
    $renamed = Call-Api PATCH '/api/tenant/workspace/organization' @{ name = 'North renamed' } $memberToken @{ 'X-Org-Id' = $branches[2].id }
    if ($renamed.name -ne 'North renamed') { throw 'Org-scoped write failed with valid scope and permission.' }
    $null = Call-Api GET '/api/tenant/workspace/organization' $null $memberToken @{ 'X-Org-Id' = $rootB.id } -Expect 403
    $newSession = Call-Api POST '/api/auth/refresh' @{ accessToken = $memberToken; refreshToken = $memberSession.refreshToken }
    $profile = Call-Api GET '/api/auth/me' $null $newSession.accessToken
    if ($profile.tenantId -ne $a.id -or $profile.isTenantAdmin) { throw 'Refresh changed the tenant scope.' }
    'Tenant API smoke passed on Master DB, two shared tenants, and one isolated tenant.'
    if ($PlaywrightModule) {
        $frontendRoot = Join-Path (Split-Path $root -Parent) 'fe_nextjs'
        $startNext = @{
            FilePath = 'node'
            ArgumentList = @('node_modules/next/dist/bin/next', 'dev', '--webpack', '--hostname', 'localhost', '--port', $FrontendPort)
            WorkingDirectory = $frontendRoot
            WindowStyle = 'Hidden'
            PassThru = $true
            RedirectStandardOutput = (Join-Path $logDir 'next.log')
            RedirectStandardError = (Join-Path $logDir 'next.err.log')
        }
        $next = Start-Process @startNext
        $ready = $false
        for ($attempt = 0; $attempt -lt 20 -and !$ready; $attempt++) {
            if ($next.HasExited) { throw "Next.js stopped during startup. Logs: $logDir" }
            try {
                $probe = Invoke-WebRequest -Uri "$frontend/login" -UseBasicParsing -TimeoutSec 8
                $ready = $probe.StatusCode -eq 200
            } catch { Start-Sleep -Milliseconds 500 }
        }
        if (!$ready) { throw "Next.js did not become ready. Logs: $logDir" }
        node (Join-Path $PSScriptRoot 'tenant-browser-smoke.mjs') $PlaywrightModule $frontend
        if ($LASTEXITCODE -ne 0) { throw "Browser smoke failed. Logs: $logDir" }
    }
} finally {
    if ($next -and !$next.HasExited) { taskkill.exe /PID $next.Id /T /F | Out-Null }
    if ($api -and !$api.HasExited) { Stop-Process -Id $api.Id; $api.WaitForExit(5000) | Out-Null }
    foreach ($key in $previousSettings.Keys) { [Environment]::SetEnvironmentVariable($key, $previousSettings[$key]) }
    $cleanup = [System.Data.SqlClient.SqlConnection]::new("$server;Database=master")
    try {
        $cleanup.Open()
        foreach ($suffix in 'Master', 'Shared', 'Isolated') {
            $name = "${prefix}_$suffix"
            if ($name -notmatch '^ProjectCore_TenancySmoke_[a-f0-9]{32}_(Master|Shared|Isolated)$') { throw 'Unexpected test database name.' }
            $command = $cleanup.CreateCommand()
            $command.CommandText = "IF DB_ID(N'$name') IS NOT NULL BEGIN ALTER DATABASE [$name] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$name]; END;"
            try { $null = $command.ExecuteNonQuery() } finally { $command.Dispose() }
        }
    } finally { $cleanup.Dispose() }
    "Test logs: $logDir"
}

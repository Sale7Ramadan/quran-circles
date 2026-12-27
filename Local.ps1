#Requires -Version 7.4
[CmdletBinding()]
param([Parameter(Mandatory)][ValidateSet('Start','Stop')][string]$Action)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$local = Join-Path $PSScriptRoot 'backend\.local'
$db = Join-Path $local 'db'
$pg = Join-Path $env:ProgramFiles 'PostgreSQL\16\bin\pg_ctl.exe'
$api = Join-Path $PSScriptRoot 'backend\src\QuranCircles.Api'
$web = Join-Path $PSScriptRoot 'frontend\admin'
$origin = 'https://localhost:4200'
$apiUrl = 'https://localhost:7143'
$dbPort = 55432

# Never stop a process by port or by a recycled PID.
function Get-LocalProcess([string]$name) {
    $file = Join-Path $local "$name.json"
    if (!(Test-Path -LiteralPath $file)) { return }
    $saved = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
    $proc = Get-Process -Id $saved.id -ErrorAction SilentlyContinue
    if ($proc -and $proc.StartTime.ToUniversalTime().Ticks -eq $saved.started -and $proc.Path -eq $saved.path) {
        return $proc
    }
}

function Start-LocalProcess([string]$name, [hashtable]$options) {
    $proc = Start-Process @options -WindowStyle Hidden -PassThru
    try {
        @{ id=$proc.Id; started=$proc.StartTime.ToUniversalTime().Ticks; path=$proc.Path } |
            ConvertTo-Json | Set-Content -LiteralPath "$local\$name.json"
    } catch {
        if (!$proc.HasExited) { $proc.Kill($true) }
        throw
    }
    return $proc
}

function Test-LocalDatabase {
    $null = & $pg status -D $db -s
    if ($LASTEXITCODE -eq 3) { return $false }
    if ($LASTEXITCODE -ne 0) { throw 'Cannot check the local database.' }
    $info = Get-Content -LiteralPath "$db\postmaster.pid" -TotalCount 4
    $owner = Get-Process -Id ([int]$info[0])
    if ($owner.Name -ne 'postgres' -or [IO.Path]::GetFullPath($info[1]) -ne $db -or [int]$info[3] -ne $dbPort) {
        throw 'Unexpected PostgreSQL instance. Check backend\.local\db.'
    }
    return $true
}

function Invoke-LocalDatabase([string]$operation) {
    $arguments = @($operation, '-D', ('"' + $db + '"'), '-w')
    if ($operation -eq 'start') {
        $arguments += @('-l', ('"' + $local + '\postgres.log"'), '-o', ('"-h 127.0.0.1 -p ' + $dbPort + '"'))
    } else {
        $arguments += @('-m','fast')
    }
    $ctl = Start-Process $pg -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$ctl.WaitForExit(65000) -or $ctl.ExitCode -ne 0) {
        throw "PostgreSQL $operation failed. See backend\.local\postgres.log."
    }
}

function Stop-LocalApp {
    foreach ($name in 'web','api') {
        $proc = Get-LocalProcess $name
        if ($proc) {
            $proc.Kill($true)
            if (!$proc.WaitForExit(10000)) { throw "Could not stop $name." }
        }
    }
    if (Test-LocalDatabase) { Invoke-LocalDatabase stop }
}

function Wait-LocalEndpoint($process, [string]$url) {
    $until = (Get-Date).AddSeconds(100)
    while ((Get-Date) -lt $until) {
        if ($process.HasExited) { throw "Process exited before $url was ready." }
        try {
            $result = Invoke-WebRequest $url -TimeoutSec 4 -NoProxy
            if ($result.StatusCode -eq 200) { return }
        } catch { Start-Sleep -Milliseconds 500 }
    }
    throw "Timed out waiting for $url."
}

if (!(Test-Path "$db\PG_VERSION") -or !(Test-Path "$local\runtime-secrets.json")) {
    throw 'This PC needs the local demo database in backend\.local. See MANUAL_TESTING_AR.md.'
}
$lock = [IO.File]::Open("$local\launcher.lock",'OpenOrCreate','ReadWrite','None')
try {
    if ($Action -eq 'Stop') {
        Stop-LocalApp
        Write-Host 'Quran Circles stopped. Demo data preserved.'
        return
    }

    $server = Get-LocalProcess api
    $client = Get-LocalProcess web
    if (!$server -or !$client -or !(Test-LocalDatabase)) {
        if ($server -or $client) { Stop-LocalApp }
        $running = Test-LocalDatabase
        $ports = [Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
        foreach ($port in 4200,7143,$dbPort) {
            if ($port -in $ports -and !($port -eq $dbPort -and $running)) {
                throw "Port $port is in use. Close the other server and retry."
            }
        }
        Write-Host 'Building Quran Circles...'
        dotnet build $api --nologo -v quiet
        if ($LASTEXITCODE) { throw 'API build failed.' }
        if (!(Test-Path "$web\node_modules\@angular\cli\bin\ng.js")) { throw 'Run npm ci in frontend\admin first.' }
        $settings = Get-Content "$local\runtime-secrets.json" -Raw | ConvertFrom-Json
        try {
            if (!$running) { Invoke-LocalDatabase start }
            if (!(Test-LocalDatabase)) { throw 'Database is not running.' }
            $server = Start-LocalProcess api @{
                FilePath = (Get-Command dotnet).Source
                WorkingDirectory = $api
                ArgumentList = 'bin\Debug\net11.0\QuranCircles.Api.dll'
                Environment = @{
                    ASPNETCORE_ENVIRONMENT = 'Development'
                    DOTNET_ENVIRONMENT = 'Development'
                    ASPNETCORE_URLS = $apiUrl
                    Auth__WebOrigin = $origin
                    Auth__SigningKey = $settings.SigningKey
                    Auth__PreviousSigningKey = $settings.PreviousSigningKey
                    ConnectionStrings__QuranCircles = "Host=127.0.0.1;Port=$dbPort;Database=postgres;Username=probe_app;Password=$($settings.AppPassword)"
                    Firebase__CredentialsJson = ' '
                }
            }
            Wait-LocalEndpoint $server "$apiUrl/openapi/v1.json"
            Write-Host 'Starting Angular...'
            $client = Start-LocalProcess web @{
                FilePath = (Get-Process -Id $PID).Path
                WorkingDirectory = $web
                ArgumentList = '-NoProfile -File .\start-development.ps1'
            }
            Wait-LocalEndpoint $client "$origin/login"
        } catch {
            Stop-LocalApp
            throw
        }
    }
    Wait-LocalEndpoint $server "$apiUrl/openapi/v1.json"
    Wait-LocalEndpoint $client "$origin/api/v1/auth/csrf-token"
    Write-Host "Ready: $origin/login"
    if ($env:QC_NO_BROWSER -ne '1') { Start-Process "$origin/login" }
} finally {
    $lock.Dispose()
}

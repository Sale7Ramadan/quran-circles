#Requires -Version 7.4
[CmdletBinding()]
param([switch]$GoogleMirror)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$previousJava = $env:JAVA_HOME
$previousPath = $env:Path
Push-Location $PSScriptRoot
try {
    $jdk = @(
        $env:JAVA_HOME
        (Get-ChildItem "$env:LOCALAPPDATA\QuranCirclesTools" -Directory -Filter 'jdk-17*' -ErrorAction SilentlyContinue).FullName
        "$env:ProgramFiles\Android\Android Studio\jbr"
    ) | Where-Object { $_ -and (Test-Path -LiteralPath "$_\bin\javac.exe") } | Select-Object -First 1
    if (!$jdk) { throw 'Set JAVA_HOME to a JDK 17 installation.' }
    $env:JAVA_HOME = $jdk
    $env:Path = "$jdk\bin;$previousPath"
    $sdk = $env:ANDROID_HOME ?? $env:ANDROID_SDK_ROOT ?? "$env:LOCALAPPDATA\Android\Sdk"
    $tools = Get-ChildItem "$sdk\build-tools" -Directory |
        Where-Object { $_.Name -match '^\d+\.\d+\.\d+$' -and (Test-Path "$_\apksigner.bat") } |
        Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
    if (!$tools) { throw 'Android SDK build tools are required.' }

    $cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object {
        $_.Subject -eq 'CN=localhost' -and $_.NotAfter -gt (Get-Date) -and $_.NotBefore -le (Get-Date) -and
        $_.HasPrivateKey -and $_.Extensions.Oid.Value -contains '1.3.6.1.4.1.311.84.1.1'
    } | Sort-Object NotAfter -Descending | Select-Object -First 1
    if (!$cert) { throw 'Missing localhost ASP.NET Core development certificate.' }

    flutter.bat --no-version-check pub get --enforce-lockfile
    # Refresh Flutter's generated properties, including the version from pubspec.yaml.
    flutter.bat --no-version-check build apk --debug --config-only --no-pub
    $raw = New-Item -Type Directory -Force -Path 'build\phone-res\raw'
    [IO.File]::WriteAllBytes("$raw\localhost_dev.cer", $cert.RawData)
    $der = [Convert]::ToBase64String($cert.RawData)
    $defines = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("LOCAL_CERT_DER=$der"))
    $options = @('-Dorg.gradle.internal.http.socketTimeout=180000',
        '-Dorg.gradle.internal.http.connectionTimeout=60000','--console=plain','-PlocalPhone=true',"-Pdart-defines=$defines",
        '-Ptarget-platform=android-arm,android-arm64,android-x64',':app:assembleDebug')
    if ($GoogleMirror) { $options += @('--init-script','google-mirror.init.gradle') }
    Push-Location android
    try { & .\gradlew.bat @options } finally { Pop-Location }

    $output = Resolve-Path 'build\app\outputs\apk\debug\app-debug.apk'
    & "$tools\apksigner.bat" verify --verbose $output
    $dest = Join-Path $PSScriptRoot '..\..\QuranCircles.apk'
    Copy-Item -LiteralPath $output -Destination $dest -Force
    Get-FileHash -LiteralPath $dest -Algorithm SHA256
} finally {
    $env:JAVA_HOME = $previousJava
    $env:Path = $previousPath
    Pop-Location
}

#Requires -Version 7.4
# Run by the user, with one trusted Android phone connected over USB.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$apk = Join-Path $root 'QuranCircles.apk'
$sdk = $env:ANDROID_HOME ?? $env:ANDROID_SDK_ROOT ?? "$env:LOCALAPPDATA\Android\Sdk"
$adb = Join-Path $sdk 'platform-tools\adb.exe'
if (!(Test-Path -LiteralPath $adb)) { throw 'Android SDK platform-tools not found.' }

Write-Host 'وصّل هاتف Android واحداً بكابل بيانات واسمح بتصحيح USB لهذا الكمبيوتر.'
$state = & $adb -d get-state
if ($LASTEXITCODE -ne 0 -or $state -ne 'device') {
    throw 'افتح قفل الهاتف ووافق على رسالة تصحيح USB ثم شغّل Phone.cmd مجدداً.'
}
if (!(Test-Path -LiteralPath $apk)) {
    throw 'ملف QuranCircles.apk غير موجود في مجلد المشروع. أعد بناء نسخة الهاتف.'
}
$env:QC_NO_BROWSER = '1'
& "$root\Local.ps1" Start

# Reject an unrelated service on the phone port instead of silently replacing it.
$rules = & $adb -d reverse --list
if ($LASTEXITCODE) { throw 'Could not check USB forwarding.' }
$port = $rules | Where-Object { $_ -match '^\S+\s+tcp:7143\s+' }
if ($port -and $port -notmatch '\s+tcp:7143\s*$') { throw 'Phone port 7143 is already in use.' }
if (!$port) {
    & $adb -d reverse --no-rebind tcp:7143 tcp:7143
    if ($LASTEXITCODE) { throw 'USB forwarding failed.' }
}
Write-Host 'تم ربط الهاتف بالخادم المحلي. اترك الكابل موصولاً.'
$answer = Read-Host 'لتثبيت التطبيق أو تحديثه اكتب Y واضغط Enter. للربط فقط اضغط Enter'
if ($answer -eq 'Y') {
    & $adb -d install -r $apk
    if ($LASTEXITCODE) { throw 'تعذّر التثبيت. راجع رسالة Android أعلاه.' }
}
Write-Host 'افتح تطبيق حلقات القرآن على الهاتف.'

#Requires -Version 7.2
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/QuranCircles.Api'
$existing = dotnet user-secrets list --project $project
if ($LASTEXITCODE -ne 0) { throw 'Cannot read local User Secrets.' }

$values = @{}
foreach ($name in 'Auth:SigningKey', 'DevelopmentAdmin:Password') {
    if (!($existing -match ('^' + [regex]::Escape($name) + ' = '))) {
        $values[$name] = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    }
}
if ($values.Count) {
    $values | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Cannot initialize User Secrets.' }
}
Write-Host 'Local secrets ready. Existing values were preserved.'

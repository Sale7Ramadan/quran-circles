#Requires -Version 7.2
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3.0
Set-Location -LiteralPath $PSScriptRoot

# Reuse the ASP.NET development certificate. This script never changes OS trust.
dotnet dev-certs https --check --quiet
if ($LASTEXITCODE -ne 0) { throw 'Prepare the local ASP.NET development certificate before starting Angular.' }
$certificateDirectory = Join-Path $PSScriptRoot '.certs'
New-Item -ItemType Directory -Path $certificateDirectory -Force | Out-Null
$certificatePath = Join-Path $certificateDirectory 'localhost.pem'
$keyPath = Join-Path $certificateDirectory 'localhost.key'
dotnet dev-certs https --export-path $certificatePath --format Pem --no-password --quiet
if ($LASTEXITCODE -ne 0) { throw 'Unable to export the local development certificate.' }

# Trust this development certificate in the proxy's Node process; keep TLS validation enabled.
$env:NODE_EXTRA_CA_CERTS = $certificatePath
$env:NG_CLI_ANALYTICS = 'false'
node node_modules/@angular/cli/bin/ng.js serve --host localhost --port 4200 --ssl --ssl-cert $certificatePath --ssl-key $keyPath --proxy-config proxy.conf.json
exit $LASTEXITCODE

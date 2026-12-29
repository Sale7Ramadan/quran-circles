[CmdletBinding()]
param([Parameter(Mandatory)][string]$SchemaSql)
$ErrorActionPreference='Stop'
if (!$IsWindows) { throw 'This integration test requires Windows and PostgreSQL 16.' }
$PSNativeCommandUseErrorActionPreference=$true
$base=Join-Path $PSScriptRoot '../..'
$api=Join-Path $PSScriptRoot '../src/QuranCircles.Api'
$windowsPg='C:/Program Files/PostgreSQL/16/bin'
$psql="$windowsPg/psql.exe"
$initdb="$windowsPg/initdb.exe"
$pgctl="$windowsPg/pg_ctl.exe"
$tempdir=Join-Path ([IO.Path]::GetTempPath()) ('Library-isolated-'+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $tempdir|Out-Null
$cluster=Join-Path $tempdir 'db'
function PrivateValue {[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))}
function LocalPort {$listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$listener.Start();$port=$listener.LocalEndpoint.Port;$listener.Stop();$port}
function Sql([string]$query){$query | & $psql -X -qAt -v ON_ERROR_STOP=1}
$environmentNames=@('PGUSER','PGHOST','PGPORT','PGDATABASE','PGCLIENTENCODING','PGPASSWORD','PROBE_LOGIN','DOTNET_ENVIRONMENT','ASPNETCORE_ENVIRONMENT','DOTNET_CLI_HOME','DOTNET_CLI_TELEMETRY_OPTOUT','ConnectionStrings__QuranCircles','Auth__SigningKey','Auth__PreviousSigningKey','DevelopmentAdmin__Password','ASPNETCORE_URLS','Auth__WebOrigin','FileStorage__RootPath','Firebase__CredentialsJson')
$previousEnvironment=@{}
foreach($name in $environmentNames){$previousEnvironment[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
$env:PGUSER='postgres';$env:PGHOST='127.0.0.1';$env:PGPORT=LocalPort;$env:PGDATABASE='postgres';$env:PGCLIENTENCODING='UTF8'
$env:PGPASSWORD=PrivateValue
$env:PROBE_LOGIN=PrivateValue
$env:DOTNET_ENVIRONMENT='Development';$env:ASPNETCORE_ENVIRONMENT='Development'
$env:DOTNET_CLI_HOME=Join-Path $tempdir 'dotnet-cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:ConnectionStrings__QuranCircles="Host=127.0.0.1;Port=$env:PGPORT;Username=probe_app;Password=$env:PROBE_LOGIN;Database=postgres"
$env:Auth__SigningKey=PrivateValue;$env:Auth__PreviousSigningKey=PrivateValue
$adminPassword=PrivateValue;$env:DevelopmentAdmin__Password=$adminPassword
$origin="https://localhost:$(LocalPort)"
$env:ASPNETCORE_URLS=$origin;$env:Auth__WebOrigin=$origin
$env:FileStorage__RootPath=Join-Path $tempdir 'storage'
$env:Firebase__CredentialsJson=' '
$dbStarted=$false;$apiProc=$null;$checks=0;$requests=0
function Check([bool]$condition,[string]$name){if(!$condition){throw "FAIL: $name"};$script:checks++;Write-Output "PASS: $name"}
function NewClient {
  $handler=[Net.Http.HttpClientHandler]::new();$handler.CookieContainer=[Net.CookieContainer]::new()
  $client=[Net.Http.HttpClient]::new($handler);$client.BaseAddress=[Uri]$origin;$client.Timeout=[TimeSpan]::FromSeconds(35);return $client
}
function Send($client,[string]$method,[string]$route,[int]$status,$body=$null,[string]$access='',[string]$csrf=''){
  $request=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),$route)
  $request.Headers.Add('Origin',$origin);$request.Headers.Add('Sec-Fetch-Site','same-origin')
  if($access){$request.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$access)}
  if($csrf){$request.Headers.Add('X-CSRF-Token',$csrf)}
  if($null-ne $body){$request.Content=[Net.Http.StringContent]::new(($body|ConvertTo-Json -Compress -Depth 6),[Text.Encoding]::UTF8,'application/json')}
  $response=$client.SendAsync($request).GetAwaiter().GetResult()
  if([int]$response.StatusCode-ne $status){throw "HTTP $method $route expected $status, got $([int]$response.StatusCode) $($response.Content.ReadAsStringAsync().GetAwaiter().GetResult())"}
  $script:requests++;if($status-eq 204){return}
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if([string]::IsNullOrWhiteSpace($text)){return}
  return $text|ConvertFrom-Json
}
$sa=$null;$managerClient=$null;$guest=$null
try{
  $env:PGPASSWORD|Set-Content -LiteralPath "$tempdir/private-init" -Encoding ascii
  try{& $initdb -D $cluster -U postgres -A scram-sha-256 --pwfile="$tempdir/private-init" -E UTF8 --no-locale --no-sync | Out-Null}finally{Remove-Item -LiteralPath "$tempdir/private-init"}
  $ctl=Start-Process $pgctl -ArgumentList @('-D',('"'+$cluster+'"'),'-l',('"'+$tempdir+'/postgres.log"'),'-o',('"-p '+$env:PGPORT+' -h 127.0.0.1"'),'-w','start') -WindowStyle Hidden -PassThru
  if(!$ctl.WaitForExit(30000) -or $ctl.ExitCode){throw 'Database startup failed'}
  $dbStarted=$true
  if((Sql 'SHOW data_directory').Replace('\','/')-ne $cluster.Replace('\','/')){throw 'Unexpected database target'}
  Sql "\getenv pw PROBE_LOGIN
CREATE ROLE probe_app LOGIN PASSWORD :'pw';"
  $grantFiles=Get-ChildItem -LiteralPath "$base/backend/database" -Filter '*-grants.sql'|Select-Object -ExpandProperty FullName
  $sqlArgs=@('-X','-q','-v','ON_ERROR_STOP=1','-v','app_role=probe_app','-1','-f',$SchemaSql)
  foreach($file in $grantFiles){$sqlArgs+=@('-f',$file)}
  & $psql @sqlArgs > "$tempdir/schema.log" 2>&1
  Check ((Sql 'SELECT count(*) FROM "AspNetUsers"')-eq 0) 'isolated database starts empty'
  Push-Location $api
  try{& dotnet bin/Debug/net11.0/QuranCircles.Api.dll bootstrap-superadmin > "$tempdir/bootstrap.log" 2>&1}finally{Pop-Location}
  $dll=Join-Path $api 'bin/Debug/net11.0/QuranCircles.Api.dll'
  $apiProc=Start-Process -FilePath (Get-Command dotnet).Source -WorkingDirectory $api -ArgumentList @($dll) -RedirectStandardOutput "$tempdir/api.log" -RedirectStandardError "$tempdir/api.err" -PassThru -WindowStyle Hidden
  for($i=0;$i-lt 100;$i++){if($apiProc.HasExited){throw 'API stopped'};if((Get-Content -Raw "$tempdir/api.log" -ErrorAction SilentlyContinue)-match 'Now listening'){break};Start-Sleep -Milliseconds 150}
  $sa=NewClient;$csrf=(Send $sa GET '/api/v1/auth/csrf-token' 200).token
  $token=(Send $sa POST '/api/v1/auth/login' 200 @{userName='admin';password=$adminPassword} '' $csrf).accessToken
  Check ([bool]$token) 'web login using test-only admin'

  $mosque=Send $sa POST '/api/v1/mosques' 201 @{name='جامع النور';isActive=$true} $token
  $path="/api/v1/mosques/$($mosque.id)"
  $mp=PrivateValue
  $manager=Send $sa POST '/api/v1/mosque-admins' 201 @{userName='library.manager';password=$mp} $token
  $null=Send $sa POST "$path/admins" 201 @{userId=$manager.id} $token
  $managerClient=NewClient;$mc=(Send $managerClient GET '/api/v1/auth/csrf-token' 200).token
  $mt=(Send $managerClient POST '/api/v1/auth/login' 200 @{userName=$manager.userName;password=$mp} '' $mc).accessToken
  $admin='/api/v1/admin/library'
  $public='/api/v1/library'
  function Manage($method,$route,$status=200,$body=$null) {
    Send $sa $method "$admin/$route" $status $body $token
  }
  function Visit($route,$status=200) { Send $guest GET "$public/$route" $status }
  $guest=NewClient
  $schema=Send $guest GET "/openapi/v1.json" 200
  Check ($null -ne $schema.paths."/api/v1/library/contents" -and $null -ne $schema.paths."/api/v1/admin/library/contents") "OpenAPI includes both library surfaces"
  $null=Send $guest GET "$admin/contents" 401
  $null=Send $managerClient GET "$admin/categories" 403 $null $mt
  $null=Send $managerClient POST "$admin/categories" 403 @{name='مرفوض';displayOrder=1} $mt
  $null=Manage POST categories 400 @{name='   ';displayOrder=1}
  $category=Manage POST categories 201 @{name='التجويد';description='تمارين';displayOrder=1}
  $cid=$category.id
  $category=Manage PATCH "categories/$cid" 200 @{description=$null;version=$category.version}
  Check ($null -eq $category.description -and $category.name -eq 'التجويد') 'partial PATCH clears nullable field only'
  $draft=@{categoryId=$cid;title='أحكام النون';displayOrder=2}
  $null=Manage POST contents 400 ($draft+@{isPublished=$true})
  $lesson=Manage POST contents 201 $draft
  $second=Manage POST contents 201 @{categoryId=$cid;title='المدود';displayOrder=1}
  $path="contents/$($lesson.id)"
  $null=Manage DELETE "categories/$cid" 409 @{version=$category.version}
  $null=Manage PATCH $path 400 @{version=$lesson.version;isPublished=$true}
  $lesson=Manage PATCH $path 200 @{version=$lesson.version;description='النون الساكنة'}
  $first=Manage POST "$path/sections" 201 @{title='الإظهار';body='نص أول';contentVersion=$lesson.version;displayOrder=1}
  $null=Manage POST "$path/publish" 409 @{version=$lesson.version}
  $lesson=Manage GET $path
  $next=Manage POST "$path/sections" 201 @{title='الإدغام';contentVersion=$lesson.version;displayOrder=2}
  $other=Manage POST "contents/$($second.id)/sections" 201 @{title='المد';contentVersion=$second.version;displayOrder=1}
  $section="sections/$($first.id)"
  $first=Manage PATCH $section 200 @{body="نص ثان";version=$first.version}
  $lesson=Manage GET $path
  $null=Manage PUT "$path/sections/order" 400 @{contentVersion=$lesson.version;sectionIds=@($first.id,$first.id)}
  $null=Manage PUT "$path/sections/order" 400 @{contentVersion=$lesson.version;sectionIds=@($first.id,$other.id)}
  $null=Manage PUT "$path/sections/order" 400 @{contentVersion=$lesson.version;sectionIds=@($first.id)}
  Manage PUT "$path/sections/order" 204 @{contentVersion=$lesson.version;sectionIds=@($next.id,$first.id)}
  $null=Manage DELETE $section 409 @{version=$first.version}
  $lesson=Manage GET $path
  Check (!$lesson.isPublished -and (Manage GET "$path/sections")[0].id -eq $next.id) 'admin preview and atomic ordering'
  $null=Visit 'contents?pageSize=101' 400
  $null=Manage PATCH $path 400 @{version=$lesson.version;displayOrder=-1}
  $null=Manage PATCH $path 400 @{version=$lesson.version;title="   "}
  $null=Manage PATCH $path 400 @{version=$lesson.version;categoryId=$null}
  $null=Manage PATCH $path 400 @{version=$lesson.version}
  $null=Manage POST "$path/publish" 400 @{version=0}
  $null=Visit "sections/$($other.id)" 404
  $null=Visit 'contents?page=0' 400
  $null=Visit 'contents?page=2147483647' 400
  Check ((Visit 'contents?isAdmin=true').totalCount -eq 0) 'no drafts via query string'
  $missing=Visit "contents/$([guid]::NewGuid())" 404
  function Hidden {
    foreach ($route in @($path,"$path/sections",$section)){
      $failure=Visit $route 404
      Check ($failure.title -eq $missing.title -and $failure.code -eq 'NOT_FOUND') "unavailable $route"
    }
  }
  Hidden
  $lesson=Manage POST "$path/publish" 200 @{version=$lesson.version}
  $null=Visit "sections/$($other.id)" 404
  $result=Visit "categories/$cid/contents?search=النون&pageSize=1"
  Check ($result.totalCount -eq 1 -and $result.items[0].id -eq $lesson.id) 'public search and pagination'
  Check ((Visit $path).psobject.Properties.Name -notcontains 'version') 'public DTO'
  Check ((Visit $section).body -eq 'نص ثان' -and (Visit "$path/sections")[0].id -eq $next.id) 'section detail and sorted list'
  Check ((Manage GET 'contents?isPublished=false').totalCount -eq 1) 'admin draft filter'
  $category=Manage PATCH "categories/$cid" 200 @{version=$category.version;isActive=$false}
  Hidden
  $null=Visit "categories/$cid/contents" 404
  Check ((Visit 'contents').totalCount -eq 0 -and (Manage GET $path).isPublished) 'inactive category hides lessons without mutating publication'
  $category=Manage PATCH "categories/$cid" 200 @{version=$category.version;isActive=$true}
  Check ((Visit 'contents').totalCount -eq 1 -and (Visit $path).id -eq $lesson.id) 'only published items return after activation'
  $lesson=Manage POST "$path/unpublish" 200 @{version=$lesson.version}
  Hidden
  Sql 'REVOKE INSERT ON "AuditLogs" FROM probe_app;'
  try {
    $null=Manage POST "$path/publish" 500 @{version=$lesson.version}
    Check (!(Manage GET $path).isPublished) 'audit failure rolls back publication'
  } finally { Sql 'GRANT INSERT ON "AuditLogs" TO probe_app;' }
  $first=(Manage GET "$path/sections")[1]
  Manage DELETE $section 204 @{version=$first.version}
  $lesson=Manage GET $path
  Manage DELETE $path 204 @{version=$lesson.version}
  $second=Manage GET "contents/$($second.id)"
  Manage DELETE "contents/$($second.id)" 204 @{version=$second.version}
  Manage DELETE "categories/$cid" 204 @{version=$category.version}
  Check ((Sql 'SELECT count(*) FROM "EducationalSections"') -eq 0) 'sections deleted with parent'
  Check ((Sql 'SELECT count(DISTINCT "Action") FROM "AuditLogs" WHERE "Action" BETWEEN 64 AND 75') -eq 12) 'all library actions audited'
  . "$PSScriptRoot/library-media-checks.ps1"
  Write-Output "PASS: $checks assertions and $requests HTTPS checks"
} finally {
  foreach($client in @($sa,$managerClient,$guest)){if($client){$client.Dispose()}}
  if($apiProc -and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){
    $stop=Start-Process $pgctl -ArgumentList @('-D',('"'+$cluster+'"'),'-m','fast','-w','stop') -WindowStyle Hidden -PassThru
    $null=$stop.WaitForExit(30000)
  }
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

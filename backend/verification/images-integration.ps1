[CmdletBinding()]
param([Parameter(Mandatory)][string]$SchemaSql)
$ErrorActionPreference='Stop'
if (!$IsWindows) { throw 'This integration test requires Windows AMSI, System.Drawing and PostgreSQL 16.' }
$PSNativeCommandUseErrorActionPreference=$true
$base=Join-Path $PSScriptRoot '../..'
$api=Join-Path $PSScriptRoot '../src/QuranCircles.Api'
$windowsPg='C:/Program Files/PostgreSQL/16/bin'
$psql="$windowsPg/psql.exe"
$initdb="$windowsPg/initdb.exe"
$pgctl="$windowsPg/pg_ctl.exe"
$tempdir=Join-Path ([IO.Path]::GetTempPath()) ('Images-isolated-'+[guid]::NewGuid().ToString('N').Substring(0,8))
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
$dbStarted=$false;$apiProc=$null;$checks=0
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
  if($status-eq 204){return}
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if([string]::IsNullOrWhiteSpace($text)){return}
  return $text|ConvertFrom-Json
}
$sa=$null;$managerClient=$null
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
  $manager=Send $sa POST '/api/v1/mosque-admins' 201 @{userName='images.manager';password=$mp} $token
  $null=Send $sa POST "$path/admins" 201 @{userId=$manager.id} $token
  $managerClient=NewClient;$mc=(Send $managerClient GET '/api/v1/auth/csrf-token' 200).token
  $mt=(Send $managerClient POST '/api/v1/auth/login' 200 @{userName=$manager.userName;password=$mp} '' $mc).accessToken
  $permissions=Send $managerClient GET '/api/v1/education-levels/permissions' 200 $null $mt
  Check $permissions.canWrite 'sole-mosque administrator can manage education entries'
  $level=Send $managerClient POST '/api/v1/education-levels' 201 @{name='تحصيل الاختبار';displayOrder=15} $mt $mc
  $levelPath="/api/v1/education-levels/$($level.id)"
  $level=Send $managerClient PATCH $levelPath 200 @{name='تحصيل محدث';version=$level.version} $mt $mc
  Check ($level.name -eq 'تحصيل محدث') 'manager can rename an existing database entry'
  $null=Send $managerClient DELETE $levelPath 403 @{version=$level.version} $mt $mc
  $other=Send $sa POST '/api/v1/mosques' 201 @{name='جامع آخر';isActive=$true} $token
  $permissions=Send $managerClient GET '/api/v1/education-levels/permissions' 200 $null $mt
  Check (!$permissions.canWrite) 'shared education dictionary remains read-only for MosqueAdmin'
  $null=Send $managerClient PATCH $levelPath 403 @{name='ممنوع';version=$level.version} $mt $mc
  $null=Send $managerClient POST '/api/v1/education-levels' 403 @{name='ممنوع';displayOrder=16} $mt $mc

  $tp='password1'
  $teacher=Send $sa POST "$path/teachers" 201 @{userName='images.teacher';password=$tp;fullName='عمر الخطيب';gender=1} $token

  function ImageRequest($method,$route,$version,$status,$access=$token,$data=$png,$count=1,$mime='image/png',$name='logo.png'){
    $req=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),$route)
    try {
      if($access){$req.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$access)}
      if($version){$req.Headers.Add('X-Record-Version',[string]$version)}
      if($method -eq 'PUT'){
        $req.Content=[Net.Http.MultipartFormDataContent]::new()
        for($i=0;$i -lt $count;$i++){
          $part=[Net.Http.ByteArrayContent]::new($data)
          $part.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new($mime)
          $req.Content.Add($part,'file',$name)
        }
      }
      $res=$sa.SendAsync($req).GetAwaiter().GetResult()
      try {
        if([int]$res.StatusCode -ne $status){throw "$method $route expected $status got $([int]$res.StatusCode)"}
        $script:checks++
        if($status -ne 200){return}
        if($method -eq 'GET'){
          if(!$res.Headers.CacheControl.NoStore -or $res.Content.Headers.ContentType.MediaType -ne 'image/webp'){throw 'Unsafe response'}
          return ,$res.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
        }
        $json=$res.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        if($json -match 'logoPath|profileImagePath|\.webp'){throw 'Leaked storage reference'}
        return $json|ConvertFrom-Json
      } finally {$res.Dispose()}
    } finally {$req.Dispose()}
  }
  function FixtureImage($width,$height,$format){
    $pixels=[Drawing.Bitmap]::new($width,$height)
    $stream=[IO.MemoryStream]::new()
    try{
      $pixels.SetPixel(0,0,[Drawing.Color]::DarkGreen)
      $pixels.Save($stream,$format)
      return ,$stream.ToArray()
    }finally{$pixels.Dispose();$stream.Dispose()}
  }
  $png=FixtureImage 1200 600 ([Drawing.Imaging.ImageFormat]::Png)
  $jpg=FixtureImage 150 150 ([Drawing.Imaging.ImageFormat]::Jpeg)
  $logo="$path/logo"
  $photo="$path/teachers/$($teacher.id)/photo"
  ImageRequest GET $logo $null 401 ''
  ImageRequest GET $logo $null 404
  ImageRequest PUT $logo $null 400
  ImageRequest PUT $logo $mosque.version 400 $token $png 2
  ImageRequest PUT $logo $mosque.version 415 $token $png 1 image/jpeg
  ImageRequest PUT $logo $mosque.version 415 $token $png 1 image/png 'fake.svg'
  ImageRequest PUT $logo $mosque.version 415 $token $jpg
  ImageRequest PUT $logo $mosque.version 400 $token $png[0..30]
  ImageRequest PUT $logo $mosque.version 413 $token ([byte[]]::new(5242881))
  ImageRequest PUT $logo $mosque.version 400 $token (FixtureImage 4100 1 ([Drawing.Imaging.ImageFormat]::Png))
  ImageRequest PUT "/api/v1/mosques/$($other.id)/logo" $other.version 404 $mt
  $saved=ImageRequest PUT $logo $mosque.version 200 $mt
  Check ($saved.hasLogo -and $saved.version -ne $mosque.version) 'logo visible and version advanced'
  $learnerClient=NewClient
  try {
    $learnerCsrf=(Send $learnerClient GET '/api/v1/auth/csrf-token' 200).token
    $teacherToken=(Send $learnerClient POST '/api/v1/auth/login' 200 @{userName=$teacher.userName;password=$tp} '' $learnerCsrf).accessToken
    $null=ImageRequest GET $logo $null 200 $teacherToken
    ImageRequest PUT $logo $saved.version 403 $teacherToken
    $otherPath="/api/v1/mosques/$($other.id)"
    $outsider=Send $sa POST "$otherPath/teachers" 201 @{userName='images.outsider';password=$tp;fullName='معلم الجامع الآخر';gender=1} $token
    $outsideToken=(Send $learnerClient POST '/api/v1/auth/login' 200 @{userName=$outsider.userName;password=$tp} '' $learnerCsrf).accessToken
    ImageRequest GET $logo $null 404 $outsideToken
    $learner=Send $sa POST "$path/students" 201 @{userName='images.student';password=$tp;fullName='طالب الاختبار';fatherName='الأب';motherName='الأم';gender=1;birthYear=2012;educationLevelId=$level.id} $token
    $studentToken=(Send $learnerClient POST '/api/v1/auth/login' 200 @{userName=$learner.userName;password=$tp} '' $learnerCsrf).accessToken
    $null=ImageRequest GET $logo $null 200 $studentToken
    $guardian=Send $sa POST "$path/guardians" 201 @{userName='images.guardian';password=$tp;fullName='ولي الاختبار';phoneNumber='123';studentId=$learner.id;relationshipConfirmed=$true} $token
    $guardianToken=(Send $learnerClient POST '/api/v1/auth/login' 200 @{userName=$guardian.guardian.userName;password=$tp} '' $learnerCsrf).accessToken
    $null=ImageRequest GET $logo $null 200 $guardianToken
    Check ($null -ne $guardianToken) 'teachers, students and guardians can read their mosque logo'
  } finally { $learnerClient.Dispose() }
  $webp=ImageRequest GET $logo $null 200 $mt
  Check ([Text.Encoding]::ASCII.GetString($webp,0,4) -eq 'RIFF' -and [Text.Encoding]::ASCII.GetString($webp,12,4) -eq 'VP8L') 'lossless private WebP'
  $bits=[BitConverter]::ToUInt32($webp,21)
  Check (($bits -band 16383) -eq 511 -and (($bits -shr 14) -band 16383) -eq 255) '1200 x 600 becomes 512 x 256'
  ImageRequest DELETE $logo $mosque.version 409
  ImageRequest PUT $logo $mosque.version 409
  $dir=Join-Path $env:FileStorage__RootPath 'mosques/logos'
  $initial=(Get-ChildItem $dir -Filter *.webp).FullName
  Sql 'REVOKE INSERT ON "AuditLogs" FROM probe_app;'
  try {
    ImageRequest PUT $logo $saved.version 500
    $oldBytes=ImageRequest GET $logo $null 200
    Check ((Test-Path $initial) -and @(Get-ChildItem $dir -Filter *.webp).Count -eq 1 -and
        [Convert]::ToBase64String($oldBytes) -eq [Convert]::ToBase64String($webp)) 'failed replacement preserves original bytes and key'
  } finally { Sql 'GRANT INSERT ON "AuditLogs" TO probe_app;' }
  $updated=ImageRequest PUT $logo $saved.version 200 $token $webp 1 image/webp 'image.webp'
  Check (!(Test-Path $initial) -and @(Get-ChildItem $dir -Filter *.webp).Count -eq 1) 'replace removes old key after commit'
  $null=ImageRequest DELETE $logo $updated.version 200 $mt
  ImageRequest GET $logo $null 404
  Check (@(Get-ChildItem $dir -Filter *.webp).Count -eq 0) 'delete removes file'
  $woman=Send $sa POST "$path/teachers" 201 @{userName='images.teacher2';password=(PrivateValue);fullName='معلمة';gender=2} $token
  ImageRequest PUT "$path/teachers/$($woman.id)/photo" $woman.version 400
  $first=ImageRequest PUT $photo $teacher.version 200 $mt $jpg 1 image/jpeg 'photo.jpg'
  Check ($first.hasPhoto -and $first.version -ne $teacher.version) 'teacher account version advances'
  $null=ImageRequest GET $photo $null 200 $mt
  ImageRequest DELETE $photo $teacher.version 409 $mt
  $null=Send $sa POST "/api/v1/mosques/$($other.id)/teachers/link" 201 @{userName='images.teacher';relationshipConfirmed=$true} $token
  ImageRequest PUT $photo $first.version 403 $mt
  ImageRequest DELETE $photo $first.version 403 $mt
  ImageRequest GET "/api/v1/mosques/$($other.id)/teachers/$($teacher.id)/photo" $null 404 $mt
  ImageRequest PUT $photo $first.version 403 $mt ([byte[]](0,1,2))
  $second=ImageRequest DELETE $photo $first.version 200
  Check (!$second.hasPhoto) 'SuperAdmin can clear a shared teacher photo'
  ImageRequest GET $photo $null 404
  Check ((Sql 'SELECT count(*) FROM "AuditLogs" WHERE "NewValues"::text LIKE ''%logoAction%'' OR "NewValues"::text LIKE ''%photoAction%''') -eq 5) 'only committed image mutations audited'
  # Force a transaction failure on this isolated database only, after image processing.
  Sql 'REVOKE INSERT ON "AuditLogs" FROM probe_app;'
  try {
    ImageRequest PUT $photo $second.version 500
    Check (@(Get-ChildItem "$env:FileStorage__RootPath/teachers/photos" -Filter *.webp).Count -eq 0) 'rollback removes the unlinked file'
    ImageRequest GET $photo $null 404
  } finally { Sql 'GRANT INSERT ON "AuditLogs" TO probe_app;' }
  Check (@(Get-ChildItem "$env:FileStorage__RootPath/temp/uploads" -Filter *.part).Count -eq 0) 'no temporary outputs left'
  Write-Output "PASS: $checks checks on isolated PostgreSQL"
} finally {
  foreach($client in @($sa,$managerClient)){if($client){$client.Dispose()}}
  if($apiProc -and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){
    $stop=Start-Process $pgctl -ArgumentList @('-D',('"'+$cluster+'"'),'-m','fast','-w','stop') -WindowStyle Hidden -PassThru
    $null=$stop.WaitForExit(30000)
  }
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

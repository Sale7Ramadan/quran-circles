[CmdletBinding()]
param([Parameter(Mandatory)][string]$SchemaSql)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$base=Join-Path $PSScriptRoot '../..'
$api=Join-Path $PSScriptRoot '../src/QuranCircles.Api'
$windowsPg='C:/Program Files/PostgreSQL/16/bin'
$linuxPg='/usr/lib/postgresql/16/bin'
$pg=if(Test-Path "$windowsPg/psql.exe"){$windowsPg}elseif(Test-Path "$linuxPg/psql"){$linuxPg}else{throw 'PostgreSQL 16 binaries were not found'}
$psql=if($IsWindows){"$pg/psql.exe"}else{"$pg/psql"}
$initdb=if($IsWindows){"$pg/initdb.exe"}else{"$pg/initdb"}
$pgctl=if($IsWindows){"$pg/pg_ctl.exe"}else{"$pg/pg_ctl"}
$tempdir=Join-Path ([IO.Path]::GetTempPath()) ('Devices-'+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $tempdir|Out-Null
$cluster=Join-Path $tempdir 'db'
function PrivateValue {[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))}
function LocalPort {$listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$listener.Start();$port=$listener.LocalEndpoint.Port;$listener.Stop();$port}
function Sql([string]$query){$query | & $psql -X -qAt -v ON_ERROR_STOP=1}
$environmentNames=@('PGUSER','PGHOST','PGPORT','PGDATABASE','PGCLIENTENCODING','PGPASSWORD','PROBE_LOGIN','DOTNET_ENVIRONMENT','ASPNETCORE_ENVIRONMENT','DOTNET_CLI_HOME','DOTNET_CLI_TELEMETRY_OPTOUT','ConnectionStrings__QuranCircles','Auth__SigningKey','Auth__PreviousSigningKey','DevelopmentAdmin__Password','ASPNETCORE_URLS','Auth__WebOrigin')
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
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if([int]$response.StatusCode-ne $status){throw "HTTP $method $route expected $status, got $([int]$response.StatusCode) $text"}
  if($status-eq 204){if(-not [string]::IsNullOrWhiteSpace($text)){throw "HTTP $method $route returned a body on 204"};return}
  if([string]::IsNullOrWhiteSpace($text)){return}
  return $text|ConvertFrom-Json
}
$sa=$null;$guardianClient=$null;$secondClient=$null;$studentClient=$null;$teacherClient=$null;$anon=$null
try{
  $env:PGPASSWORD|Set-Content -LiteralPath "$tempdir/private-init" -Encoding ascii
  try{& $initdb -D $cluster -U postgres -A scram-sha-256 --pwfile="$tempdir/private-init" -E UTF8 --no-locale --no-sync | Out-Null}finally{Remove-Item -LiteralPath "$tempdir/private-init"}
  if ($IsWindows) {
    # As in the attendance fixture, avoid keeping the PowerShell pipeline open in postgres.
    $argsPg=@('-D',('"'+$cluster+'"'),'-l',('"'+$tempdir+'/postgres.log"'),'-o',('"-p '+$env:PGPORT+' -h 127.0.0.1"'),'-w','start')
    $controller=Start-Process -FilePath $pgctl -WindowStyle Hidden -ArgumentList $argsPg -PassThru
    $controller.WaitForExit()
    if($controller.ExitCode -ne 0){throw 'Isolated PostgreSQL failed to start'}
  } else {
    & $pgctl -D $cluster -l "$tempdir/postgres.log" -o "-p $($env:PGPORT) -h 127.0.0.1 -k $tempdir" -w start | Out-Null
  }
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
  $apiProc=Start-Process -FilePath (Get-Command dotnet).Source -WorkingDirectory $api -ArgumentList @($dll) -RedirectStandardOutput "$tempdir/api.log" -RedirectStandardError "$tempdir/api.err" -PassThru -NoNewWindow
  for($i=0;$i-lt 100;$i++){if($apiProc.HasExited){throw 'API stopped'};if((Get-Content -Raw "$tempdir/api.log" -ErrorAction SilentlyContinue)-match 'Now listening'){break};Start-Sleep -Milliseconds 150}
  $sa=NewClient;$csrf=(Send $sa GET '/api/v1/auth/csrf-token' 200).token
  $token=(Send $sa POST '/api/v1/auth/login' 200 @{userName='admin';password=$adminPassword} '' $csrf).accessToken
  Check ([bool]$token) 'web login using test-only admin'

  $mosque=Send $sa POST '/api/v1/mosques' 201 @{name='جامع تسجيل الأجهزة';isActive=$true} $token
  $path="/api/v1/mosques/$($mosque.id)"
  $education=(Send $sa GET '/api/v1/education-levels' 200 $null $token)[0]
  $tp=PrivateValue
  $teacher=Send $sa POST "$path/teachers" 201 @{userName='device.teacher';password=$tp;fullName='معلم الأجهزة';gender=1} $token
  $sp=PrivateValue
  $student=Send $sa POST "$path/students" 201 @{userName='device.student';password=$sp;fullName='طالب الأجهزة';fatherName='أب';motherName='أم';gender=1;birthYear=2010;educationLevelId=$education.id} $token
  $gp=PrivateValue
  $link=Send $sa POST "$path/guardians" 201 @{userName='device.guardian';password=$gp;fullName='ولي الأجهزة';phoneNumber='000';studentId=$student.id;relationshipConfirmed=$true} $token
  $circle=Send $sa POST "$path/circles" 201 @{name='حلقة الأجهزة';gender=1;schedules=@()} $token
  $cp="$path/circles/$($circle.id)"
  $null=Send $sa PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$teacher.id} $token
  $circle=Send $sa GET $cp 200 $null $token
  $week=@(0..6|ForEach-Object {@{dayOfWeek=$_;startTime='00:01:00';endTime='23:59:00'}})
  $null=Send $sa PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week} $token
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/activate" 204 @{version=$circle.version} $token
  $null=Send $sa POST "$path/students/$($student.id)/enrollments" 201 @{circleId=$circle.id} $token
  Sql 'UPDATE "TeacherMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "StudentMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "CircleTeachers" SET "AssignedAt"=now()-interval ''4 days''; UPDATE "StudentEnrollments" SET "EnrolledAt"=now()-interval ''3 days'';'

  $null=Send $sa PUT '/api/v1/devices/current' 403 @{fid='admin-fid'} $token
  $studentClient=NewClient;$sc=(Send $studentClient GET '/api/v1/auth/csrf-token' 200).token
  $st=(Send $studentClient POST '/api/v1/auth/login' 200 @{userName='device.student';password=$sp} '' $sc).accessToken
  $null=Send $studentClient PUT '/api/v1/devices/current' 403 @{fid='student-fid'} $st
  $teacherClient=NewClient;$tc=(Send $teacherClient GET '/api/v1/auth/csrf-token' 200).token
  $tt=(Send $teacherClient POST '/api/v1/auth/login' 200 @{userName='device.teacher';password=$tp} '' $tc).accessToken
  $null=Send $teacherClient PUT '/api/v1/devices/current' 403 @{fid='teacher-fid'} $tt
  $anon=NewClient
  $null=Send $anon PUT '/api/v1/devices/current' 401 @{fid='anon-fid'}
  Check ($true) 'admin student teacher and anonymous callers cannot register a device'

  $guardianClient=NewClient;$gc=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $gt=(Send $guardianClient POST '/api/v1/auth/login' 200 @{userName='device.guardian';password=$gp;deviceName='هاتف الولي'} '' $gc).accessToken
  $null=Send $guardianClient PUT '/api/v1/devices/current' 400 @{fid=''} $gt
  $null=Send $guardianClient PUT '/api/v1/devices/current' 400 @{fid='guardian-fid';userId='00000000-0000-0000-0000-000000000001'} $gt
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-a'} $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 1) 'guardian registers one active device for the current session'
  Check ((Sql 'SELECT "DeviceName" FROM "UserDevices" WHERE "IsActive"')-eq 'هاتف الولي') 'device name comes from the session rather than the request'
  $firstId=Sql 'SELECT "Id" FROM "UserDevices" WHERE "IsActive"'
  $seen=Sql 'SELECT "LastSeenAt" FROM "UserDevices" WHERE "IsActive"'
  Start-Sleep -Milliseconds 20
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-a'} $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices"')-eq 1 -and (Sql 'SELECT "Id" FROM "UserDevices" WHERE "IsActive"')-eq $firstId) 'repeat PUT with the same FID keeps the same registration'
  Check ((Sql 'SELECT "LastSeenAt" FROM "UserDevices" WHERE "IsActive"')-ge $seen) 'repeat PUT refreshes LastSeenAt'
  $created=Send $sa POST "$path/students/$($student.id)/recitations" 201 @{rating=2;juzNumber=1;fromPage=1;toPage=2} $token
  Check ((Sql 'SELECT count(*) FROM "NotificationOutbox"')-eq 1) 'education write stages one outbox task for the registered device'
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-b'} $gt
  Check ((Sql "SELECT count(*) FROM `"UserDevices`" WHERE `"Id`"='$firstId' AND NOT `"IsActive`" AND `"FirebaseInstallationId`" IS NULL")-eq 1) 'FID change disables the previous registration and clears its FID'
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive" AND "FirebaseInstallationId"=''guardian-fid-b''')-eq 1) 'FID change creates a new active registration'
  Check ((Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=5 AND "LastError"=''DeviceReplaced''')-eq 1) 'FID change cancels incomplete tasks of the previous registration'
  $null=Send $sa POST "$path/students/$($student.id)/recitations" 201 @{rating=2;juzNumber=1;fromPage=3;toPage=3} $token
  Check ((Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=1')-eq 1) 'later education write stages a task only for the new registration'

  $secondClient=NewClient;$s2=(Send $secondClient GET '/api/v1/auth/csrf-token' 200).token
  $gt2=(Send $secondClient POST '/api/v1/auth/login' 200 @{userName='device.guardian';password=$gp;deviceName='هاتف ثان'} '' $s2).accessToken
  $null=Send $secondClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-c'} $gt2
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 2) 'two guardian sessions keep independent active registrations'
  $null=Send $secondClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-b'} $gt2
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive" AND "FirebaseInstallationId"=''guardian-fid-b''')-eq 1) 'moving a FID leaves one active owner'
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 1) 'the previous session loses the transferred FID'

  $null=Send $secondClient DELETE '/api/v1/devices/current' 204 $null $gt2
  $null=Send $secondClient DELETE '/api/v1/devices/current' 204 $null $gt2
  $null=Send $guardianClient DELETE '/api/v1/devices/current' 204 $null $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 0) 'DELETE disables the current registration and stays idempotent'
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-d'} $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 1 -and (Sql 'SELECT count(*) FROM "UserDevices"')-gt 1) 'registration after DELETE creates a new row instead of reviving the old one'

  $null=Send $sa DELETE "$path/students/$($student.id)/guardian" 204 @{linkId=$link.id} $token
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-e'} $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive" AND "FirebaseInstallationId"=''guardian-fid-e''')-eq 1) 'guardian without a current child link can still register a device'

  $logoutCsrf=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $null=Send $guardianClient POST '/api/v1/auth/logout' 204 @{} $gt $logoutCsrf
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 0) 'logout disables the session registration'
  $null=Send $guardianClient PUT '/api/v1/devices/current' 401 @{fid='guardian-fid-f'} $gt
  $gc=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $gt=(Send $guardianClient POST '/api/v1/auth/login' 200 @{userName='device.guardian';password=$gp} '' $gc).accessToken
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 0) 'login after logout does not revive the previous registration'
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='guardian-fid-f'} $gt
  Check ((Sql 'SELECT count(*) FROM "UserDevices" WHERE "IsActive"')-eq 1) 'new login requires a new device registration'
  Write-Output "PASS: $checks device registration assertions on isolated PostgreSQL."
}finally{
  foreach($client in @($sa,$guardianClient,$secondClient,$studentClient,$teacherClient,$anon)){if($client){$client.Dispose()}}
  if($apiProc-and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){& $pgctl -D $cluster -m fast -w stop | Out-Null}
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

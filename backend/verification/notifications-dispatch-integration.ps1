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
$tempdir=Join-Path ([IO.Path]::GetTempPath()) ('Dispatch-'+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $tempdir|Out-Null
$cluster=Join-Path $tempdir 'db'
function PrivateValue {[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))}
function LocalPort {$listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$listener.Start();$port=$listener.LocalEndpoint.Port;$listener.Stop();$port}
function Sql([string]$query){$query | & $psql -X -qAt -v ON_ERROR_STOP=1}
$environmentNames=@('PGUSER','PGHOST','PGPORT','PGDATABASE','PGCLIENTENCODING','PGPASSWORD','PROBE_LOGIN','DOTNET_ENVIRONMENT','ASPNETCORE_ENVIRONMENT','DOTNET_CLI_HOME','DOTNET_CLI_TELEMETRY_OPTOUT','ConnectionStrings__QuranCircles','Auth__SigningKey','Auth__PreviousSigningKey','DevelopmentAdmin__Password','ASPNETCORE_URLS','Auth__WebOrigin','Notifications__PollingIntervalSeconds','Notifications__ConfigurationErrorDelaySeconds')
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
$env:Notifications__PollingIntervalSeconds='1'
$env:Notifications__ConfigurationErrorDelaySeconds='2'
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
function WaitSql([string]$query,[string]$expected,[int]$seconds=20){
  for($i=0;$i-lt $seconds*5;$i++){if((Sql $query)-eq $expected){return};Start-Sleep -Milliseconds 200}
  throw "Timed out waiting for SQL [$query] = $expected, last=$(Sql $query)"
}
$sa=$null;$guardianClient=$null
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
  Check ((Sql "SELECT has_table_privilege('probe_app', 'public.""Notifications""', 'DELETE')")-eq 't') 'cleanup grant allows deleting notifications'
  Check ((Sql "SELECT has_table_privilege('probe_app', 'public.""NotificationOutbox""', 'DELETE')")-eq 't') 'cleanup grant allows deleting outbox rows'
  Check ((Sql "SELECT has_table_privilege('probe_app', 'public.""UserDevices""', 'DELETE')")-eq 'f') 'device history stays undeletable by the application role'
  Push-Location $api
  try{& dotnet bin/Debug/net11.0/QuranCircles.Api.dll bootstrap-superadmin > "$tempdir/bootstrap.log" 2>&1}finally{Pop-Location}
  $dll=Join-Path $api 'bin/Debug/net11.0/QuranCircles.Api.dll'
  $apiProc=Start-Process -FilePath (Get-Command dotnet).Source -WorkingDirectory $api -ArgumentList @($dll) -RedirectStandardOutput "$tempdir/api.log" -RedirectStandardError "$tempdir/api.err" -PassThru -NoNewWindow
  for($i=0;$i-lt 100;$i++){if($apiProc.HasExited){throw 'API stopped'};if((Get-Content -Raw "$tempdir/api.log" -ErrorAction SilentlyContinue)-match 'Now listening'){break};Start-Sleep -Milliseconds 150}
  Check (-not $apiProc.HasExited) 'API stays up when Firebase credentials are absent'
  $sa=NewClient;$csrf=(Send $sa GET '/api/v1/auth/csrf-token' 200).token
  $token=(Send $sa POST '/api/v1/auth/login' 200 @{userName='admin';password=$adminPassword} '' $csrf).accessToken
  $mosque=Send $sa POST '/api/v1/mosques' 201 @{name='جامع الإرسال';isActive=$true} $token
  $path="/api/v1/mosques/$($mosque.id)"
  $education=(Send $sa GET '/api/v1/education-levels' 200 $null $token)[0]
  $teacher=Send $sa POST "$path/teachers" 201 @{userName='dispatch.teacher';password=(PrivateValue);fullName='معلم الإرسال';gender=1} $token
  $sp=PrivateValue
  $student=Send $sa POST "$path/students" 201 @{userName='dispatch.student';password=$sp;fullName='طالب الإرسال';fatherName='أب';motherName='أم';gender=1;birthYear=2010;educationLevelId=$education.id} $token
  $gp=PrivateValue
  $null=Send $sa POST "$path/guardians" 201 @{userName='dispatch.guardian';password=$gp;fullName='ولي الإرسال';phoneNumber='000';studentId=$student.id;relationshipConfirmed=$true} $token
  $circle=Send $sa POST "$path/circles" 201 @{name='حلقة الإرسال';gender=1;schedules=@()} $token
  $cp="$path/circles/$($circle.id)"
  $null=Send $sa PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$teacher.id} $token
  $circle=Send $sa GET $cp 200 $null $token
  $week=@(0..6|ForEach-Object {@{dayOfWeek=$_;startTime='00:01:00';endTime='23:59:00'}})
  $null=Send $sa PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week} $token
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/activate" 204 @{version=$circle.version} $token
  $null=Send $sa POST "$path/students/$($student.id)/enrollments" 201 @{circleId=$circle.id} $token
  Sql 'UPDATE "TeacherMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "StudentMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "CircleTeachers" SET "AssignedAt"=now()-interval ''4 days''; UPDATE "StudentEnrollments" SET "EnrolledAt"=now()-interval ''3 days'';'
  $guardianClient=NewClient;$gc=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $gt=(Send $guardianClient POST '/api/v1/auth/login' 200 @{userName='dispatch.guardian';password=$gp} '' $gc).accessToken
  $null=Send $guardianClient PUT '/api/v1/devices/current' 204 @{fid='dispatch-fid'} $gt
  $null=Send $sa POST "$path/students/$($student.id)/recitations" 201 @{rating=2;juzNumber=1;fromPage=1;toPage=1} $token
  Check ((Sql 'SELECT count(*) FROM "Notifications"')-eq 1 -and (Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=1')-eq 1) 'education write still stages inbox and pending outbox without Firebase'
  Start-Sleep -Seconds 3
  Check ((Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=1')-eq 1) 'unconfigured FCM leaves the eligible task pending'
  Check ((Sql 'SELECT count(*) FROM "RecitationRecords"')-eq 1) 'education record remains after dispatch wait'
  Sql 'UPDATE "UserSessions" SET "ExpiresAt"="CreatedAt" + interval ''1 second'' WHERE "UserId"=(SELECT "Id" FROM "AspNetUsers" WHERE "UserName"=''dispatch.guardian'');'
  Start-Sleep -Seconds 2
  WaitSql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=5 AND "LastError"=''EligibilityEnded''' '1'
  Check ($true) 'expired session cancels the pending outbox task'
  $expiredId=[guid]::NewGuid()
  $recipient=Sql 'SELECT "Id" FROM "AspNetUsers" WHERE "UserName"=''dispatch.guardian'''
  $studentId=$student.id
  $link=Sql "SELECT `"Id`" FROM `"StudentGuardians`" WHERE `"StudentId`"='$studentId'"
  Sql @"
INSERT INTO `"Notifications`" (`"Id`",`"RecipientUserId`",`"StudentId`",`"StudentGuardianId`",`"MosqueId`",`"Type`",`"Title`",`"Body`",`"EntityId`",`"CreatedAt`")
VALUES ('$expiredId','$recipient','$studentId','$link','$($mosque.id)',1,'قديم','قديم','$expiredId', now() - interval '3 months' - interval '1 day');
"@
  if($apiProc-and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  $apiProc=Start-Process -FilePath (Get-Command dotnet).Source -WorkingDirectory $api -ArgumentList @($dll) -RedirectStandardOutput "$tempdir/api-restart.log" -RedirectStandardError "$tempdir/api-restart.err" -PassThru -NoNewWindow
  for($i=0;$i-lt 100;$i++){if($apiProc.HasExited){throw 'API stopped after restart'};if((Get-Content -Raw "$tempdir/api-restart.log" -ErrorAction SilentlyContinue)-match 'Now listening'){break};Start-Sleep -Milliseconds 150}
  WaitSql "SELECT count(*) FROM `"Notifications`" WHERE `"Id`"='$expiredId'" '0'
  Check ($true) 'startup cleanup deletes notifications older than three calendar months'
  Check ((Sql 'SELECT count(*) FROM "Notifications"')-eq 1) 'current notification remains after retention cleanup'
  Check ((Sql 'SELECT count(*) FROM "RecitationRecords"')-eq 1) 'educational records survive notification cleanup'
  Write-Output "PASS: $checks dispatch and cleanup assertions on isolated PostgreSQL."
}finally{
  foreach($client in @($sa,$guardianClient)){if($client){$client.Dispose()}}
  if($apiProc-and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){& $pgctl -D $cluster -m fast -w stop | Out-Null}
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

[CmdletBinding()]
param([Parameter(Mandatory)][string]$SchemaSql, [Parameter(Mandatory,ParameterSetName='Attendance')][string]$RollbackSql,
  [Parameter(Mandatory,ParameterSetName='Mobile')][switch]$MobileOnly,
  [Parameter(Mandatory,ParameterSetName='Reports')][switch]$ReportsOnly,
  [Parameter(Mandatory,ParameterSetName='Contract')][switch]$ApiContract,
  [Parameter(Mandatory,ParameterSetName='Audit')][string]$AuditRollbackSql,
  [Parameter(Mandatory,ParameterSetName='TeacherAttendance')][string]$TeacherAttendanceRollbackSql, [ValidateSet('Debug','Release')][string]$BuildConfiguration = 'Debug')
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
$base=Join-Path $PSScriptRoot '../..'
$api=Join-Path $PSScriptRoot '../src/QuranCircles.Api'
$pg='C:/Program Files/PostgreSQL/16/bin'
$tempdir=Join-Path $env:TEMP ('Attendance-isolated-'+[guid]::NewGuid().ToString('N').Substring(0,8))
New-Item -ItemType Directory -Path $tempdir|Out-Null
$cluster=Join-Path $tempdir 'db'
function PrivateValue {[Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))}
function LocalPort {$listener=[Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback,0);$listener.Start();$port=$listener.LocalEndpoint.Port;$listener.Stop();$port}
function Sql([string]$query){$query | & "$pg/psql.exe" -X -qAt -v ON_ERROR_STOP=1}
$environmentNames=@('PGUSER','PGHOST','PGPORT','PGDATABASE','PGCLIENTENCODING','PGPASSWORD','PROBE_LOGIN','DOTNET_ENVIRONMENT','ASPNETCORE_ENVIRONMENT','DOTNET_CLI_HOME','DOTNET_CLI_TELEMETRY_OPTOUT','ConnectionStrings__QuranCircles','Auth__SigningKey','Auth__PreviousSigningKey','DevelopmentAdmin__Password','ASPNETCORE_URLS','Auth__WebOrigin')
if ($MobileOnly) { $environmentNames += @('F01_TEACHER','F01_STUDENT','F01_GUARDIAN') }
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
  if($null-ne $body){$request.Content=[Net.Http.StringContent]::new(($body|ConvertTo-Json -Compress),[Text.Encoding]::UTF8,'application/json')}
  $response=$client.SendAsync($request).GetAwaiter().GetResult()
  if([int]$response.StatusCode-ne $status){throw "HTTP $method $route expected $status, got $([int]$response.StatusCode)"}
  if($status-eq 204){return}
  return $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
}
$sa=$null;$managerClient=$null;$guardianClient=$null;$studentClient=$null;$teacherClient=$null
try{
  $env:PGPASSWORD|Set-Content -LiteralPath "$tempdir/private-init" -Encoding ascii
  try{& "$pg/initdb.exe" -D $cluster -U postgres -A scram-sha-256 --pwfile="$tempdir/private-init" -E UTF8 --no-locale --no-sync | Out-Null}finally{Remove-Item -LiteralPath "$tempdir/private-init"}
  if ($ApiContract) {
    Add-Content -LiteralPath "$cluster/postgresql.conf" -Value "shared_preload_libraries = 'pg_stat_statements'"
  }
  $controller=Start-Process -FilePath "$pg/pg_ctl.exe" -WindowStyle Hidden -ArgumentList @('-D',$cluster,'-l',"$tempdir/postgres.log",'-o',"`"-p $env:PGPORT -h 127.0.0.1`"",'-w','start') -PassThru
  $controller.WaitForExit();if($controller.ExitCode-ne 0){throw 'Isolated PostgreSQL failed to start'};$dbStarted=$true
  if((Sql 'SHOW data_directory').Replace('\','/')-ne $cluster.Replace('\','/')){throw 'Unexpected database target'}
  Sql "\getenv pw PROBE_LOGIN
CREATE ROLE probe_app LOGIN PASSWORD :'pw';"
  $grantFiles=Get-ChildItem -LiteralPath "$base/backend/database" -Filter '*-grants.sql'|Select-Object -ExpandProperty FullName
  $sqlArgs=@('-X','-q','-v','ON_ERROR_STOP=1','-v','app_role=probe_app','-1','-f',$SchemaSql)
  foreach($file in $grantFiles){$sqlArgs+=@('-f',$file)}
  & "$pg/psql.exe" @sqlArgs > "$tempdir/schema.log" 2>&1
  Check ((Sql 'SELECT count(*) FROM "AspNetUsers"')-eq 0) 'isolated database starts empty'
  Push-Location $api
  try{& dotnet bin/$BuildConfiguration/net11.0/QuranCircles.Api.dll bootstrap-superadmin > "$tempdir/bootstrap.log" 2>&1}finally{Pop-Location}
  $apiProc=Start-Process -FilePath (Get-Command dotnet.exe).Source -WindowStyle Hidden -WorkingDirectory $api -ArgumentList @("bin/$BuildConfiguration/net11.0/QuranCircles.Api.dll") -RedirectStandardOutput "$tempdir/api.log" -RedirectStandardError "$tempdir/api.err" -PassThru
  for($i=0;$i-lt 100;$i++){if($apiProc.HasExited){throw 'API stopped'};if((Get-Content -Raw "$tempdir/api.log")-match 'Now listening'){break};Start-Sleep -Milliseconds 150}
  $sa=NewClient;$csrf=(Send $sa GET '/api/v1/auth/csrf-token' 200).token
  $token=(Send $sa POST '/api/v1/auth/login' 200 @{userName='admin';password=$adminPassword} '' $csrf).accessToken
  Check ([bool]$token) 'web login using test-only admin'


  $mosque=Send $sa POST '/api/v1/mosques' 201 @{name='جامع اختبار الحضور';isActive=$true} $token
  $other=Send $sa POST '/api/v1/mosques' 201 @{name='جامع آخر';isActive=$true} $token
  $path="/api/v1/mosques/$($mosque.id)"
  $education=(Send $sa GET '/api/v1/education-levels' 200 $null $token)[0]
  $mp=PrivateValue
  $manager=Send $sa POST '/api/v1/mosque-admins' 201 @{userName='attendance.manager';password=$mp} $token
  $null=Send $sa POST "$path/admins" 201 @{userId=$manager.id} $token
  $managerClient=NewClient;$mc=(Send $managerClient GET '/api/v1/auth/csrf-token' 200).token
  $mt=(Send $managerClient POST '/api/v1/auth/login' 200 @{userName=$manager.userName;password=$mp} '' $mc).accessToken
  $tp=PrivateValue
  $teacher=Send $sa POST "$path/teachers" 201 @{userName='attendance.teacher';password=$tp;fullName='معلم الحضور';gender=1} $token
  $replacement=Send $sa POST "$path/teachers" 201 @{userName='attendance.replacement';password=(PrivateValue);fullName='معلم بديل';gender=1} $token
  $sp=PrivateValue
  $studentA=Send $sa POST "$path/students" 201 @{userName='attendance.student.a';password=$sp;fullName='طالب أ';fatherName='أب';motherName='أم';gender=1;birthYear=2010;educationLevelId=$education.id} $token
  $studentB=Send $sa POST "$path/students" 201 @{userName='attendance.student.b';password=(PrivateValue);fullName='طالب ب';fatherName='أب';motherName='أم';gender=1;birthYear=2011;educationLevelId=$education.id} $token
  $gp=PrivateValue
  $link=Send $sa POST "$path/guardians" 201 @{userName='attendance.guardian';password=$gp;fullName='ولي اختبار';phoneNumber='000';studentId=$studentA.id;relationshipConfirmed=$true} $token
  $guardianClient=NewClient;$gc=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $gt=(Send $guardianClient POST '/api/v1/auth/login' 200 @{userName='attendance.guardian';password=$gp} '' $gc).accessToken
  # Synthetic registration exercises staging only; there is no FCM dispatcher in this batch.
  Sql 'INSERT INTO "UserDevices" ("Id","UserId","SessionId","FirebaseInstallationId","IsActive","CreatedAt","LastSeenAt") SELECT gen_random_uuid(), s."UserId", s."Id", ''synthetic-attendance-fixture'', true, now(), now() FROM "UserSessions" s JOIN "AspNetUsers" u ON s."UserId"=u."Id" WHERE u."UserName"=''attendance.guardian'' AND s."RevokedAt" IS NULL;'
  $circle=Send $sa POST "$path/circles" 201 @{name='حلقة الحضور';gender=1;schedules=@()} $token
  $cp="$path/circles/$($circle.id)"
  $null=Send $sa PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$teacher.id} $token
  $circle=Send $sa GET $cp 200 $null $token
  $week=@(0..6|ForEach-Object {@{dayOfWeek=$_;startTime='00:01:00';endTime='23:59:00'}})
  $null=Send $sa PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week} $token
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/activate" 204 @{version=$circle.version} $token
  $ea=Send $sa POST "$path/students/$($studentA.id)/enrollments" 201 @{circleId=$circle.id} $token
  $eb=Send $sa POST "$path/students/$($studentB.id)/enrollments" 201 @{circleId=$circle.id} $token
  # Backdate synthetic relationships only inside the verified temporary cluster.
  Sql 'UPDATE "TeacherMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "StudentMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "CircleTeachers" SET "AssignedAt"=now()-interval ''4 days''; UPDATE "StudentEnrollments" SET "EnrolledAt"=now()-interval ''3 days'';'
  $today=[DateOnly]::FromDateTime([TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,[TimeZoneInfo]::FindSystemTimeZoneById('Asia/Damascus')).DateTime)
  $date=$today.ToString('yyyy-MM-dd');$url="$cp/attendance?date=$date"
  function Board {Send $managerClient GET $url 200 $null $mt}
  function A {(Board).students.items|Where-Object studentId -eq $studentA.id}
  function B {(Board).students.items|Where-Object studentId -eq $studentB.id}
  function Events {[int](Sql 'SELECT count(*) FROM "Notifications"')}
  function Audits {[int](Sql 'SELECT count(*) FROM "AuditLogs" WHERE "Action" BETWEEN 57 AND 60')}
  function Save($rows,[int]$expected=204){$null=Send $managerClient PATCH $url $expected @{students=@($rows)} $mt}
  if ($ApiContract) {
    . "$PSScriptRoot/api-contract-checks.ps1"
    Write-Output "PASS: $checks assertions in API contract workflow"
    return
  }
  if ($MobileOnly) {
    Sql 'UPDATE "AspNetUsers" SET "PhoneNumber"=''00963000000000'' WHERE "UserName" IN (''attendance.teacher'',''attendance.manager'');'
    $library='/api/v1/admin/library'
    $category=Send $sa POST "$library/categories" 201 @{name='التجويد';displayOrder=1} $token
    $lesson=Send $sa POST "$library/contents" 201 @{title='درس منشور';categoryId=$category.id;displayOrder=1} $token
    $null=Send $sa POST "$library/contents" 201 @{title='مسودة';categoryId=$category.id;displayOrder=2} $token
    $null=Send $sa POST "$library/contents/$($lesson.id)/sections" 201 @{title='المقدمة';body='شرح الدرس';contentVersion=$lesson.version;displayOrder=1} $token
    $lesson=Send $sa GET "$library/contents/$($lesson.id)" 200 $null $token
    $null=Send $sa POST "$library/contents/$($lesson.id)/publish" 200 @{version=$lesson.version} $token
    $env:F01_TEACHER=$tp
    $env:F01_STUDENT=$sp
    $env:F01_GUARDIAN=$gp
    $cert=Get-ChildItem Cert:\CurrentUser\My | Where-Object {
      $_.Subject -eq 'CN=localhost' -and $_.NotAfter -gt (Get-Date) -and
      $_.Extensions.Oid.Value -contains '1.3.6.1.4.1.311.84.1.1'
    } | Sort-Object NotAfter -Descending | Select-Object -First 1
    if (!$cert) { throw 'Missing localhost ASP.NET Core development certificate.' }
    $der=[Convert]::ToBase64String($cert.RawData)
    Push-Location (Join-Path $base 'frontend/mobile')
    try {
      flutter.bat --no-version-check test --no-pub --reporter expanded "--dart-define=API_ORIGIN=$origin" "--dart-define=LOCAL_CERT_DER=$der" verification/live_contract.dart
      if ($LASTEXITCODE -ne 0) { throw 'Flutter contract failed' }
    } finally { Pop-Location }
    return
  }
  if ($AuditRollbackSql) {
    . "$PSScriptRoot/audit-checks.ps1"
    Write-Output "PASS: $checks assertions in audit workflow"
    return
  }
  if ($TeacherAttendanceRollbackSql) {
    . "$PSScriptRoot/teacher-attendance-checks.ps1"
    Write-Output "PASS: $checks assertions in teacher attendance workflow"
    return
  }
  if ($ReportsOnly) {
    . "$PSScriptRoot/reports-checks.ps1"
    Write-Output "PASS: $checks assertions in reports workflow"
    return
  }
  $board=Board
  Check ($board.canWrite -and $board.timeZoneId-eq 'Asia/Damascus' -and $board.students.totalCount-eq 2 -and !$board.session) 'Damascus as-of roster read does not create a session'
  Check ($null-eq (A).status -and $null-eq (B).status) 'unrecorded is not absence'
  Save @{studentId=$studentA.id;status=2;notes='غياب'}
  $a=A
  Check ($a.status-eq 2 -and $a.version-gt 0 -and (Events)-eq 1) 'first absence creates versioned attendance and eligible notification'
  Check ([int](Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=1')-eq 1) 'absence stages one pending job for the eligible synthetic device'
  Check ($null-eq (B).status) 'partial save preserves omitted student'
  Save @{studentId=$studentB.id;status=1}
  Check ((Events)-eq 1 -and [int](Sql 'SELECT count(*) FROM "CircleSessions"')-eq 1) 'presence uses same unique session without notifying'
  $a=A;$b=B;$batchAudits=Audits
  Save @(@{studentId=$studentA.id;status=2;version=$a.version},@{studentId=$studentB.id;status=1;version=$b.version})
  Check ((A).version-eq $a.version -and (B).version-eq $b.version -and (Audits)-eq $batchAudits) 'batch locking handles multiple existing rows without no-op updates or events'
  $beforeAudits=Audits;$old=$a.version
  Save @{studentId=$studentA.id;status=2;version=$a.version}
  Check ((A).notes-eq 'غياب' -and (A).version-eq $old -and (Audits)-eq $beforeAudits -and (Events)-eq 1) 'no-op preserves omitted notes version audit and notifications'
  Save @{studentId=$studentA.id;status=2;notes='ملاحظة';version=$old}
  Check ((A).version-ne $old -and (Events)-eq 1) 'notes-only edit audits without notification'
  Save @{studentId=$studentA.id;status=1;version=$old} 409
  Save @{studentId=$studentA.id;status=1} 409
  Check ((A).status-eq 2) 'stale and missing existing versions cannot overwrite'
  foreach($target in @(3,1,2)){
    $a=A;$before=Events;Save @{studentId=$studentA.id;status=$target;version=$a.version}
    Check ((A).status-eq $target -and (Events)-eq ($before+1)) "transition to status $target emits one event"
  }
  $a=A;$deletedId=$a.recordId;$before=Events
  $null=Send $managerClient DELETE "$cp/attendance/$deletedId" 204 @{version=$a.version} $mt
  Check ($null-eq (A).status -and (Events)-eq ($before+1)) 'logical absence deletion returns unrecorded and notifies correction'
  $null=Send $managerClient DELETE "$cp/attendance/$deletedId" 204 @{version=$a.version} $mt
  Check ((Events)-eq ($before+1)) 'repeat delete emits no duplicate event'
  Save @{studentId=$studentA.id;status=3}
  Check ((A).recordId-ne $deletedId) 'recording again creates a new record after logical deletion'
  $sum=Send $managerClient GET "$cp/attendance/summary" 200 $null $mt
  Check ($sum.present-eq 1 -and $sum.excused-eq 1 -and $sum.recorded-eq 2 -and $sum.attendanceRate-eq 50) 'summary excludes deleted rows and counts recorded states only'
  $sessions=Send $managerClient GET "$cp/sessions?page=1&pageSize=30" 200 $null $mt
  Check ($sessions.totalCount-eq 1 -and $sessions.items[0].sessionDate-eq $date) 'session history is paged and date-only'
  Save @{studentId=$studentA.id;status=4} 400
  Save @(@{studentId=$studentA.id;status=1},@{studentId=$studentA.id;status=2}) 400
  Save @($null) 400
  Save @{studentId=$studentA.id;status=1;version=0} 400
  Check ($true) 'invalid status duplicate null entry and zero version rejected'
  $null=Send $managerClient GET "$cp/attendance?date=$($today.AddDays(1).ToString('yyyy-MM-dd'))" 400 $null $mt
  $null=Send $managerClient GET "$cp/attendance?date=22-12-2026" 400 $null $mt
  $null=Send $managerClient GET "$cp/attendance?date=$date&pageSize=101" 400 $null $mt
  Check ($true) 'future malformed dates and excessive page sizes rejected'
  $a=A;$b=B
  Save @(@{studentId=$studentA.id;status=1;version=$a.version},@{studentId=$studentB.id;status=2;version=4294967295}) 409
  Check ((A).version-eq $a.version -and (B).version-eq $b.version) 'one stale student prevents the entire batch'
  $null=Send $managerClient GET "/api/v1/mosques/$($other.id)/circles/$($circle.id)/attendance?date=$date" 404 $null $mt
  Check ($true) 'foreign mosque attendance denied'
  $own=Send $guardianClient GET "/api/v1/guardian/children/$($studentA.id)/attendance" 200 $null $gt
  Check ($own.totalCount-eq 1 -and $own.items[0].status-eq 3) 'guardian sees only current authorized attendance'
  $null=Send $guardianClient GET "/api/v1/guardian/children/$($studentB.id)/attendance" 404 $null $gt
  $null=Send $guardianClient PATCH $url 403 @{students=@(@{studentId=$studentA.id;status=1})} $gt
  Check ($true) 'guardian cannot read other child or write'
  $studentClient=NewClient;$sc=(Send $studentClient GET '/api/v1/auth/csrf-token' 200).token
  $st=(Send $studentClient POST '/api/v1/auth/login' 200 @{userName='attendance.student.a';password=$sp} '' $sc).accessToken
  $own=Send $studentClient GET '/api/v1/student/attendance/summary' 200 $null $st
  Check ($own.excused-eq 1 -and $own.recorded-eq 1) 'student summary restricted to own identity'
  $null=Send $sa DELETE "$path/students/$($studentA.id)/guardian" 204 @{linkId=$link.id} $token
  $null=Send $guardianClient GET "/api/v1/guardian/children/$($studentA.id)/attendance" 404 $null $gt
  Check ($true) 'unlink immediately revokes guardian attendance access'
  Check ([int](Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"<>5')-eq 0) 'unlink cancels all unfinished original-link delivery jobs'
  # Two requests race to insert the same absent session/attendance row.
  function BeginSave([string]$route, $row) {
    $request=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Patch,$route)
    $request.Headers.Add('Origin',$origin)
    $request.Headers.Add('Sec-Fetch-Site','same-origin')
    $request.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$mt)
    $request.Content=[Net.Http.StringContent]::new((@{students=@($row)}|ConvertTo-Json -Compress),[Text.Encoding]::UTF8,'application/json')
    return @{Request=$request;Task=$managerClient.SendAsync($request)}
  }
  $raceDate=$today.AddDays(-2).ToString('yyyy-MM-dd')
  $raceUrl="$cp/attendance?date=$raceDate"
  $one=BeginSave $raceUrl @{studentId=$studentA.id;status=1}
  $two=BeginSave $raceUrl @{studentId=$studentA.id;status=2}
  $responses=@($one.Task.GetAwaiter().GetResult(),$two.Task.GetAwaiter().GetResult())
  $codes=@($responses|ForEach-Object {[int]$_.StatusCode}|Sort-Object)
  Check ($codes[0]-eq 204 -and $codes[1]-eq 409) 'concurrent first insertion accepts one request and rejects stale absent-row writer'
  foreach($response in $responses){$response.Dispose()};$one.Request.Dispose();$two.Request.Dispose()
  $race=Send $managerClient GET $raceUrl 200 $null $mt
  Check ($race.session -and @($race.students.items|Where-Object {$null-ne $_.recordId}).Count-eq 1) 'concurrent insertion creates exactly one daily session and attendance record'
  $null=Send $sa POST "/api/v1/users/$($studentA.userId)/deactivate" 204 @{} $token
  $a=A;Save @{studentId=$studentA.id;status=1;version=$a.version} 409
  Check (!(A).canWrite -and !(A).isClosed) 'account pause blocks writing without permanently closing enrollment'
  $null=Send $sa POST "/api/v1/users/$($studentA.userId)/activate" 204 @{} $token
  Check ((A).canWrite) 'account reactivation restores eligibility for open attendance'
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/deactivate" 204 @{version=$circle.version} $token
  Check (!(Board).canWrite) 'circle pause blocks attendance'
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/activate" 204 @{version=$circle.version} $token
  $teacherClient=NewClient;$tc=(Send $teacherClient GET '/api/v1/auth/csrf-token' 200).token
  $tt=(Send $teacherClient POST '/api/v1/auth/login' 200 @{userName='attendance.teacher';password=$tp} '' $tc).accessToken
  $teacherBoard=Send $teacherClient GET $url 200 $null $tt
  Check ($teacherBoard.canWrite -and $teacherBoard.students.totalCount-eq 2) 'current teacher can read and manage own session'
  $null=Send $sa POST "$path/students/$($studentA.id)/guardian" 201 @{userName='attendance.guardian';relationshipConfirmed=$true} $token
  $beforeEvents=Events;$beforeJobs=[int](Sql 'SELECT count(*) FROM "NotificationOutbox"')
  Sql 'CREATE FUNCTION probe_fail_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN IF NEW."Action"=58 THEN RAISE EXCEPTION ''synthetic rollback probe''; END IF; RETURN NEW; END $$; CREATE TRIGGER probe_fail_audit BEFORE INSERT ON "AuditLogs" FOR EACH ROW EXECUTE FUNCTION probe_fail_audit();'
  $yesterday=$today.AddDays(-1).ToString('yyyy-MM-dd');$count=[int](Sql 'SELECT count(*) FROM "CircleSessions"');$beforeAudits=Audits
  $null=Send $managerClient PATCH "$cp/attendance?date=$yesterday" 500 @{students=@(@{studentId=$studentA.id;status=2},@{studentId=$studentB.id;status=1})} $mt
  Sql 'DROP TRIGGER probe_fail_audit ON "AuditLogs"; DROP FUNCTION probe_fail_audit();'
  Check ([int](Sql 'SELECT count(*) FROM "CircleSessions"')-eq $count -and (Audits)-eq $beforeAudits -and (Events)-eq $beforeEvents -and [int](Sql 'SELECT count(*) FROM "NotificationOutbox"')-eq $beforeJobs) 'database failure rolls back new session records audit notifications and device jobs'
  $null=Send $managerClient PATCH "$cp/attendance?date=$yesterday" 204 @{students=@(@{studentId=$studentA.id;status=1})} $mt
  Check ([int](Sql 'SELECT count(*) FROM "CircleSessions"')-eq ($count+1)) 'save succeeds after rollback reconciliation'
  $a=A
  $null=Send $sa DELETE "$path/students/$($studentA.id)/enrollments/current" 204 @{enrollmentId=$ea.id} $token
  Save @{studentId=$studentA.id;status=1;version=$a.version} 409
  $null=Send $managerClient DELETE "$cp/attendance/$($a.recordId)" 409 @{version=$a.version} $mt
  Check ((A).isClosed -and !(A).canWrite) 'ended enrollment keeps historical attendance readable and closed'
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$replacement.id} $token
  $b=B;Save @{studentId=$studentB.id;status=2;version=$b.version} 409
  Check (!(Board).canWrite -and (Board).teacherName-eq $teacher.fullName) 'replacement preserves original daily teacher and closes session'
  $teacherBoard=Send $teacherClient GET $url 200 $null $tt
  Check (!$teacherBoard.canWrite -and $teacherBoard.students.totalCount-eq 2) 'previous teacher retains permitted historical attendance reading only'
  function RejectSql([string]$query, [string]$expected) {
    $PSNativeCommandUseErrorActionPreference=$false
    $query | & "$pg/psql.exe" -X -qAt -v ON_ERROR_STOP=1 > "$tempdir/constraint.log" 2>&1
    $exit=$LASTEXITCODE
    Check ($exit-ne 0 -and (Get-Content -Raw "$tempdir/constraint.log").Contains($expected)) "database enforces $expected"
  }
  $columns='("Id","CircleSessionId","StudentEnrollmentId","CircleId","Status","CreatedAt","CreatedByUserId")'
  RejectSql ('SET ROLE probe_app; INSERT INTO "AttendanceRecords" '+$columns+' SELECT gen_random_uuid(), "CircleSessionId", "StudentEnrollmentId", "CircleId", 4, now(), "CreatedByUserId" FROM "AttendanceRecords" WHERE "DeletedAt" IS NULL LIMIT 1;') 'CK_AttendanceRecords_Status'
  RejectSql ('SET ROLE probe_app; INSERT INTO "AttendanceRecords" '+$columns+' SELECT gen_random_uuid(), "CircleSessionId", "StudentEnrollmentId", "CircleId", "Status", now(), "CreatedByUserId" FROM "AttendanceRecords" WHERE "DeletedAt" IS NULL LIMIT 1;') 'IX_AttendanceRecords_CircleSessionId_StudentEnrollmentId'
  RejectSql ('SET ROLE probe_app; INSERT INTO "AttendanceRecords" '+$columns+' SELECT gen_random_uuid(), s."Id", r."StudentEnrollmentId", gen_random_uuid(), 1, now(), r."CreatedByUserId" FROM "AttendanceRecords" r CROSS JOIN "CircleSessions" s WHERE r."DeletedAt" IS NULL AND NOT EXISTS (SELECT 1 FROM "AttendanceRecords" x WHERE x."CircleSessionId"=s."Id" AND x."StudentEnrollmentId"=r."StudentEnrollmentId" AND x."DeletedAt" IS NULL) LIMIT 1;') 'FK_AttendanceRecords_'
  RejectSql 'SET ROLE probe_app; UPDATE "CircleSessions" SET "StartTime"=''01:00'';' 'permission denied'
  RejectSql 'SET ROLE probe_app; DELETE FROM "AttendanceRecords" WHERE false;' 'permission denied'
  . "$PSScriptRoot/circle-history-checks.ps1"
  $beforeAudit=[int](Sql 'SELECT count(*) FROM "AuditLogs"')
  & "$pg/psql.exe" -X -q -v ON_ERROR_STOP=1 -1 -f $RollbackSql > "$tempdir/down.log" 2>&1
  Check ([int](Sql 'SELECT count(*) FROM "AuditLogs"')-eq $beforeAudit) 'EF Down preserves immutable audit history after attendance writes'
  & "$pg/psql.exe" @sqlArgs > "$tempdir/reapply.log" 2>&1
  Check ([int](Sql 'SELECT count(*) FROM "AttendanceRecords"')-eq 0) 'EF full idempotent SQL reapplies feature'
  Check ((StateMatches) -and (CountOpen) -eq 1) 'upgrade starts exactly one period for each paused circle'
  Check ((Sql 'SELECT count(DISTINCT start_at) FROM (SELECT "StartedAt" start_at FROM "CircleSuspensionPeriods" UNION ALL SELECT "ValidFrom" FROM "CircleSchedules") times') -eq 1) 'legacy data has one reliable history boundary'
  Check ((Sql ('SELECT count(*) FROM "CircleSchedules"'+$filter+' AND "StartTime"=''16:00'' AND "ValidTo" IS NULL')) -eq 1) 'rollback and upgrade preserve the current timetable'
  Write-Output "PASS: $checks attendance and history assertions on isolated PostgreSQL."
}finally{
  foreach($client in @($sa,$managerClient,$guardianClient,$studentClient,$teacherClient)){if($client){$client.Dispose()}}
  if($apiProc-and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){& "$pg/pg_ctl.exe" -D $cluster -m fast -w stop | Out-Null}
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

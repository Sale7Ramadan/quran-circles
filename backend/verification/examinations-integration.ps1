[CmdletBinding()]
param([Parameter(Mandatory)][string]$SchemaSql, [Parameter(Mandatory)][string]$RollbackSql)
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
$tempdir=Join-Path ([IO.Path]::GetTempPath()) ('Examinations-isolated-'+[guid]::NewGuid().ToString('N').Substring(0,8))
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
  if([int]$response.StatusCode-ne $status){throw "HTTP $method $route expected $status, got $([int]$response.StatusCode) $($response.Content.ReadAsStringAsync().GetAwaiter().GetResult())"}
  if($status-eq 204){return}
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
  if([string]::IsNullOrWhiteSpace($text)){return}
  return $text|ConvertFrom-Json
}
$sa=$null;$managerClient=$null;$guardianClient=$null;$studentClient=$null;$teacherClient=$null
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

  $mosque=Send $sa POST '/api/v1/mosques' 201 @{name='جامع اختبار الاختبارات';isActive=$true} $token
  $other=Send $sa POST '/api/v1/mosques' 201 @{name='جامع آخر';isActive=$true} $token
  $path="/api/v1/mosques/$($mosque.id)"
  $education=(Send $sa GET '/api/v1/education-levels' 200 $null $token)[0]
  $mp=PrivateValue
  $manager=Send $sa POST '/api/v1/mosque-admins' 201 @{userName='exam.manager';password=$mp} $token
  $null=Send $sa POST "$path/admins" 201 @{userId=$manager.id} $token
  $managerClient=NewClient;$mc=(Send $managerClient GET '/api/v1/auth/csrf-token' 200).token
  $mt=(Send $managerClient POST '/api/v1/auth/login' 200 @{userName=$manager.userName;password=$mp} '' $mc).accessToken
  $tp=PrivateValue
  $teacher=Send $sa POST "$path/teachers" 201 @{userName='exam.teacher';password=$tp;fullName='معلم الاختبار';gender=1} $token
  $sp=PrivateValue
  $studentA=Send $sa POST "$path/students" 201 @{userName='exam.student.a';password=$sp;fullName='طالب أ';fatherName='أب';motherName='أم';gender=1;birthYear=2010;educationLevelId=$education.id} $token
  $studentB=Send $sa POST "$path/students" 201 @{userName='exam.student.b';password=(PrivateValue);fullName='طالب ب';fatherName='أب';motherName='أم';gender=1;birthYear=2011;educationLevelId=$education.id} $token
  $gp=PrivateValue
  $link=Send $sa POST "$path/guardians" 201 @{userName='exam.guardian';password=$gp;fullName='ولي اختبار';phoneNumber='000';studentId=$studentA.id;relationshipConfirmed=$true} $token
  $guardianClient=NewClient;$gc=(Send $guardianClient GET '/api/v1/auth/csrf-token' 200).token
  $gt=(Send $guardianClient POST '/api/v1/auth/login' 200 @{userName='exam.guardian';password=$gp} '' $gc).accessToken
  Sql 'INSERT INTO "UserDevices" ("Id","UserId","SessionId","FirebaseInstallationId","IsActive","CreatedAt","LastSeenAt") SELECT gen_random_uuid(), s."UserId", s."Id", ''synthetic-exam-fixture'', true, now(), now() FROM "UserSessions" s JOIN "AspNetUsers" u ON s."UserId"=u."Id" WHERE u."UserName"=''exam.guardian'' AND s."RevokedAt" IS NULL;'
  $circle=Send $sa POST "$path/circles" 201 @{name='حلقة الاختبار';gender=1;schedules=@()} $token
  $cp="$path/circles/$($circle.id)"
  $null=Send $sa PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$teacher.id} $token
  $circle=Send $sa GET $cp 200 $null $token
  $week=@(0..6|ForEach-Object {@{dayOfWeek=$_;startTime='00:01:00';endTime='23:59:00'}})
  $null=Send $sa PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week} $token
  $circle=Send $sa GET $cp 200 $null $token
  $null=Send $sa POST "$cp/activate" 204 @{version=$circle.version} $token
  $null=Send $sa POST "$path/students/$($studentA.id)/enrollments" 201 @{circleId=$circle.id} $token
  $null=Send $sa POST "$path/students/$($studentB.id)/enrollments" 201 @{circleId=$circle.id} $token
  Sql 'UPDATE "TeacherMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "StudentMosques" SET "JoinedAt"=now()-interval ''5 days''; UPDATE "CircleTeachers" SET "AssignedAt"=now()-interval ''4 days''; UPDATE "StudentEnrollments" SET "EnrolledAt"=now()-interval ''3 days'';'

  $examPath="$path/students/$($studentA.id)/examinations"
  function ExamBody($title='اختبار الجزء الثاني',$result=1){
    @{title=$title;result=$result;notes='جيد';questions=@(
      @{questionNumber=1;questionText=$null;maxScore=30;obtainedScore=25;notes=$null},
      @{questionNumber=2;questionText='سؤال ثانٍ';maxScore=20;obtainedScore=0;notes=$null}
    )}
  }
  function Events {[int](Sql 'SELECT count(*) FROM "Notifications"')}
  function Audits {[int](Sql 'SELECT count(*) FROM "AuditLogs" WHERE "Action" BETWEEN 61 AND 63')}
  $created=Send $managerClient POST $examPath 201 (ExamBody) $mt
  Check ($created.title-eq 'اختبار الجزء الثاني' -and $created.result-eq 1 -and $created.percentage-eq 50 -and $created.questions.Count-eq 2 -and $created.version-gt 0) 'create requires grades and calculates percentage across both questions, including a zero score'
  Check ((Events)-eq 1 -and (Audits)-eq 1) 'create stages audit and eligible guardian notification'
  Check ([int](Sql 'SELECT count(*) FROM "NotificationOutbox" WHERE "Status"=1')-eq 1) 'create stages one pending job for the eligible synthetic device'
  $list=Send $managerClient GET $examPath 200 $null $mt
  Check ($list.totalCount-eq 1 -and $list.items[0].id-eq $created.id -and $null-eq $list.items[0].questions) 'list returns summary without question texts'
  $got=Send $managerClient GET "$examPath/$($created.id)" 200 $null $mt
  Check ($got.questions[0].questionNumber-eq 1 -and $got.studentName-eq 'طالب أ') 'details include ordered questions and source names'
  $null=Send $managerClient POST $examPath 400 @{title='ناقص';result=1;questions=@()} $mt
  $null=Send $managerClient POST $examPath 400 @{title='علامة';result=1;questions=@(@{questionNumber=1;maxScore=10;obtainedScore=$null})} $mt
  $null=Send $managerClient POST $examPath 400 @{title='علامة';result=1;questions=@(@{questionNumber=1;maxScore=10;obtainedScore=11})} $mt
  $null=Send $managerClient POST $examPath 400 @{title='نتيجة';result=3;questions=@(@{questionNumber=1})} $mt
  $null=Send $managerClient POST $examPath 400 @{title='حقل زائد';result=1;questions=@(@{questionNumber=1});studentId=$studentA.id} $mt
  $null=Send $managerClient POST $examPath 400 @{title='وقت';examinationAt='2026-12-13T14:00:00';result=1;questions=@(@{questionNumber=1})} $mt
  $null=Send $managerClient POST $examPath 400 @{title='درجة عشرية';result=1;questions=@(@{questionNumber=1;maxScore=1.5;obtainedScore=1})} $mt
  Check ($true) 'missing and fractional grades, invalid scores, unknown fields and offset-less time rejected'
  $future=[DateTimeOffset]::UtcNow.AddDays(1).ToString('yyyy-MM-ddTHH:mm:ssZ')
  $null=Send $managerClient POST $examPath 400 @{title='مستقبل';examinationAt=$future;result=1;questions=@(@{questionNumber=1;maxScore=1;obtainedScore=1})} $mt
  Check ($true) 'future examination time rejected'
  $old=$created.version
  $replaced=Send $managerClient PUT "$examPath/$($created.id)" 200 @{version=$old;title='اختبار معدل';examinationAt=$created.examinationAt;result=2;notes=$null;questions=@(@{questionNumber=1;questionText='جديد';maxScore=10;obtainedScore=3;notes=$null})} $mt
  Check ($replaced.result-eq 2 -and $replaced.percentage-eq 30 -and $replaced.version-ne $old -and $replaced.questions.Count-eq 1) 'put replaces questions, bumps xmin and recalculates percentage'
  $null=Send $managerClient PUT "$examPath/$($created.id)" 409 @{version=$old;title='قديم';examinationAt=$created.examinationAt;result=1;notes=$null;questions=@(@{questionNumber=1;maxScore=10;obtainedScore=5})} $mt
  Check ((Send $managerClient GET "$examPath/$($created.id)" 200 $null $mt).title-eq 'اختبار معدل') 'stale version cannot overwrite'
  $same=Send $managerClient PUT "$examPath/$($created.id)" 200 @{version=$replaced.version;title='اختبار معدل';examinationAt=$replaced.examinationAt;result=2;notes=$null;questions=@(@{questionNumber=1;questionText='جديد';maxScore=10;obtainedScore=3;notes=$null})} $mt
  Check ($same.version-eq $replaced.version -and (Audits)-eq 2) 'identical put is a no-op without extra audit'
  $filtered=Send $managerClient GET "$examPath`?result=2" 200 $null $mt
  Check ($filtered.totalCount-eq 1) 'result filter returns matching exams'
  $null=Send $managerClient GET "$examPath`?result=3" 400 $null $mt
  $null=Send $managerClient GET "/api/v1/mosques/$($other.id)/students/$($studentA.id)/examinations" 404 $null $mt
  Check ($true) 'invalid result filter and foreign mosque denied'
  $own=Send $guardianClient GET "/api/v1/guardian/children/$($studentA.id)/examinations" 200 $null $gt
  Check ($own.totalCount-eq 1) 'guardian sees currently linked child exams'
  $null=Send $guardianClient GET "/api/v1/guardian/children/$($studentB.id)/examinations" 404 $null $gt
  $null=Send $guardianClient POST $examPath 403 (ExamBody) $gt
  $studentClient=NewClient;$sc=(Send $studentClient GET '/api/v1/auth/csrf-token' 200).token
  $st=(Send $studentClient POST '/api/v1/auth/login' 200 @{userName='exam.student.a';password=$sp} '' $sc).accessToken
  $mine=Send $studentClient GET '/api/v1/student/examinations' 200 $null $st
  Check ($mine.totalCount-eq 1 -and $mine.items[0].id-eq $created.id) 'student reads own exams only'
  $teacherClient=NewClient;$tc=(Send $teacherClient GET '/api/v1/auth/csrf-token' 200).token
  $tt=(Send $teacherClient POST '/api/v1/auth/login' 200 @{userName='exam.teacher';password=$tp} '' $tc).accessToken
  $teacherList=Send $teacherClient GET $examPath 200 $null $tt
  Check ($teacherList.totalCount-eq 1) 'current teacher reads assigned student exams'
  $null=Send $sa DELETE "$path/students/$($studentA.id)/guardian" 204 @{linkId=$link.id} $token
  $null=Send $guardianClient GET "/api/v1/guardian/children/$($studentA.id)/examinations" 404 $null $gt
  Check ($true) 'unlink immediately revokes guardian exam access'
  $beforeEvents=Events;$beforeJobs=[int](Sql 'SELECT count(*) FROM "NotificationOutbox"');$beforeAudits=Audits
  Sql 'CREATE FUNCTION probe_fail_audit() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN IF NEW."Action"=61 THEN RAISE EXCEPTION ''synthetic rollback probe''; END IF; RETURN NEW; END $$; CREATE TRIGGER probe_fail_audit BEFORE INSERT ON "AuditLogs" FOR EACH ROW EXECUTE FUNCTION probe_fail_audit();'
  $null=Send $managerClient POST $examPath 500 (ExamBody 'تراجع') $mt
  Sql 'DROP TRIGGER probe_fail_audit ON "AuditLogs"; DROP FUNCTION probe_fail_audit();'
  Check ((Audits)-eq $beforeAudits -and (Events)-eq $beforeEvents -and [int](Sql 'SELECT count(*) FROM "NotificationOutbox"')-eq $beforeJobs -and [int](Sql 'SELECT count(*) FROM "Examinations" WHERE "DeletedAt" IS NULL')-eq 1) 'audit failure rolls back exam questions notifications and jobs'
  $null=Send $managerClient DELETE "$examPath/$($created.id)" 204 @{version=$replaced.version} $mt
  $null=Send $managerClient GET "$examPath/$($created.id)" 404 $null $mt
  $null=Send $managerClient DELETE "$examPath/$($created.id)" 204 @{version=$replaced.version} $mt
  Check ((Send $managerClient GET $examPath 200 $null $mt).totalCount-eq 0 -and [int](Sql 'SELECT count(*) FROM "ExaminationQuestions"')-eq 1) 'soft delete hides exam and questions from reads while retaining question rows'
  function RejectSql([string]$query, [string]$expected) {
    $PSNativeCommandUseErrorActionPreference=$false
    $query | & $psql -X -qAt -v ON_ERROR_STOP=1 > "$tempdir/constraint.log" 2>&1
    $exit=$LASTEXITCODE
    Check ($exit-ne 0 -and (Get-Content -Raw "$tempdir/constraint.log").Contains($expected)) "database enforces $expected"
  }
  RejectSql 'SET ROLE probe_app; DELETE FROM "Examinations" WHERE false;' 'permission denied'
  RejectSql 'SET ROLE probe_app; INSERT INTO "Examinations" ("Id","StudentEnrollmentId","CircleTeacherId","CircleId","Title","ExaminationAt","Result","CreatedAt","CreatedByUserId") SELECT gen_random_uuid(), "StudentEnrollmentId", "CircleTeacherId", "CircleId", ''عنوان'', now(), 3, now(), "CreatedByUserId" FROM "Examinations" LIMIT 1;' 'CK_Examinations_Result'
  RejectSql 'SET ROLE probe_app; INSERT INTO "ExaminationQuestions" ("Id","ExaminationId","QuestionNumber","MaxScore","ObtainedScore") SELECT gen_random_uuid(), "Id", 9, 10, NULL FROM "Examinations" LIMIT 1;' 'CK_ExaminationQuestions_Scores'
  RejectSql 'SET ROLE probe_app; INSERT INTO "ExaminationQuestions" ("Id","ExaminationId","QuestionNumber") SELECT gen_random_uuid(), "ExaminationId", "QuestionNumber" FROM "ExaminationQuestions" LIMIT 1;' 'IX_ExaminationQuestions_ExaminationId_QuestionNumber'
  $beforeAudit=[int](Sql 'SELECT count(*) FROM "AuditLogs"')
  & $psql -X -q -v ON_ERROR_STOP=1 -1 -f $RollbackSql > "$tempdir/down.log" 2>&1
  Check ([int](Sql 'SELECT count(*) FROM "AuditLogs"')-eq $beforeAudit) 'EF Down preserves immutable audit history after examination writes'
  & $psql @sqlArgs > "$tempdir/reapply.log" 2>&1
  Check ([int](Sql 'SELECT count(*) FROM "Examinations"')-eq 0) 'EF full idempotent SQL reapplies feature'
  Write-Output "PASS: $checks examination workflow assertions on isolated PostgreSQL."
}finally{
  foreach($client in @($sa,$managerClient,$guardianClient,$studentClient,$teacherClient)){if($client){$client.Dispose()}}
  if($apiProc-and !$apiProc.HasExited){$apiProc.Kill($true);$apiProc.WaitForExit()}
  if($dbStarted){& $pgctl -D $cluster -m fast -w stop | Out-Null}
  foreach($name in $environmentNames){[Environment]::SetEnvironmentVariable($name,$previousEnvironment[$name],'Process')}
}

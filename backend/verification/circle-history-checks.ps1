# Dot-sourced only in the isolated attendance fixture. Keep its existing circle active for the upgrade check.
function CircleVersion { (Send $sa GET $historyPath 200 $null $token).version }
function ChangeWeek($items, $status=200) {
  $null=Send $sa PUT "$historyPath/schedules" $status @{version=(CircleVersion);schedules=@($items)} $token
}
function Toggle([string]$action) {
  $null=Send $sa POST "$historyPath/$action" 204 @{version=(CircleVersion)} $token
}
function CountOpen {
  [int](Sql ('SELECT count(*) FROM "CircleSuspensionPeriods" WHERE "CircleId"='''+$historyId+''' AND "EndedAt" IS NULL'))
}
function StateMatches {
  (Sql 'SELECT NOT EXISTS (SELECT 1 FROM "Circles" c WHERE c."IsActive" = EXISTS (SELECT 1 FROM "CircleSuspensionPeriods" p WHERE p."CircleId"=c."Id" AND p."EndedAt" IS NULL))') -eq 't'
}
$mon=@{dayOfWeek=2;startTime='16:00:00';endTime='17:00:00'}
$tue=@{dayOfWeek=3;startTime='16:00:00';endTime='17:00:00'}
$later=@{dayOfWeek=2;startTime='18:00:00';endTime='19:00:00'}
$draft=Send $sa POST "$path/circles" 201 @{name='مسودة';gender=1;schedules=@($mon)} $token
$historyId=$draft.id
$historyPath="$path/circles/$historyId"
ChangeWeek @($later)
$null=Send $sa DELETE $historyPath 204 @{version=(CircleVersion)} $token
Check ((CountOpen) -eq 0 -and (Sql ('SELECT count(*) FROM "CircleSchedules" WHERE "CircleId"='''+$historyId+'''')) -eq 0) 'draft deletion removes both timetable versions and initial pause'
$item=Send $sa POST "$path/circles" 201 @{name='تاريخ الحلقة';gender=1;teacherId=$teacher.id;schedules=@($mon,$tue)} $token
$historyId=$item.id
$historyPath="$path/circles/$historyId"
$filter=' WHERE "CircleId"='''+$historyId+''''
Check ((CountOpen) -eq 1 -and (StateMatches) -and (Sql ('SELECT "StartedAt" = (SELECT "CreatedAt" FROM "Circles" WHERE "Id"='''+$historyId+''') FROM "CircleSuspensionPeriods"'+$filter)) -eq 't') 'initial pause starts at creation'
Toggle deactivate
Check ((CountOpen) -eq 1) 'duplicate pause is idempotent'
RejectSql ('INSERT INTO "CircleSuspensionPeriods" SELECT gen_random_uuid(), "CircleId", now(), NULL FROM "CircleSuspensionPeriods"'+$filter+' LIMIT 1;') 'IX_CircleSuspensionPeriods_CircleId'
RejectSql ('UPDATE "CircleSuspensionPeriods" SET "EndedAt"="StartedAt"-interval ''1 second'''+$filter) 'CK_CircleSuspensionPeriods_Range'
RejectSql ('UPDATE "CircleSchedules" SET "ValidTo"=now()'+$filter) 'CK_CircleSchedules_Range'
RejectSql ('UPDATE "CircleSchedules" SET "DayOfWeek"=2'+$filter) 'IX_CircleSchedules_CircleId_DayOfWeek'
RejectSql 'SET ROLE probe_app; DELETE FROM "CircleSuspensionPeriods" WHERE false;' 'permission denied'
Toggle activate
Check ((CountOpen) -eq 0 -and (StateMatches)) 'activation closes draft suspension'
# Two concurrent requests issued against one circle version cannot both open a period.
$version=CircleVersion
$requests=@(1..2 | ForEach-Object {
  $r=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Post,"$historyPath/deactivate")
  $r.Headers.Add('Origin',$origin)
  $r.Headers.Add('Sec-Fetch-Site','same-origin')
  $r.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token)
  $r.Content=[Net.Http.StringContent]::new((@{version=$version}|ConvertTo-Json -Compress),[Text.Encoding]::UTF8,'application/json')
  $r
})
try {
  $jobs=@($requests|ForEach-Object {$sa.SendAsync($_)})
  $responses=@($jobs|ForEach-Object {$_.GetAwaiter().GetResult()})
  $codes=($responses|ForEach-Object {[int]$_.StatusCode}|Sort-Object) -join ','
  Check ($codes -eq '204,409' -and (CountOpen) -eq 1 -and (StateMatches)) 'simultaneous pauses leave one open period'
} finally {foreach($message in @($requests)+@($responses)){if($message){$message.Dispose()}}}
Toggle activate
$version=CircleVersion
ChangeWeek @($tue,$mon)
Check ((CircleVersion) -eq $version) 'unchanged schedules keep version'
Sql 'REVOKE INSERT ON "AuditLogs" FROM probe_app;'
try {
  ChangeWeek @() 500
  Check ((CircleVersion) -eq $version -and (CountOpen) -eq 0 -and (Sql ('SELECT count(*) FROM "CircleSchedules"'+$filter+' AND "ValidTo" IS NULL')) -eq 2) 'failed audit rolls back interval closure, pause and circle change'
} finally { Sql 'GRANT INSERT ON "AuditLogs" TO probe_app;' }
ChangeWeek @($later,$tue)
$null=Send $sa PUT "$historyPath/schedules" 409 @{version=$version;schedules=@($mon)} $token
$null=Send $managerClient PUT "/api/v1/mosques/$($other.id)/circles/$historyId/schedules" 404 @{version=(CircleVersion);schedules=@()} $mt
$visible=Send $sa GET "$historyPath/schedules" 200 $null $token
Check ($visible.items.Count -eq 2 -and $visible.items[0].startTime -like '18:00*') 'only current versions visible after stale and cross-mosque writes'
Check ((Sql ('SELECT count(*) FROM "CircleSchedules"'+$filter)) -eq 3 -and (Sql ('SELECT count(*) FROM "CircleSchedules" a JOIN "CircleSchedules" b ON b."CircleId"=a."CircleId" AND a."DayOfWeek"=b."DayOfWeek" AND a."ValidTo"=b."ValidFrom" WHERE a."CircleId"='''+$historyId+''' AND NOT a."IsActive" AND b."IsActive"')) -eq 1) 'one weekday replaced at a shared boundary, other unchanged'
ChangeWeek @()
Check ((CountOpen) -eq 1 -and (StateMatches)) 'clearing the weekly timetable opens a suspension'
ChangeWeek @($mon)
Check ((CountOpen) -eq 1 -and (StateMatches)) 'adding back the timetable does not reactivate'
Toggle activate
$null=Send $sa DELETE "$historyPath/teacher" 204 @{version=(CircleVersion)} $token
Check ((CountOpen) -eq 1 -and (StateMatches)) 'teacher removal suspends'
$null=Send $sa PUT "$historyPath/teacher" 200 @{version=(CircleVersion);teacherId=$teacher.id} $token
Toggle activate
$null=Send $sa POST "/api/v1/users/$($teacher.userId)/deactivate" 204 @{} $token
Check ((CountOpen) -eq 1 -and (StateMatches)) 'account deactivation suspends assigned circle'
$null=Send $sa POST "/api/v1/users/$($teacher.userId)/activate" 204 @{} $token
Check ((CountOpen) -eq 1 -and (StateMatches)) 'account activation leaves suspension open'
Toggle activate
$null=Send $sa DELETE "$path/teachers/$($teacher.id)" 204 @{membershipId=$teacher.membershipId} $token
Check ((CountOpen) -eq 1 -and (StateMatches)) 'ending membership suspends'
Check ((Sql ('SELECT count(*) FROM "CircleSuspensionPeriods"'+$filter)) -eq 6) 'all periods retained'
Check ((Sql 'SELECT count(*) FROM "Circles" WHERE "IsActive"') -eq 1) 'replacement teacher and original circle still active'

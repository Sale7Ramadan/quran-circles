$teacherClient = NewClient
$tc = (Send $teacherClient GET '/api/v1/auth/csrf-token' 200).token
$tt = (Send $teacherClient POST '/api/v1/auth/login' 200 @{userName=$teacher.userName; password=$tp} '' $tc).accessToken
$studentClient = NewClient
$sc = (Send $studentClient GET '/api/v1/auth/csrf-token' 200).token
$st = (Send $studentClient POST '/api/v1/auth/login' 200 @{userName=$studentA.userName; password=$sp} '' $sc).accessToken

Sql 'UPDATE "CircleSchedules" SET "ValidFrom"=now()-interval ''4 days''; UPDATE "CircleSuspensionPeriods" SET "StartedAt"=now()-interval ''6 days'', "EndedAt"=now()-interval ''5 days'' WHERE "EndedAt" IS NOT NULL;'

$todayUrl = "$cp/teacher-attendance/today"
$reportUrl = "$path/teacher-attendance/report"
$topic = 'مخارج الحروف'
$teacherDay = Send $teacherClient GET $todayUrl 200 $null $tt
Check ($teacherDay.date -eq $date -and $teacherDay.canSubmit -and !$teacherDay.submittedAt) 'teacher reads own circle and Damascus date'

$before = Send $managerClient GET "${reportUrl}?period=day&date=$date" 200 $null $mt
Check ($before.recorded -eq 0 -and $before.unrecorded -eq 1 -and !$before.items[0].lessonTopic) 'started lesson without a submission is unrecorded'
$null = Send $sa POST $todayUrl 403 @{date=$date;lessonTopic=$topic} $token
$null = Send $studentClient GET $todayUrl 403 $null $st
$null = Send $teacherClient GET $reportUrl 403 $null $tt
$null = Send $managerClient GET "/api/v1/mosques/$($other.id)/teacher-attendance/report" 404 $null $mt
$null = Send $teacherClient GET "/api/v1/mosques/$($other.id)/circles/$($circle.id)/teacher-attendance/today" 404 $null $tt
Check $true 'isolated role and mosque boundaries apply to teacher attendance'

$null = Send $teacherClient POST $todayUrl 400 @{date=$date;lessonTopic='  '} $tt
$null = Send $teacherClient POST $todayUrl 409 @{date=$today.AddDays(-1).ToString('yyyy-MM-dd');lessonTopic=$topic} $tt
$entry = Send $teacherClient POST $todayUrl 200 @{date=$date;lessonTopic="  $topic  "} $tt
$retry = Send $teacherClient POST $todayUrl 200 @{date=$date;lessonTopic=$topic} $tt
$null = Send $teacherClient POST $todayUrl 409 @{date=$date;lessonTopic='موضوع آخر'} $tt
Check (!$entry.canSubmit -and $entry.lessonTopic -eq $topic -and $entry.submittedAt -eq $retry.submittedAt) 'submission is trimmed, saved, and safe to retry'
Check ((Sql 'SELECT count(*) FROM "TeacherCheckIns"') -eq 1 -and (Sql 'SELECT count(*) FROM "AuditLogs" WHERE "Action"=81') -eq 1 -and (Sql 'SELECT count(*) FROM "AttendanceRecords"') -eq 0) 'the write creates one attendance and audit entry without altering student attendance'

$weekFirst = $today.AddDays(-((([int]$today.DayOfWeek + 1) % 7)))
$monthFirst = [DateOnly]::new($today.Year,$today.Month,1)
foreach($period in 'day','week','month') {
    $report = Send $managerClient GET "${reportUrl}?period=$period&date=$date&teacherId=$($teacher.id)" 200 $null $mt
    $expected = switch($period) { 'day' { $today } 'week' { $weekFirst } 'month' { $monthFirst } }
    $saved = $report.items | Where-Object lessonTopic -eq $topic | Select-Object -First 1
    Check ($report.from -eq $expected.ToString('yyyy-MM-dd') -and $report.to -eq $date -and
        $report.recorded -eq 1 -and $saved.teacherName -eq $teacher.fullName -and $saved.circleName -eq $circle.name) "manager sees the teacher and topic in the $period report"
}
$null=Send $managerClient GET "${reportUrl}?period=year" 400 $null $mt
$null=Send $managerClient GET "${reportUrl}?date=$($today.AddDays(1).ToString('yyyy-MM-dd'))" 400 $null $mt
Check $true 'invalid report period and future dates are rejected'
& "$pg/psql.exe" -X -q -v ON_ERROR_STOP=1 -f $TeacherAttendanceRollbackSql > "$tempdir/teacher-attendance-down.log" 2>&1
Check ((Sql 'SELECT count(*) FROM "AuditLogs" WHERE "Action"=81') -eq 1 -and (Sql 'SELECT CASE WHEN to_regclass(''public."TeacherCheckIns"'') IS NULL THEN 1 ELSE 0 END') -eq 1) 'migration rollback preserves the submitted attendance audit history'

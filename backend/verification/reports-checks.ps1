# Dot-sourced only after the attendance fixture verifies the disposable database.
$root="$path/reports"
$person="$path/students/$($studentA.id)"
$one="studentId=$($studentA.id)"
function Read-Report($suffix,$code=200,$bearer=$mt) {
  Send $managerClient GET "$root/$suffix" $code $null $bearer
}
function Get-Export($suffix,$format,$bearer=$mt){
  $req=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Get,"$root/$suffix")
  $req.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$bearer)
  $req.Headers.Add('Origin',$origin)
  $req.Headers.Add('Sec-Fetch-Site','same-origin')
  $res=$managerClient.SendAsync($req).GetAwaiter().GetResult()
  try {
    if([int]$res.StatusCode -ne 200 -or !$res.Headers.CacheControl.NoStore){throw "Export $suffix returned $($res.StatusCode)"}
    $bytes=$res.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    if($format -eq 'pdf'){
      if([Text.Encoding]::ASCII.GetString($bytes,0,5) -ne '%PDF-'){throw 'Bad PDF'}
    }else{
      $zip=[IO.Compression.ZipArchive]::new([IO.MemoryStream]::new($bytes),[IO.Compression.ZipArchiveMode]::Read)
      try{
        $entry=$zip.GetEntry('xl/worksheets/sheet1.xml')
        $reader=[IO.StreamReader]::new($entry.Open())
        try{$xml=[xml]$reader.ReadToEnd()}finally{$reader.Dispose()}
        if($xml.SelectNodes('//*[local-name()="f"]').Count -or $xml.worksheet.sheetViews.sheetView.rightToLeft -notin @('1','true')){throw 'XLSX formulas or direction'}
        $reader=[IO.StreamReader]::new($zip.GetEntry('xl/sharedStrings.xml').Open())
        try{$labels=$reader.ReadToEnd()}finally{$reader.Dispose()}
        if($labels.Contains('%')){throw 'Unexpected percentage label in XLSX'}
        if($suffix.StartsWith('overview/') -and (!$labels.Contains('طلاب بلا حلقة') -or !$labels.Contains('المواعيد المسجّلة') -or !$labels.Contains('طلاب الحلقة الآن'))){throw 'Missing overview counts in XLSX'}
      }finally{$zip.Dispose()}
    }
  }finally{$res.Dispose();$req.Dispose()}
}
Sql 'UPDATE "CircleSchedules" SET "ValidFrom"=now()-interval ''5 days''; UPDATE "CircleSuspensionPeriods" SET "StartedAt"=now()-interval ''5 days'',"EndedAt"=now()-interval ''4 days''; UPDATE "Circles" SET "CreatedAt"=now()-interval ''5 days'';'
$empty=Read-Report overview
Check ($empty.totalCount -eq 1 -and ($empty.items[0].cells[4..6] -join ',') -eq '0,0,0') 'no exams display zero counts'
Check (($empty.metrics.value -join ',') -eq '2,2,1,0') 'two students, two current teachers including one without an assignment, one active circle and no unassigned students'
$historical=Read-Report 'overview?from=2020-01-01&to=2020-01-01'
Check (($historical.metrics.value -join ',') -eq '2,2,1,0' -and $historical.items[0].cells[2] -eq 2 -and $historical.columns[2] -eq 'طلاب الحلقة الآن') 'past dates never change current roster counts'
$scoped=Read-Report "overview?circleId=$($circle.id)"
Check ($scoped.metrics.Count -eq 0) 'filtered overview omits mosque-wide counts'
Save @(@{studentId=$studentA.id;status=1},@{studentId=$studentB.id;status=2})
# Keep attempts in the history but count only successfully assessed pages.
$null=Send $sa POST "$person/recitations" 400 @{juzNumber=1;fromPage=3;toPage=5} $token
$null=Send $sa POST "$person/recitations" 400 @{juzNumber=1;fromPage=3;toPage=5;rating=5} $token
$retry=Send $sa POST "$person/recitations" 201 @{juzNumber=1;fromPage=3;toPage=5;rating=4} $token
$pass=Send $sa POST "$person/recitations" 201 @{juzNumber=1;fromPage=3;toPage=4;rating=3;recitationAt=$retry.recitationAt} $token
$latest=Send $sa GET "$person/recitations?pageSize=1" 200 $null $token
Check ($latest.items[0].id -eq $pass.id -and $latest.items[0].rating -eq 3) 'latest entry breaks equal calendar times by creation time'
$summary=Send $sa GET "$person/summary" 200 $null $token
Check ($retry.rating -eq 4 -and $summary.recitations.recordCount -eq 2 -and $summary.recitations.uniquePages -eq 2 -and $summary.recitations.totalPages -eq 2) 'partial retry counts only passed pages'
Check (((Read-Report "recitations?$one").items[0].cells[1..3] -join ',') -eq '2,2,2') 'report keeps attempts but excludes retry pages'
$null=Send $sa PATCH "$person/recitations/$($pass.id)" 400 @{version=$pass.version;rating=$null} $token
Sql ('UPDATE "RecitationRecords" SET "Rating"=NULL WHERE "Id"=''{0}''' -f $pass.id)
$legacy=Send $sa GET "$person/recitations/$($pass.id)" 200 $null $token
Check ((Send $sa GET "$person/summary" 200 $null $token).recitations.uniquePages -eq 0) 'unrated historical pages are not achievements'
$graded=Send $sa PATCH "$person/recitations/$($pass.id)" 200 @{version=$legacy.version;rating=1} $token
Check ($graded.rating -eq 1 -and (Send $sa GET "$person/summary" 200 $null $token).recitations.uniquePages -eq 2) 'assessing a legacy record counts its pages'
foreach($entry in $retry,$graded){$null=Send $sa DELETE "$person/recitations/$($entry.id)" 204 @{version=$entry.version} $token}
foreach ($p in @(1,2,1)) {
  $null=Send $sa POST "$person/recitations" 201 @{rating=2;juzNumber=1;fromPage=$p;toPage=($p+2)} $token
}
$deleted=Send $sa POST "$person/recitations" 201 @{rating=2;juzNumber=1;fromPage=8;toPage=10} $token
$null=Send $sa DELETE "$person/recitations/$($deleted.id)" 204 @{version=$deleted.version} $token
$null=Send $sa POST "$person/revisions" 400 @{juzNumber=1;fromPage=2;toPage=3;rating=5} $token
$revision=Send $sa POST "$person/revisions" 201 @{juzNumber=1;fromPage=2;toPage=3;rating=2} $token
$revisionList=Send $sa GET "$person/revisions" 200 $null $token
Check ($revision.rating -eq 2 -and $revisionList.items[0].rating -eq 2) 'revision rating is persisted and returned in the list'
$revision=Send $sa PATCH "$person/revisions/$($revision.id)" 200 @{version=$revision.version;rating=$null} $token
Check ($null -eq $revision.rating) 'revision rating can be cleared'
$null=Send $sa POST "$person/homeworks" 201 @{juzNumber=1;fromPage=2;toPage=3} $token
foreach($n in 1,2){
  $null=Send $sa POST "$person/examinations" 201 @{title="=1+$n";result=$n;questions=@(@{questionNumber=1;maxScore=10;obtainedScore=8})} $token
}
foreach($t in 'overview','circles','teachers','students','attendance','recitations','revisions','examinations'){
  $page=Read-Report $t
  Check ($page.totalCount -ge 1 -and $page.items[0].cells.Count -eq $page.columns.Count -and
    ($page.columns -join '') -notmatch '%' -and ($t -eq 'overview' -or $page.metrics.Count -eq 0)) "JSON counts $t"
}
$overview=Read-Report "overview?from=$date&to=$date"
Check (($overview.items[0].cells[2..6] -join ',') -eq '2,1 من 1,2,1,1') 'two students, one recorded day and exam counts'
$studentRows=Read-Report "students?circleId=$($circle.id)"
$firstStudent=$studentRows.items | Where-Object id -eq $studentA.id
$secondStudent=$studentRows.items | Where-Object id -eq $studentB.id
Check (($firstStudent.cells[1..7] -join ',') -eq '1,0,0,4,2,1,1' -and
  ($secondStudent.cells[1..7] -join ',') -eq '0,1,0,0,0,0,0') 'attendance, distinct pages and exam results per student'
$teaching=Read-Report 'teachers'
Check (($teaching.items[0].cells[1..6] -join ',') -eq '1,1,0,2,1,1') 'teacher attendance and exam counts'
$attendance=Read-Report "attendance?$one"
Check (($attendance.items[0].cells[1..4] -join ',') -eq '1,0,0,1') 'attendance counts with total'
$past=$today.AddDays(-4).ToString('yyyy-MM-dd')
$timeline=Read-Report "overview?from=$past&to=$date"
Check ($timeline.items[0].cells[3] -eq '1 من 4') 'five scheduled days include one suspended day'
$circles=Read-Report 'circles'
Check (($circles.items[0].cells[4..6] -join ',') -eq '2,1,1') 'circle exams, passed and failed'
$r=Read-Report "recitations?$one"
Check (($r.items[0].cells[1..3] -join ',') -eq '3,9,4') 'three overlapping ranges, nine pages, four distinct, deleted excluded'
$detail=Read-Report "students?$one&history=true"
Check ($detail.totalCount -eq 8 -and $detail.items.Count -eq 8) 'student timeline includes five activity types without multiplication'
$part=Read-Report "students?$one&history=true&pageSize=3&page=2"
Check ($part.totalCount -eq 8 -and $part.items.Count -eq 3 -and $part.items[0].id -eq $detail.items[3].id -and $part.items[0].cells[0] -eq $date) 'history pages in local day order'
$choice=Read-Report options
Check ($choice.students.Count -eq 2 -and $choice.circles.Count -eq 1) 'scoped filter choices'
$null=Read-Report 'students?from=2020-01-01&to=2021-01-01' 400
$null=Read-Report 'students?pageSize=101' 400
$null=Read-Report 'students/export?format=csv' 400
$null=Read-Report 'other' 404
$null=Send $managerClient GET "/api/v1/mosques/$($other.id)/reports/overview" 404 $null $mt
$null=Send $managerClient GET "/api/v1/mosques/$($other.id)/reports/students/export?format=pdf" 404 $null $mt
Check ($true) 'invalid requests and foreign mosque blocked'
$null=Read-Report "students?$one" 200 $gt
$null=Read-Report "students?studentId=$($studentB.id)" 404 $gt
$null=Read-Report "students/export?format=pdf&$one" 403 $gt
$null=Read-Report overview 403 $gt
Check ($true) 'guardian can view linked child only without export'
$teacherClient=NewClient;$tc=(Send $teacherClient GET '/api/v1/auth/csrf-token' 200).token
$tt=(Send $teacherClient POST '/api/v1/auth/login' 200 @{userName='attendance.teacher';password=$tp} '' $tc).accessToken
$null=Read-Report "students?$one" 200 $tt
$studentClient=NewClient;$sc=(Send $studentClient GET '/api/v1/auth/csrf-token' 200).token
$st=(Send $studentClient POST '/api/v1/auth/login' 200 @{userName='attendance.student.a';password=$sp} '' $sc).accessToken
$null=Read-Report "students?$one&history=true" 200 $st
$null=Read-Report "students?studentId=$($studentB.id)" 404 $st
$null=Read-Report "students/export?format=xlsx&$one" 403 $st
foreach($readerToken in $gt,$st) {
  $null=Read-Report "students?studentId=$($studentB.id)&circleId=$($circle.id)&history=true" 404 $readerToken
}
Check ($true) 'personal access cannot be expanded with a circle filter'
$filtered=Read-Report "students?circleId=$($circle.id)&teacherId=$($teacher.id)&pageSize=1&page=2"
Check ($filtered.totalCount -eq 2 -and $filtered.items.Count -eq 1 -and
  $filtered.items[0].id -eq $studentRows.items[1].id -and
  ($filtered.items[0].cells -join ',') -eq ($studentRows.items[1].cells -join ',')) 'combined filters preserve student counts on page two'
$mine=Read-Report overview 200 $tt
Check ($mine.metrics.Count -eq 0 -and $mine.columns.Count -eq 5) 'teacher cannot see mosque totals'
Check ($true) 'teacher and student scope'
foreach($t in 'overview','circles','teachers','students','attendance','recitations','revisions','examinations'){
  foreach($format in 'pdf','xlsx'){ Get-Export "$t/export?format=$format" $format }
  Check ($true) "PDF and XLSX $t"
}
$foundGuardian=Send $managerClient GET "$path/guardians?search=attendance.guard" 200 $null $mt
Check ($foundGuardian.totalCount -eq 1 -and $foundGuardian.items[0].userName -eq 'attendance.guardian') 'guardian picker finds existing scoped username'
Get-Export "students/export?format=xlsx&history=true&$one" xlsx $tt
Get-Export "students/export?format=pdf&circleId=$($circle.id)&teacherId=$($teacher.id)&$one" pdf
Check ($true) 'filtered student PDF and teacher export of history with formula-like title'
$null=Send $sa DELETE "$person/guardian" 204 @{linkId=$link.id} $token
$null=Read-Report "students?$one" 404 $gt
Check ($true) 'guardian access revoked immediately'
$null=Send $sa POST "$path/students/$($studentB.id)/examinations" 201 @{title='اختبار إضافي';result=1;questions=@(@{questionNumber=1;maxScore=10;obtainedScore=8})} $token
$results=Read-Report 'examinations'
$examsA=$results.items | Where-Object id -eq $studentA.id
$examsB=$results.items | Where-Object id -eq $studentB.id
Check (($examsA.cells[1..3] -join ',') -eq '2,1,1' -and
  ($examsB.cells[1..3] -join ',') -eq '1,1,0') 'exam outcomes count attempts per student'
$totals=Read-Report overview
Check (($totals.items[0].cells[4..6] -join ',') -eq '3,2,1') 'two successes and one failure from three exams'
Save @{studentId=$studentB.id;status=3;version=(B).version}
$excused=Read-Report "students?studentId=$($studentB.id)"
Check (($excused.items[0].cells[1..3] -join ',') -eq '0,0,1') 'an excuse replaces the earlier absence without counting it twice'
# Synthetic volume only inside the disposable cluster. Keep the existing three ranges unchanged.
Sql 'INSERT INTO "RecitationRecords" ("Id","StudentEnrollmentId","CircleTeacherId","CircleId","RecitationAt","JuzNumber","FromPage","ToPage","CreatedAt","CreatedByUserId")
SELECT gen_random_uuid(),"StudentEnrollmentId","CircleTeacherId","CircleId","RecitationAt","JuzNumber","FromPage","ToPage","CreatedAt","CreatedByUserId"
FROM (SELECT * FROM "RecitationRecords" WHERE "DeletedAt" IS NULL LIMIT 1) AS source CROSS JOIN generate_series(1,1993);'
$last=Read-Report "students?$one&history=true&pageSize=100&page=21"
Check ($last.totalCount -eq 2001 -and $last.items.Count -eq 1) 'history beyond export cap is still readable'
$null=Read-Report "students/export?format=xlsx&history=true&$one" 409
Check ($true) 'large export rejected instead of returning a truncated file'
$circle=Send $sa GET $cp 200 $null $token
$null=Send $sa POST "$cp/deactivate" 204 @{version=$circle.version} $token
$paused=Read-Report overview
Check (($paused.metrics.value -join ',') -eq '2,2,0,0') 'paused circle retains both student enrollments'
$null=Send $sa DELETE "$path/students/$($studentA.id)/enrollments/current" 204 @{enrollmentId=$ea.id} $token
$ended=Read-Report overview
Check (($ended.metrics.value -join ',') -eq '2,2,0,1' -and $ended.items[0].cells[2] -eq 1) 'ended enrollment updates the current totals'
$eligible=Send $managerClient GET "$path/students?status=1&isActive=true&gender=1&unenrolledOnly=true" 200 $null $mt
Check ($eligible.totalCount -eq 1 -and $eligible.items[0].id -eq $studentA.id) 'circle picker only returns matching unassigned students'
$hiddenGuardian=Send $managerClient GET "$path/guardians?search=attendance.guard" 200 $null $mt
Check ($hiddenGuardian.totalCount -eq 0) 'guardian picker keeps the link-based scope after unlinking'
$circle=Send $managerClient GET $cp 200 $null $mt
$null=Send $managerClient POST "$cp/activate" 204 @{version=$circle.version} $mt
$createdStudent=Send $managerClient POST "$path/students" 201 @{
  userName='attendance.student.c';password=(PrivateValue);fullName='طالب جديد';fatherName='أب'
  motherName='أم';gender=1;birthYear=2011;educationLevelId=$education.id;circleId=$circle.id
} $mt
$savedEnrollment=Send $managerClient GET "$path/students/$($createdStudent.id)/enrollments/current" 200 $null $mt
Check ($savedEnrollment.enrollment.circleId -eq $circle.id) 'creating from the circle enrolls the new student in the same operation'
$createdGuardian=Send $managerClient POST "$path/guardians" 201 @{
  userName='attendance.guardian.c';password=(PrivateValue);fullName='ولي جديد';phoneNumber='001'
  studentId=$createdStudent.id;relationshipConfirmed=$true
} $mt
$currentGuardian=Send $managerClient GET "$path/students/$($createdStudent.id)/guardian" 200 $null $mt
Check ($createdGuardian.id -eq $currentGuardian.id) 'creation from a student links their guardian in the same operation'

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
      }finally{$zip.Dispose()}
    }
  }finally{$res.Dispose();$req.Dispose()}
}
Sql 'UPDATE "CircleSchedules" SET "ValidFrom"=now()-interval ''5 days''; UPDATE "CircleSuspensionPeriods" SET "StartedAt"=now()-interval ''5 days'',"EndedAt"=now()-interval ''4 days''; UPDATE "Circles" SET "CreatedAt"=now()-interval ''5 days'';'
$empty=Read-Report overview
Check ($empty.totalCount -eq 1 -and $null -eq $empty.items[0].cells[3] -and $null -eq $empty.items[0].cells[5]) 'empty denominators return null'
Save @(@{studentId=$studentA.id;status=1},@{studentId=$studentB.id;status=2})
foreach ($p in @(1,2,1)) {
  $null=Send $sa POST "$person/recitations" 201 @{juzNumber=1;fromPage=$p;toPage=($p+2)} $token
}
$deleted=Send $sa POST "$person/recitations" 201 @{juzNumber=1;fromPage=8;toPage=10} $token
$null=Send $sa DELETE "$person/recitations/$($deleted.id)" 204 @{version=$deleted.version} $token
foreach($action in 'revisions','homeworks'){
  $null=Send $sa POST "$person/$action" 201 @{juzNumber=1;fromPage=2;toPage=3} $token
}
foreach($n in 1,2){
  $null=Send $sa POST "$person/examinations" 201 @{title="=1+$n";result=$n;questions=@(@{questionNumber=1})} $token
}
foreach($t in 'overview','circles','teachers','students','attendance','recitations','revisions','examinations'){
  $page=Read-Report $t
  Check ($page.totalCount -ge 1 -and $page.items[0].cells.Count -eq $page.columns.Count) "JSON $t"
}
$overview=Read-Report "overview?from=$date&to=$date"
Check ($overview.items[0].cells[3] -eq 50 -and $overview.items[0].cells[4] -eq '1 من 1' -and $overview.items[0].cells[5] -eq 50) 'attendance and exams, one recorded date'
$past=$today.AddDays(-4).ToString('yyyy-MM-dd')
$timeline=Read-Report "overview?from=$past&to=$date"
Check ($timeline.items[0].cells[4] -eq '1 من 4') 'five scheduled days include one suspended day'
$circles=Read-Report 'circles'
Check ($circles.items[0].cells[3] -eq 2 -and $circles.items[0].cells[6] -eq 2) 'circle details expose both denominators'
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
$filtered=Read-Report "students?circleId=$($circle.id)&teacherId=$($choice.teachers[0].id)&pageSize=1&page=2"
Check ($filtered.totalCount -eq 2 -and $filtered.items.Count -eq 1 -and $filtered.metrics[0].value -eq 50) 'combined filters and rate across pages'
Check ($true) 'teacher and student scope'
foreach($t in 'overview','circles','teachers','students','attendance','recitations','revisions','examinations'){
  foreach($format in 'pdf','xlsx'){ Get-Export "$t/export?format=$format" $format }
  Check ($true) "PDF and XLSX $t"
}
Get-Export "students/export?format=xlsx&history=true&$one" xlsx $tt
Get-Export "students/export?format=pdf&circleId=$($circle.id)&teacherId=$($teacher.id)&$one" pdf
Check ($true) 'filtered student PDF and teacher export of history with formula-like title'
$null=Send $sa DELETE "$person/guardian" 204 @{linkId=$link.id} $token
$null=Read-Report "students?$one" 404 $gt
Check ($true) 'guardian access revoked immediately'
$null=Send $sa POST "$path/students/$($studentB.id)/examinations" 201 @{title='اختبار إضافي';result=1;questions=@(@{questionNumber=1})} $token
$weighted=Read-Report 'examinations?pageSize=1'
Check ($weighted.metrics[0].value -eq 66.7) 'two successes across three exams instead of averaging 50 and 100'
# Synthetic volume only inside the disposable cluster. Keep the existing three ranges unchanged.
Sql 'INSERT INTO "RecitationRecords" ("Id","StudentEnrollmentId","CircleTeacherId","CircleId","RecitationAt","JuzNumber","FromPage","ToPage","CreatedAt","CreatedByUserId")
SELECT gen_random_uuid(),"StudentEnrollmentId","CircleTeacherId","CircleId","RecitationAt","JuzNumber","FromPage","ToPage","CreatedAt","CreatedByUserId"
FROM (SELECT * FROM "RecitationRecords" WHERE "DeletedAt" IS NULL LIMIT 1) AS source CROSS JOIN generate_series(1,1993);'
$last=Read-Report "students?$one&history=true&pageSize=100&page=21"
Check ($last.totalCount -eq 2001 -and $last.items.Count -eq 1) 'history beyond export cap is still readable'
$null=Read-Report "students/export?format=xlsx&history=true&$one" 409
Check ($true) 'large export rejected instead of returning a truncated file'

#Requires -Version 7.2
[CmdletBinding()]
param(
    [ValidateSet('Seed','Verify','Credentials')][string]$Action='Seed',
    [ValidateSet('All','SuperAdmin','MosqueAdmin','Teacher','Student','Guardian')][string]$Role='All',
    [string]$ApiBaseUrl='https://localhost:7143',
    [string]$WebOrigin='https://localhost:4200',
    [string]$LocalDirectory=(Join-Path $PSScriptRoot '.local')
)
$ErrorActionPreference='Stop'
# This helper provisions labelled demo data through the normal APIs; no SQL or policy overrides.
function LocalHttps([string]$value) {
    $uri=[Uri]$value
    if(!$uri.IsAbsoluteUri -or $uri.Scheme-ne 'https' -or !$uri.IsLoopback -or $uri.UserInfo -or $uri.Query -or $uri.Fragment -or $uri.AbsolutePath-ne '/') {
        throw 'Use an HTTPS loopback origin without a path, credentials or query.'
    }
    return $uri.GetLeftPart([UriPartial]::Authority)
}
$ApiBaseUrl=LocalHttps $ApiBaseUrl
$WebOrigin=LocalHttps $WebOrigin
$LocalDirectory=[IO.Path]::GetFullPath($LocalDirectory)
$defaultLocal=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '.local'))
$tempRoot=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)+[IO.Path]::DirectorySeparatorChar
if($LocalDirectory-ne $defaultLocal -and !$LocalDirectory.StartsWith($tempRoot,[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Credentials must stay in backend/.local or an isolated TEMP directory.'
}
$statePath=Join-Path $LocalDirectory 'demo-state.json'
$credentialsPath=Join-Path $LocalDirectory 'demo-credentials.json'
$loginPath=Join-Path $LocalDirectory 'demo-logins.txt'
if($Action-eq 'Credentials') {
    if(!(Test-Path -LiteralPath $loginPath)){throw 'Run Seed first.'}
    Write-Output "Login details: $loginPath"
    return
}
$clients=[Collections.Generic.List[object]]::new()
function DemoClient {
    $handler=[Net.Http.HttpClientHandler]::new()
    $handler.CookieContainer=[Net.CookieContainer]::new()
    $client=[Net.Http.HttpClient]::new($handler)
    $client.BaseAddress=[Uri]$ApiBaseUrl
    $client.Timeout=[TimeSpan]::FromSeconds(45)
    $value=@{Client=$client;Token='';Csrf=''}
    $clients.Add($value)
    return $value
}
function DemoApi($session,[string]$method,[string]$route,[int]$expected=200,$body=$null) {
    $request=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),$route)
    try {
        $request.Headers.Add('Origin',$WebOrigin)
        $request.Headers.Add('Sec-Fetch-Site','same-origin')
        if($session.Token){$request.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$session.Token)}
        if($session.Csrf){$request.Headers.Add('X-CSRF-Token',$session.Csrf)}
        if($null-ne $body){$request.Content=[Net.Http.StringContent]::new(($body|ConvertTo-Json -Depth 8 -Compress),[Text.Encoding]::UTF8,'application/json')}
        $response=$session.Client.SendAsync($request).GetAwaiter().GetResult()
        try {
            if([int]$response.StatusCode-ne $expected) {
                $wait=if($response.Headers.RetryAfter){' Respect Retry-After before trying again.'}else{''}
                throw "Demo API $method $route expected $expected; received $([int]$response.StatusCode).$wait No automatic retry was made."
            }
            if($expected-eq 204 -or $expected-ge 400){return}
            return $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()|ConvertFrom-Json
        }finally{$response.Dispose()}
    }finally{$request.Dispose()}
}
function DemoLogin([string]$userName,[string]$password) {
    $session=DemoClient
    $session.Csrf=(DemoApi $session GET '/api/v1/auth/csrf-token').token
    $session.Token=(DemoApi $session POST '/api/v1/auth/login' 200 @{userName=$userName;password=$password}).accessToken
    return $session
}
function SaveDemoState {
    $script:state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding utf8
}
function CheckDemo([bool]$condition,[string]$label) {
    if(!$condition){throw "Demo verification failed: $label"}
    Write-Output "PASS: $label"
}
function ReadDemoFiles {
    if(!(Test-Path -LiteralPath $statePath) -or !(Test-Path -LiteralPath $credentialsPath)){throw 'Run Seed first.'}
    $script:state=Get-Content -Raw -LiteralPath $statePath|ConvertFrom-Json -AsHashtable
    $script:credentials=Get-Content -Raw -LiteralPath $credentialsPath|ConvertFrom-Json
    if($script:state.formatVersion-ne 1 -or $script:state.apiBaseUrl-ne $ApiBaseUrl -or $script:state.webOrigin-ne $WebOrigin) {
        throw 'The existing demo manifest belongs to a different API origin. No changes made.'
    }
}
function VerifyDemo($admin=$null) {
    foreach($account in $script:credentials.accounts) {
        if($Role-ne 'All' -and $account.role-ne $Role){continue}
        $session=if($account.role-eq 'SuperAdmin' -and $null-ne $admin){$admin}else{DemoLogin $account.userName $account.password}
        $me=DemoApi $session GET '/api/v1/auth/me'
        CheckDemo ($me.role-eq $account.role) "$($account.userName) logs in as $($account.role)"
        $m=$script:state.mosqueId;$a=$script:state.studentId;$b=$script:state.secondStudentId;$c=$script:state.circleId
        switch($account.role) {
            'SuperAdmin' {
                $list=DemoApi $session GET "/api/v1/mosques/$m"
                CheckDemo ($list.id-eq $m) 'SuperAdmin reads demo mosque'
            }
            'MosqueAdmin' {
                $list=DemoApi $session GET '/api/v1/mosques'
                CheckDemo (@($list.items|Where-Object id -eq $m).Count-eq 1) 'manager sees assigned mosque'
                $null=DemoApi $session GET '/api/v1/mosque-admins' 403
                CheckDemo ($true) 'manager cannot administer global manager accounts'
            }
            'Teacher' {
                $null=DemoApi $session GET '/api/v1/teacher/profile'
                $list=DemoApi $session GET '/api/v1/teacher/circles'
                CheckDemo (@($list.items|Where-Object circleId -eq $c).Count-eq 1) 'teacher reads own circles'
                $null=DemoApi $session GET '/api/v1/mosque-admins' 403
            }
            'Student' {
                $studentProfile=DemoApi $session GET '/api/v1/student/profile'
                $null=DemoApi $session GET '/api/v1/student/summary'
                $null=DemoApi $session GET '/api/v1/student/attendance/summary'
                CheckDemo ($studentProfile.id-in @($a,$b)) 'student reads own profile and summaries'
                $null=DemoApi $session GET '/api/v1/mosque-admins' 403
            }
            'Guardian' {
                $children=DemoApi $session GET '/api/v1/guardian/children'
                CheckDemo (@($children.items|Where-Object id -eq $a).Count-eq 1) 'guardian sees linked child'
                $null=DemoApi $session GET "/api/v1/guardian/children/$a/summary"
                $null=DemoApi $session GET "/api/v1/guardian/children/$b/summary" 404
                CheckDemo ($true) 'guardian cannot read unlinked child'
            }
        }
    }
}
try {
    $public=DemoClient
    $document=DemoApi $public GET '/openapi/v1.json'
    if($document.info.title-ne 'Quran Circles API'){throw 'Expected Development OpenAPI document was not found.'}
    if($Action-eq 'Verify'){ReadDemoFiles;if($script:state.status-ne 'Complete'){throw 'Demo setup is incomplete.'};VerifyDemo;return}
    if(Test-Path -LiteralPath $statePath) {
        ReadDemoFiles
        if($script:state.status-ne 'Complete'){throw 'Previous setup is incomplete. Inspect the local manifest; no automatic create/reset/retry.'}
        Write-Output "Demo data already exists. No accounts, passwords or records were changed. Login details: $loginPath"
        return
    }
    if(Test-Path -LiteralPath $credentialsPath){throw 'Unpaired credentials file exists. Inspect the local folder before another setup.'}
    $adminPassword=$env:DevelopmentAdmin__Password
    if(!$adminPassword) {
        $raw=& dotnet user-secrets list --json --project (Join-Path $PSScriptRoot 'src/QuranCircles.Api')
        if($LASTEXITCODE-ne 0){throw 'Cannot read local development configuration.'}
        try {
            $settings=ConvertFrom-Json -InputObject ($raw-join [Environment]::NewLine)
            $adminPassword=$settings.'DevelopmentAdmin:Password'
            if(!$adminPassword){$adminPassword=$settings.DevelopmentAdmin.Password}
        }catch{throw 'Cannot parse local development configuration; no values were printed.'}
        finally{$raw=$null;$settings=$null}
    }
    if(!$adminPassword){throw 'Initial admin password is not configured. Use the local setup instructions; no account was changed.'}
    $admin=DemoLogin 'admin' $adminPassword
    $me=DemoApi $admin GET '/api/v1/auth/me'
    if($me.role-ne 'SuperAdmin'){throw 'The local admin must have SuperAdmin role.'}
    $existingManagers=DemoApi $admin GET '/api/v1/mosque-admins?search=demo.manager&pageSize=100'
    if(@($existingManagers.items|Where-Object userName -eq 'demo.manager').Count) {
        throw 'Demo accounts already exist but their local manifest is missing. Use the original backend/.local files; no business data was changed.'
    }
    New-Item -ItemType Directory -Path $LocalDirectory -Force|Out-Null
    $password='QC-Demo-'+[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(12))+'!'
    $script:credentials=@{accounts=@(
        @{userName='admin';role='SuperAdmin';password=$adminPassword},
        @{userName='demo.manager';role='MosqueAdmin';password=$password},
        @{userName='demo.teacher';role='Teacher';password=$password},
        @{userName='demo.student';role='Student';password=$password},
        @{userName='demo.student2';role='Student';password=$password},
        @{userName='demo.guardian';role='Guardian';password=$password}
    )}
    $script:credentials|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $credentialsPath -Encoding utf8
    $lines=@('LOCAL DEVELOPMENT DEMO LOGINS','Website: '+$WebOrigin+'/login','', 'SuperAdmin and MosqueAdmin use the admin website. Other roles currently use API; Flutter screens are not implemented.','')
    foreach($entry in $script:credentials.accounts){$lines+=@("Role: $($entry.role)","Username: $($entry.userName)","Password: $($entry.password)",'')}
    $lines|Set-Content -LiteralPath $loginPath -Encoding utf8
    $adminPassword=$null
    $script:state=@{formatVersion=1;status='Creating';apiBaseUrl=$ApiBaseUrl;webOrigin=$WebOrigin;createdAt=[DateTimeOffset]::UtcNow.ToString('O')}
    SaveDemoState
    $mosque=DemoApi $admin POST '/api/v1/mosques' 201 @{name='جامع التجربة المحلية';description='بيانات تجريبية للمراجعة اليدوية';isActive=$true}
    $script:state.mosqueId=$mosque.id;SaveDemoState
    $m="/api/v1/mosques/$($mosque.id)"
    $manager=DemoApi $admin POST '/api/v1/mosque-admins' 201 @{userName='demo.manager';password=$password}
    $script:state.managerUserId=$manager.id;SaveDemoState
    $null=DemoApi $admin POST "$m/admins" 201 @{userId=$manager.id}
    $teacher=DemoApi $admin POST "$m/teachers" 201 @{userName='demo.teacher';password=$password;fullName='المعلم التجريبي';gender=1;phoneNumber='0000000000'}
    $script:state.teacherId=$teacher.id;SaveDemoState
    $level=DemoApi $admin POST "$m/circle-levels" 201 @{name='مستوى تجريبي';displayOrder=1}
    $script:state.circleLevelId=$level.id;SaveDemoState
    $week=@(0..6|ForEach-Object {@{dayOfWeek=$_;startTime='08:00:00';endTime='09:00:00'}})
    foreach($kind in @('circleId','transferCircleId')){
        $name=if($kind-eq 'circleId'){'حلقة التجربة الأولى'}else{'حلقة النقل التجريبية'}
        $circle=DemoApi $admin POST "$m/circles" 201 @{name=$name;gender=1;levelId=$level.id;schedules=@()}
        $script:state[$kind]=$circle.id;SaveDemoState
        $cp="$m/circles/$($circle.id)"
        $null=DemoApi $admin PUT "$cp/teacher" 200 @{version=$circle.version;teacherId=$teacher.id}
        $circle=DemoApi $admin GET $cp
        $null=DemoApi $admin PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week}
        $circle=DemoApi $admin GET $cp
        $null=DemoApi $admin POST "$cp/activate" 204 @{version=$circle.version}
    }
    $levels=@(DemoApi $admin GET '/api/v1/education-levels?isActive=true')
    $education=if($levels.Count){$levels[0]}else{DemoApi $admin POST '/api/v1/education-levels' 201 @{name='تحصيل تجريبي';displayOrder=100}}
    foreach($kind in @('studentId','secondStudentId')){
        $name=if($kind-eq 'studentId'){'أحمد التجريبي'}else{'عمر التجريبي'}
        $username=if($kind-eq 'studentId'){'demo.student'}else{'demo.student2'}
        $student=DemoApi $admin POST "$m/students" 201 @{userName=$username;password=$password;fullName=$name;fatherName='أب تجريبي';motherName='أم تجريبية';gender=1;birthYear=2012;country='سوريا';educationLevelId=$education.id;circleId=$script:state.circleId}
        $script:state[$kind]=$student.id;SaveDemoState
    }
    $guardian=DemoApi $admin POST "$m/guardians" 201 @{userName='demo.guardian';password=$password;fullName='ولي الأمر التجريبي';phoneNumber='0000000000';studentId=$script:state.studentId;relationshipConfirmed=$true}
    $script:state.guardianId=$guardian.guardian.id;SaveDemoState
    # Set today's demo schedule after all real API enrollments. No backdating or direct SQL.
    $zone=[TimeZoneInfo]::FindSystemTimeZoneById('Asia/Damascus')
    $local=[TimeZoneInfo]::ConvertTime([DateTimeOffset]::UtcNow,$zone)
    $start=$local.AddSeconds(20)
    if($start.Date-ne $local.Date -or $start.TimeOfDay-gt [TimeSpan]::FromHours(23.5)) {
        throw 'Today is almost over. Demo people were created; finish the attendance setup on a normal daytime run after reviewing the manifest.'
    }
    $today=[DateOnly]::FromDateTime($local.DateTime).ToString('yyyy-MM-dd')
    $day=([int]$local.DayOfWeek+1)%7
    $week[$day].startTime=$start.ToString('HH:mm:ss')
    $week[$day].endTime='23:59:00'
    $cp="$m/circles/$($script:state.circleId)"
    $circle=DemoApi $admin GET $cp
    $null=DemoApi $admin PUT "$cp/schedules" 200 @{version=$circle.version;schedules=$week}
    $script:state.sessionDate=$today;$script:state.sessionStartsAt=$start.ToString('HH:mm:ss');SaveDemoState
    $studentPath="$m/students/$($script:state.studentId)"
    $null=DemoApi $admin POST "$studentPath/recitations" 201 @{juzNumber=1;fromPage=1;toPage=2;memorizationText='حفظ تجريبي';recitationText='تسميع تجريبي';notes='سجل لتجربة العرض والتعديل'}
    $null=DemoApi $admin POST "$studentPath/revisions" 201 @{juzNumber=1;fromPage=3;toPage=4;revisionText='مراجعة تجريبية';notes='راجع الفروقات بعد التعديل'}
    $null=DemoApi $admin POST "$studentPath/homeworks" 201 @{juzNumber=1;fromPage=5;toPage=6;description='واجب تجريبي';dueDate=$local.AddDays(1).ToString('yyyy-MM-dd')}
    Write-Output "Demo attendance starts at $($start.ToString('HH:mm:ss')) Asia/Damascus; waiting briefly for its actual start."
    while([DateTimeOffset]::UtcNow-lt $start.ToUniversalTime()){Start-Sleep -Milliseconds 200}
    $null=DemoApi $admin PATCH "$cp/attendance?date=$today" 204 @{students=@(
        @{studentId=$script:state.studentId;status=2;notes='غياب تجريبي للتصحيح'},
        @{studentId=$script:state.secondStudentId;status=1}
    )}
    $script:state.status='Complete';SaveDemoState
    $password=$null
    VerifyDemo $admin
    Write-Output "Demo data is ready. Login details: $loginPath"
}finally{
    foreach($session in $clients){
        if($session.Token){
            try{$null=DemoApi $session POST '/api/v1/auth/logout' 204 @{}}catch{Write-Warning 'A probe logout was not confirmed. No automatic retry.'}
        }
        $session.Client.Dispose()
    }
    $script:credentials=$null
}

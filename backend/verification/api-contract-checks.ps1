# Loaded only after attendance-integration verifies the temporary PostgreSQL cluster.
$raw = $sa.GetStringAsync('/openapi/v1.json').GetAwaiter().GetResult()
$document = $raw | ConvertFrom-Json -AsHashtable -Depth 100
$index = & "$PSScriptRoot/api-index.ps1" -Document $document
$expected = Get-Content -LiteralPath "$PSScriptRoot/api-v1.md"
Check (($index -join "`n") -ceq ($expected -join "`n")) 'all v1 methods, routes, payload names, success statuses and response types match the reviewed index'
$operations = @{}
foreach ($route in $document.paths.Keys) {
    foreach ($method in $document.paths[$route].Keys) {
        $op = $document.paths[$route][$method]
        $id = $op.operationId
        if (!$id -or $operations.ContainsKey($id)) { throw "Missing or duplicate operationId on $method $route" }
        $operations[$id] = $op
        $public = $route.StartsWith('/api/v1/library/') -or $route -in @(
            '/api/v1/auth/login','/api/v1/auth/refresh','/api/v1/auth/csrf-token')
        if ($public -eq [bool]$op.security -or (!$public -and !$op.security[0].Contains('Bearer'))) {
            throw "Unexpected auth metadata on $id"
        }
        $success = @($op.responses.Keys -like '2*')
        if (!$success.Count) { throw "No success response for $id" }
        foreach ($code in $success) {
            if (($code -eq '204') -eq [bool]$op.responses[$code].content) { throw "Invalid content on $id/$code" }
        }
        if (!$public -and $op.responses['401'].content['application/problem+json'].schema.'$ref' -ne '#/components/schemas/ApiProblem') {
            throw "Missing error contract on $id"
        }
    }
}
Check ($operations.Count -gt 0) 'v1 routes, unique operation IDs, auth and response content'
$refs = [regex]::Matches($raw, '"\$ref"\s*:\s*"#/components/schemas/([^"]+)"')
foreach ($ref in $refs) {
    if (!$document.components.schemas.Contains($ref.Groups[1].Value)) { throw "Broken OpenAPI schema reference: $ref" }
}
Check ($refs.Count -gt 0 -and $document.components.securitySchemes.Bearer.scheme -eq 'bearer') 'resolved schemas and bearer scheme'
Check ($operations.Students_Create.responses.Contains('201') -and !$operations.Students_Create.responses.Contains('200') -and
    $operations.CircleAttendance_Save.responses.Contains('204') -and
    $operations.CircleAttendance_Save.responses.Contains('409')) 'creation, empty save and conflict'
Check (($operations.CircleAttendance_Summary.parameters.name -join ',') -eq 'mosqueId,circleId,fromDate,toDate' -and
    $operations.StudentAttendance_Summary.parameters.name -contains 'status' -and
    $operations.StudentAttendance_Summary.parameters.name -notcontains 'pageSize') 'only effective attendance filters are advertised'
$upload = $operations.AdminLibrary_Upload
Check ($upload.responses.Contains('201') -and $upload.responses.Contains('200') -and
    $upload.requestBody.content['multipart/form-data'].schema.required -contains 'file' -and
    @($upload.parameters | Where-Object { $_.in -eq 'header' -and $_.required }).Count -eq 2) 'multipart file, version and upload retry'
Check ($operations.PublicLibrary_FileById.responses['206'].content.Contains('audio/mpeg') -and
    $operations.Reports_Export.responses['200'].content.Contains('application/pdf') -and
    $operations.Reports_Options.responses['200'].content['application/json'].schema.'$ref' -eq '#/components/schemas/ReportChoices') 'range, export and options'
Check ($operations.Auth_Login.parameters.name -contains 'X-Client' -and
    $operations.Auth_Refresh.parameters.name -contains 'X-CSRF-Token' -and
    $operations.Reports_Options.description -notmatch 'Guardian|Teacher') 'client headers and role intersection'

# Native transport: neither browser metadata nor a cookie jar.
$handler = [Net.Http.HttpClientHandler]::new()
$handler.UseCookies = $false
$mobile = [Net.Http.HttpClient]::new($handler)
$mobile.BaseAddress = [Uri]$origin
$mobile.DefaultRequestHeaders.Add('X-Client','Android')
function Invoke-Mobile($method, $route, [int]$expected, $payload=$null, $jwt='') {
    $res = $null
    $req = [Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),$route)
    try {
        if ($jwt) { $req.Headers.Authorization = [Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$jwt) }
        if ($null -ne $payload) {
            $req.Content = [Net.Http.StringContent]::new(($payload | ConvertTo-Json -Depth 8 -Compress),[Text.Encoding]::UTF8,'application/json')
        }
        $res = $mobile.SendAsync($req).GetAwaiter().GetResult()
        if ([int]$res.StatusCode -ne $expected) { throw "$method $route expected $expected got $([int]$res.StatusCode)" }
        $json = $res.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        if ($expected -eq 204) {
            if ($json) { throw 'Unexpected body on 204' }
            return
        }
        $value = $json | ConvertFrom-Json
        if ($expected -ge 400 -and ($res.Content.Headers.ContentType.MediaType -ne 'application/problem+json' -or
            $value.status -ne $expected -or !$value.code -or !$value.traceId -or !$value.title)) {
            throw "Malformed API problem for $route"
        }
        return $value
    } finally {
        if ($res) { $res.Dispose() }
        $req.Dispose()
    }
}

# Compare SQL calls for the same endpoint with two different page sizes.
function Measure-Roster([int]$size) {
    $count = 'SELECT coalesce(sum(calls),0) FROM pg_stat_statements(false) WHERE userid = ''probe_app''::regrole'
    $start = [long](Sql $count)
    $timer = [Diagnostics.Stopwatch]::StartNew()
    $page = Invoke-Mobile GET "/api/v1/teacher/circles/$($circle.id)/students?pageSize=$size" 200 $null $teacherJwt
    $timer.Stop()
    if ($page.items.Count -ne $size -or $page.totalCount -ne 30) { throw 'Roster pagination failed' }
    [pscustomobject]@{ calls = [long](Sql $count) - $start; ms = $timer.ElapsedMilliseconds }
}

try {
    $null = Invoke-Mobile GET '/api/v1/library/categories' 200
    $null = Invoke-Mobile GET '/api/v1/teacher/circles' 401
    $invalid = Invoke-Mobile POST '/api/v1/auth/login' 400 @{}
    Check ($invalid.code -eq 'VALIDATION_ERROR' -and $invalid.errors) 'public library, auth boundary and invalid fields'

    $mobile.DefaultRequestHeaders.Add('Origin',$origin)
    $null = Invoke-Mobile POST '/api/v1/auth/login' 403 @{userName='attendance.teacher';password=$tp}
    $null = $mobile.DefaultRequestHeaders.Remove('Origin')
    $native = Invoke-Mobile POST '/api/v1/auth/login' 200 @{userName='attendance.teacher';password=$tp;deviceName='API test'}
    $next = Invoke-Mobile POST '/api/v1/auth/refresh' 200 @{refreshToken=$native.refreshToken}
    $teacherJwt = $next.accessToken
    $me = Invoke-Mobile GET '/api/v1/auth/me' 200 $null $teacherJwt
    Check ($me.role -eq 'Teacher' -and $native.refreshToken -and $next.refreshToken -and
        $native.refreshToken -cne $next.refreshToken) 'native login, token rotation and current role'
    $groups = Invoke-Mobile GET '/api/v1/teacher/circles' 200 $null $teacherJwt
    Check ($groups.items[0].circleId -eq $circle.id -and $groups.items[0].mosqueId -eq $mosque.id) 'teacher receives both scope IDs'
    Sql 'CREATE EXTENSION pg_stat_statements'
    # Exercise provisioning via the real endpoints and keep the total under the API rate limit.
    foreach ($i in 3..30) {
        $added = Send $sa POST "$path/students" 201 @{
            userName="contract.student.$i";password=(PrivateValue);fullName="طالب تجربة $i"
            fatherName='أب';motherName='أم';gender=1;birthYear=2010;educationLevelId=$education.id
        } $token
        $null = Send $sa POST "$path/students/$($added.id)/enrollments" 201 @{circleId=$circle.id} $token
    }
    $null = Measure-Roster 1
    # The background worker shares the role. Compare quiet samples to avoid counting a polling cycle.
    $one = 1..3 | ForEach-Object { Measure-Roster 1 } | Sort-Object calls | Select-Object -First 1
    $page = 1..3 | ForEach-Object { Measure-Roster 30 } | Sort-Object calls | Select-Object -First 1
    Write-Output "Roster 1/30 students: SQL $($one.calls)/$($page.calls), HTTP $($one.ms)/$($page.ms) ms"
    Check ($one.calls -gt 0 -and $one.calls -eq $page.calls) 'roster query count stable for one and thirty students'

    $row = @{ studentId=$studentA.id; status=2; notes='ملاحظة' }
    Invoke-Mobile PATCH $url 204 @{students=@($row)} $teacherJwt
    $saved = A
    $row.Remove('notes')
    $row.status = 1
    $row.version = $saved.version
    Invoke-Mobile PATCH $url 204 @{students=@($row)} $teacherJwt
    $conflict = Invoke-Mobile PATCH $url 409 @{students=@($row)} $teacherJwt
    $current = A
    Check ($conflict.code -eq 'CONFLICT' -and $current.notes -eq 'ملاحظة') 'stale version and omitted notes'
    $row.version = $current.version
    $row.notes = $null
    Invoke-Mobile PATCH $url 204 @{students=@($row)} $teacherJwt
    Check ($null -eq (A).notes) 'explicit null clears notes'

    $studentSession = Invoke-Mobile POST '/api/v1/auth/login' 200 @{userName='attendance.student.a';password=$sp}
    $ownRows = Invoke-Mobile GET '/api/v1/student/attendance' 200 $null $studentSession.accessToken
    $null = Invoke-Mobile GET '/api/v1/teacher/circles' 403 $null $studentSession.accessToken
    Check ($ownRows.items.Count -eq 1 -and $ownRows.items[0].status -eq 1) 'student only sees own record'
    $guardianSession = Invoke-Mobile POST '/api/v1/auth/login' 200 @{userName='attendance.guardian';password=$gp}
    $children = Invoke-Mobile GET '/api/v1/guardian/children' 200 $null $guardianSession.accessToken
    $null = Invoke-Mobile GET "/api/v1/guardian/children/$($studentA.id)/attendance" 200 $null $guardianSession.accessToken
    $null = Invoke-Mobile GET "/api/v1/guardian/children/$($studentB.id)/attendance" 404 $null $guardianSession.accessToken
    Check ($children.items.Count -eq 1 -and $children.items[0].id -eq $studentA.id) 'guardian limited to linked students'
    Invoke-Mobile POST '/api/v1/auth/logout' 204 $null $teacherJwt
    $null = Invoke-Mobile GET '/api/v1/auth/me' 401 $null $teacherJwt
    $unaffected = Invoke-Mobile GET '/api/v1/auth/me' 200 $null $studentSession.accessToken
    Check ($unaffected.role -eq 'Student') 'logout does not affect another user'
    $revoked = Invoke-Mobile POST '/api/v1/auth/refresh' 401 @{refreshToken=$next.refreshToken}
    Check ($revoked.code -eq 'UNAUTHORIZED') 'logout prevents renewal'
} finally { $mobile.Dispose() }

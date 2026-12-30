$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot '../src/QuranCircles.Api/bin/Debug/net11.0'
$shared=Join-Path (Split-Path (Get-Command dotnet.exe).Source) 'shared/Microsoft.AspNetCore.App'
$runtime=Get-ChildItem $shared -Directory -Filter '11.0.*' | Where-Object Name -Match '^11\.0\.\d+$' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
Add-Type -Path (Join-Path $runtime.FullName 'Microsoft.Extensions.Configuration.dll')
Add-Type -Path "$bin/QuranCircles.Data.dll"
Add-Type -Path "$bin/QuranCircles.BS.dll"
$config=[Microsoft.Extensions.Configuration.ConfigurationBuilder]::new().Build()
$time=[QuranCircles.BS.Features.Attendance.AttendanceTime]::new([TimeProvider]::System,$config)
$date=[DateOnly]::new(2026,1,5)
$start=$time.Instant($date,[TimeOnly]::new(16,0))
$circle=[QuranCircles.Data.Features.Circles.Circle]::new()
$circle.Id=[guid]::NewGuid()
$circle.CreatedAt=$start.AddDays(-8)
$row=[QuranCircles.Data.Features.Circles.CircleSchedule]::new()
$row.CircleId=$circle.Id
$row.DayOfWeek=2
$row.StartTime=[TimeOnly]::new(16,0)
$row.ValidFrom=$circle.CreatedAt
$period=[QuranCircles.Data.Features.Circles.CircleSuspensionPeriod]::new()
$period.CircleId=$circle.Id
$period.StartedAt=$start
function New-History {
  [QuranCircles.BS.Features.Circles.CircleScheduleHistory]::new($circle,
    [QuranCircles.Data.Features.Circles.CircleSchedule[]]@($row),
    [QuranCircles.Data.Features.Circles.CircleSuspensionPeriod[]]@($period),$time)
}
function Assert-Day($expected,[string]$reason,$asOf=$start.AddHours(4)){
  $actual=(New-History).IsExpectedOn($date,$asOf)
  if ($null -eq $expected ? $null -ne $actual : ($null -eq $actual -or $expected -ne $actual)) { throw "FAIL: $reason, got $actual" }
  Write-Output "PASS: $reason"
}
if ($time.ZoneId -ne 'Asia/Damascus' -or $start.Hour -ne 13 -or $start.Kind -ne 'Utc') { throw 'Unexpected zone conversion' }
Assert-Day $false 'pause starts at 16:00'
$period.StartedAt=$start.AddHours(-2)
Assert-Day $false 'pause starts before 16:00'
$period.EndedAt=$start
Assert-Day $true 'pause ends at 16:00'
$period.StartedAt=$start.AddHours(2)
$period.EndedAt=$null
Assert-Day $true 'pause at 18:00 preserves earlier session'
Assert-Day $false 'a future session has not yet started' ($start.AddSeconds(-1))
$row.ValidTo=$start
Assert-Day $false 'schedule end is exclusive'
$row.ValidTo=$null
$row.ValidFrom=$start
Assert-Day $true 'schedule start is inclusive'
$row.ValidFrom=$start.AddSeconds(1)
Assert-Day $null 'incomplete migration day cannot establish absence'
$circle.CreatedAt=$row.ValidFrom
Assert-Day $false 'new circle after the start has no earlier obligation'
$circle.CreatedAt=$start.AddDays(-7)
$row.ValidFrom=$circle.CreatedAt
$period.CircleId=[guid]::NewGuid()
$period.StartedAt=$start
Assert-Day $true 'a suspension in another circle is ignored'

# 2 weekdays for the first two weeks, then 5 for the next two. Count each date only once.
$circle.CreatedAt=$start.AddDays(-1)
$boundary=$start.AddDays(14).AddHours(-1)
$weeks=[QuranCircles.Data.Features.Circles.CircleSchedule[]]@(2..6|ForEach-Object {
  $slot=[QuranCircles.Data.Features.Circles.CircleSchedule]::new()
  $slot.CircleId=$circle.Id
  $slot.DayOfWeek=$_
  $slot.StartTime=$row.StartTime
  $slot.ValidFrom=if ($_ -lt 4) { $circle.CreatedAt } else { $boundary }
  $slot
})
$period.CircleId=$circle.Id
$period.StartedAt=$start.AddDays(21)
$period.EndedAt=$start.AddDays(28)
function Count-Days($pauses) {
  $history=[QuranCircles.BS.Features.Circles.CircleScheduleHistory]::new($circle,$weeks,
      [QuranCircles.Data.Features.Circles.CircleSuspensionPeriod[]]$pauses,$time)
  @(0..27 | Where-Object { $history.IsExpectedOn($date.AddDays($_),$start.AddDays(28)) }).Count
}
if ((Count-Days @()) -ne 14 -or (Count-Days @($period)) -ne 9) {throw 'Wrong historical schedule count'}
Write-Output 'PASS: timetable change gives 14 dates, one suspended week leaves 9'

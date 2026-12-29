# Runs in the isolated HTTPS/DB fixture created by library-integration.ps1.
$cat=Manage POST categories 201 @{name='مرفقات'; displayOrder=1}
$cpath="categories/$($cat.id)"
$lesson=Manage POST contents 201 @{title='درس مرئي';categoryId=$cat.id;displayOrder=1}
$path="contents/$($lesson.id)"
$sec=Manage POST "$path/sections" 201 @{title='تطبيق';displayOrder=1;contentVersion=$lesson.version}
$lesson=Manage GET $path
$otherSection=Manage POST "$path/sections" 201 @{title='آخر';displayOrder=2;contentVersion=$lesson.version}
$lesson=Manage GET $path
$dest="sections/$($sec.id)/attachments"
function MediaRequest($method,$route,$version,$data=$null,$key=$null,$auth=$token,$copies=1){
  $req=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::new($method),"$admin/$route")
  $req.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$auth)
  $req.Headers.Add('X-Record-Version',"$version")
  if($key){$req.Headers.Add('X-Upload-Id',"$key")}
  if($null -ne $data){
    $req.Content=[Net.Http.MultipartFormDataContent]::new()
    for($i=0;$i -lt $copies;$i++){
      $part=[Net.Http.ByteArrayContent]::new($data)
      $audio=$data[0] -ne 137
      $part.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new($(if($audio){'audio/mpeg'}else{'image/png'}))
      $req.Content.Add($part,'file',$(if($audio){'test.mp3'}else{'test.png'}))
    }
  }
  $req
}
function MediaSend($req,$status){
  try{
    $res=$sa.SendAsync($req).GetAwaiter().GetResult()
    $body=$res.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    if([int]$res.StatusCode -ne $status){throw "$($req.RequestUri.AbsolutePath) wanted $status, got $([int]$res.StatusCode) $body"}
    $script:requests++
    if($body -and $status -lt 300){return $body|ConvertFrom-Json}
  }finally{$req.Dispose();if($res){$res.Dispose()}}
}
function ReadFile($route,$status,$range='',$asAdmin=$false){
  $url=if($asAdmin){"$admin/$route"}else{"$public/$route"}
  $req=[Net.Http.HttpRequestMessage]::new([Net.Http.HttpMethod]::Get,$url)
  if($range){$req.Headers.Add('Range',"bytes=$range")}
  if($asAdmin){$req.Headers.Authorization=[Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer',$token)}
  try{
    $res=$guest.SendAsync($req).GetAwaiter().GetResult()
    if([int]$res.StatusCode -ne $status){throw "READ $route expected $status got $([int]$res.StatusCode)"}
    $script:requests++
    if($status -lt 300){
      if(!$res.Headers.CacheControl.NoStore){throw 'Missing no-store'}
      return @{data=$res.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();type=$res.Content.Headers.ContentType.MediaType;range="$($res.Content.Headers.ContentRange)"}
    }
  }finally{$req.Dispose();if($res){$res.Dispose()}}
}
$bitmap=[Drawing.Bitmap]::new(32,32)
$ms=[IO.MemoryStream]::new()
try{$bitmap.Save($ms,[Drawing.Imaging.ImageFormat]::Png);$png=$ms.ToArray()}finally{$ms.Dispose();$bitmap.Dispose()}
# Valid silent MPEG-1 Layer III frames at 48 kHz, with alternating bitrates and outer ID3 tags.
[byte[]]$one=[byte[]]::new(384);$one[0]=255;$one[1]=251;$one[2]=148
[byte[]]$two=[byte[]]::new(480);$two[0]=255;$two[1]=251;$two[2]=164
[byte[]]$sound=($one+$two)*40
[byte[]]$mp3=@(73,68,51,4,0,0,0,0,0,0)+$sound+@(84,65,71)+[byte[]]::new(125)
MediaSend (MediaRequest PUT "$cpath/image" $cat.version $png) 204
MediaSend (MediaRequest PUT "$path/cover" $lesson.version $png) 204
MediaSend (MediaRequest PUT "$path/cover" $lesson.version $png) 409
$lesson=Manage GET $path
Check $lesson.hasCover 'cover saved'
$previousCover=(Get-ChildItem "$env:FileStorage__RootPath/library" -Recurse -File).FullName
Sql 'REVOKE INSERT ON "AuditLogs" FROM probe_app;'
try {
  MediaSend (MediaRequest PUT "$path/cover" $lesson.version $png) 500
  $remaining=(Get-ChildItem "$env:FileStorage__RootPath/library" -Recurse -File).FullName
  Check (@(Compare-Object $previousCover $remaining).Count -eq 0) 'rollback retains old files and removes new one'
} finally { Sql 'GRANT INSERT ON "AuditLogs" TO probe_app;' }
MediaSend (MediaRequest PUT "$path/cover" $lesson.version $png) 204
$remaining=(Get-ChildItem "$env:FileStorage__RootPath/library" -Recurse -File).FullName
Check (@(Compare-Object $previousCover $remaining).Count -eq 2 -and $remaining.Count -eq 2) 'replacement changes one physical file'
$lesson=Manage GET $path
$null=ReadFile "$path/cover" 404
Check ((ReadFile "$cpath/image" 200).type -eq 'image/webp') 'category image visible'
Check ((ReadFile "$path/cover" 200 '' $true).type -eq 'image/webp') 'preview draft cover'
$uid=[guid]::NewGuid()
MediaSend (MediaRequest POST $dest $sec.version $png $uid $mt) 403
MediaSend (MediaRequest POST $dest $sec.version $png $uid $token 2) 400
MediaSend (MediaRequest POST $dest $sec.version ([byte[]]@(255,251,144,0,1,2,3,4,5,6)) $uid) 400
MediaSend (MediaRequest POST $dest $sec.version ([byte[]]::new(30*1024*1024+1)) $uid) 413
# 75,001 frames at 24 ms each, one frame beyond thirty minutes.
$over=[byte[]]::new(75001*96)
for($offset=0;$offset -lt $over.Length;$offset+=96){
  $over[$offset]=255;$over[$offset+1]=251;$over[$offset+2]=20
}
MediaSend (MediaRequest POST $dest $sec.version $over $uid) 400
$audio=MediaSend (MediaRequest POST $dest $sec.version $mp3 $uid) 201
Check ($audio.created -and $audio.attachment.fileSizeBytes -eq $sound.Length) 'VBR audio strips ID3 only'
$retry=MediaSend (MediaRequest POST $dest $sec.version $mp3 $uid) 200
Check (!$retry.created -and $audio.attachment.id -eq $retry.attachment.id) 'lost reply returns same attachment despite stale version'
MediaSend (MediaRequest POST $dest $sec.version $png $uid) 409
MediaSend (MediaRequest POST "sections/$($otherSection.id)/attachments" $otherSection.version $mp3 $uid) 409
MediaSend (MediaRequest POST $dest $sec.version $png ([guid]::NewGuid())) 409
$file="attachments/$($audio.attachment.id)/file"
$null=ReadFile $file 404 '2-11'
$partial=ReadFile $file 206 '2-11' $true
Check ($partial.data.Length -eq 10 -and $partial.range -eq "bytes 2-11/$($sound.Length)") 'draft byte range for admin'
$uid2=[guid]::NewGuid()
$reqs=@((MediaRequest POST $dest $audio.sectionVersion $png $uid2),(MediaRequest POST $dest $audio.sectionVersion $png $uid2))
$tasks=@($reqs|ForEach-Object {$sa.SendAsync($_)})
try{
  $responses=@($tasks|ForEach-Object {$_.GetAwaiter().GetResult()})
  Check ((($responses|ForEach-Object {[int]$_.StatusCode}|Sort-Object) -join ',') -eq '200,201') 'concurrent retries commit only once'
  $script:requests+=2
}finally{foreach($x in @($responses)+$reqs){$x.Dispose()}}
$sec=(Manage GET "$path/sections")[0]
$pic=$sec.attachments[1]
Check ($sec.attachments.Count -eq 2 -and $pic.fileType -eq 'image') 'one image and one audio'
$null=Manage PUT "$dest/order" 400 @{sectionVersion=$sec.version;attachmentIds=@($pic.id,$pic.id)}
Manage PUT "$dest/order" 204 @{sectionVersion=$sec.version;attachmentIds=@($pic.id,$audio.attachment.id)}
$null=Manage POST "$path/publish" 409 @{version=$lesson.version}
$lesson=Manage GET $path
$lesson=Manage POST "$path/publish" 200 @{version=$lesson.version}
$view=Visit "sections/$($sec.id)"
Check ($view.attachments[0].id -eq $pic.id -and ($view|ConvertTo-Json -Depth 6) -notmatch 'uploadId|sha256|filePath') 'ordered DTO excludes internal keys'
$partial=ReadFile $file 206 '384-387'
Check ($partial.type -eq 'audio/mpeg' -and $partial.data[2] -eq 164) 'public seek to second frame'
$null=ReadFile $file 416 '999999-'
$null=ReadFile "$path/cover" 200
$cat=(Manage GET categories)[0]
$cat=Manage PATCH $cpath 200 @{isActive=$false;version=$cat.version}
$null=ReadFile $file 404 '4-6'
$null=ReadFile "$path/cover" 404
$null=ReadFile "$cpath/image" 404
$cat=Manage PATCH $cpath 200 @{isActive=$true;version=$cat.version}
$lesson=Manage POST "$path/unpublish" 200 @{version=$lesson.version}
$null=ReadFile $file 404
$sec=(Manage GET "$path/sections")[0]
Manage DELETE "attachments/$($pic.id)" 204 @{version=$sec.version}
$lesson=Manage GET $path
Manage DELETE $path 204 @{version=$lesson.version}
Manage DELETE $cpath 204 @{version=$cat.version}
Check (@(Get-ChildItem "$env:FileStorage__RootPath/library" -File -Recurse).Count -eq 0) 'no orphan after removal or parent cascade'
Check ((Sql 'SELECT count(DISTINCT "Action") FROM "AuditLogs" WHERE "Action" BETWEEN 76 AND 80') -eq 5) 'all media actions audited'
Check (@(Get-ChildItem "$env:FileStorage__RootPath/temp/uploads" -Filter *.part).Count -eq 0) 'temporary files cleared'

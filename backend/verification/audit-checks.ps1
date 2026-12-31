# Dot-sourced only inside the verified disposable attendance cluster.
$globalLog='/api/v1/audit-logs'
$log="$path/audit-logs"
function Read-Audit($suffix='',$status=200) { Send $managerClient GET "$log$suffix" $status $null $mt }
function Count-Audits { [int](Sql 'SELECT count(*) FROM "AuditLogs"') }
Save @(@{studentId=$studentA.id;status=2},@{studentId=$studentB.id;status=1})
Save @{studentId=$studentA.id;status=1;notes='حضر متأخراً';version=(A).version}
$count=Count-Audits
$all=Send $sa GET $globalLog 200 $null $token
$local=Read-Audit
Check ($all.totalCount -eq $count -and $local.totalCount -lt $count -and $local.totalCount -gt 3) 'system and mosque feeds differ'
Check (@($local.items | Where-Object mosqueId -ne $mosque.id).Count -eq 0) 'manager sees own mosque only'
Check ($null -eq $local.items[0].PSObject.Properties['oldValues'] -and $null -eq $local.items[0].PSObject.Properties['ipAddress']) 'no payload or IP in summary'
$entry=$local.items[0]
Check ($entry.action -eq 59 -and $entry.studentName -eq 'طالب أ' -and $entry.actorName -eq $manager.userName) 'newest first and trusted name snapshots'
$details=Read-Audit "/$($entry.id)"
Check ($details.oldValues.status -eq 2 -and $details.newValues.status -eq 1 -and $details.newValues.notes -eq 'حضر متأخراً') 'before and after data'
$filter=Read-Audit "?action=59&studentId=$($studentA.id)&userId=$($entry.userId)&entityType=AttendanceRecord&entityId=$($entry.entityId)&fromDate=$date&toDate=$date&actorName=manager"
Check ($filter.totalCount -eq 1 -and $filter.items[0].id -eq $entry.id) 'combined filters including inclusive local dates'
$next=Read-Audit '?page=2&pageSize=1'
Check ($next.items[0].id -eq $local.items[1].id -and $next.totalCount -eq $local.totalCount) 'stable pagination'
$foreign=Send $sa GET "${globalLog}?mosqueId=$($other.id)" 200 $null $token
$null=Read-Audit "/$($foreign.items[0].id)" 404
$null=Send $managerClient GET "/api/v1/mosques/$($other.id)/audit-logs" 404 $null $mt
$null=Send $managerClient GET $globalLog 403 $null $mt
$null=Send $guardianClient GET $log 403 $null $gt
$null=Read-Audit '?pageSize=101' 400
$null=Read-Audit '?fromDate=2026-12-24&toDate=2026-12-23' 400
$null=Read-Audit '?action=999' 400
Check ((Count-Audits) -eq $count) 'scope, role, invalid filters and no GET audit'
$studentPath="$path/students/$($studentA.id)"
$current=Send $sa GET $studentPath 200 $null $token
$null=Send $sa PATCH $studentPath 200 @{version=$current.version;fullName='اسم جديد';motherName='محجوب';phoneNumber='0999999999'} $token
$previous=Read-Audit ('?studentName='+[uri]::EscapeDataString('طالب أ')+'&action=59')
$renamed=Read-Audit ('?studentName='+[uri]::EscapeDataString('اسم جديد'))
Check ($previous.totalCount -eq 1 -and $renamed.totalCount -ge 5 -and $renamed.items[0].studentName -eq 'اسم جديد') 'new and historical student search across entity types'
Check (($renamed.items | Where-Object action -eq 59).studentName -eq 'طالب أ') 'rename never overwrites snapshots'
$change=Read-Audit "/$($renamed.items[0].id)"
Check ($change.oldValues.fullName -eq 'طالب أ' -and $change.newValues.fullName -eq 'اسم جديد') 'profile delta'
Check ((Sql 'SELECT count(*) FROM "AuditLogs" WHERE "NewValues"::text LIKE ''%0999999999%'' OR "NewValues"::text LIKE ''%محجوب%''') -eq 0) 'sensitive fields not persisted'
$null=Send $managerClient POST "/api/v1/users/$($studentA.userId)/deactivate" 204 @{} $mt
$account=Read-Audit "?action=5&studentId=$($studentA.id)"
Check ($account.totalCount -eq 1 -and $account.items[0].studentName -eq 'اسم جديد' -and $account.items[0].actorName -eq $manager.userName) 'student account target is distinct from the manager'
# Synthetic legacy payload with forbidden root and nested keys. No updates to audit records.
$legacy=Sql 'INSERT INTO "AuditLogs" ("UserId","MosqueId","Action","EntityType","EntityId","NewValues","CreatedAt")
SELECT "UserId","MosqueId",61,''Examination'',''legacy'',''{"PasswordHash":"secret","Title":"title","questions":[{"questionNumber":1,"token":"secret"}]}''::jsonb, now()
FROM "AuditLogs" WHERE "Action"=59 LIMIT 1 RETURNING "Id";'
$old=Read-Audit "/$legacy"
Check (!$old.entry.actorName -and $old.newValues.title -eq 'title' -and ($old | ConvertTo-Json -Depth 8) -notmatch 'secret') 'legacy record filtered recursively without inventing a name'
# Exercise rollback and idempotent upgrade only on the disposable database after stopping the host.
$apiProc.Kill($true);$apiProc.WaitForExit()
$before=Count-Audits
& "$pg/psql.exe" -X -q -v ON_ERROR_STOP=1 -1 -f $AuditRollbackSql > "$tempdir/down.log" 2>&1
Check ((Count-Audits) -eq $before) 'down preserves audit records'
& "$pg/psql.exe" -X -q -v ON_ERROR_STOP=1 -1 -f $SchemaSql > "$tempdir/reapply.log" 2>&1
Check ((Count-Audits) -eq $before -and (Sql 'SELECT count(*) FROM "AuditLogs" WHERE "ActorName" IS NOT NULL') -eq 0) 'upgrade keeps legacy names unknown'

# فحص الحضور والاختبارات وصندوق الإشعارات والأجهزة

يشغل `notifications-inbox-integration.ps1` صندوق إشعارات الولي على PostgreSQL 16 مؤقتة، بلا أجهزة أو FCM أو تنظيف.

يشغل `devices-integration.ps1` تسجيل أجهزة ولي الأمر على PostgreSQL 16 مؤقتة، بلا عامل أو FCM أو تنظيف.

يشغل `notifications-dispatch-integration.ps1` العامل والتنظيف على PostgreSQL 16 مؤقتة بلا إرسال Firebase حقيقي.

يشغل سكربتا `attendance-integration.ps1` و`examinations-integration.ps1` سير عمل حقيقياً على PostgreSQL 16 مؤقتة ومنفذ عشوائي وAPI HTTPS منفصلة. لا يستخدمان قاعدة التطوير أو كلمة مرورها. كلمات المرور والمفاتيح مؤقتة مولدة عشوائياً، ولا تُطبع. يحتاجان شهادة ASP.NET محلية موثوقة وإتاحة خدمة فحص كلمات المرور الحالية، ولا يعطلان التحقق من TLS.

من جذر المستودع، ولّد SQL من EF ثم شغّل السكربت المطلوب في عملية PowerShell مستقلة.

## صندوق الإشعارات — M-07.1

```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Notifications-Up.sql'
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/notifications-inbox-integration.ps1 -SchemaSql $probeSql
```

## تسجيل الأجهزة — M-07.2

```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Devices-Up.sql'
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/devices-integration.ps1 -SchemaSql $probeSql
```

## العامل والتنظيف — M-07.3

```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Dispatch-Up.sql'
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/notifications-dispatch-integration.ps1 -SchemaSql $probeSql
```

## الحضور وتاريخ الحلقات — M-06.1 وM-09.1

بعد بناء الحل بتكوين Debug، شغّل فحص الوقت من جذر المشروع على Windows مع PowerShell المبني على .NET 11. يفحص المواعيد بتوقيت دمشق وحدود الفترات والتغطية الجزئية وأثر تغيير الجدول. يستدعي سكربت الحضور اختبارات تاريخ الحلقات تلقائياً. استخدم SQL حتى AddCircleHistory في جميع البيئات المؤقتة لأن ملفات المنح تشمل الجدول الجديد. ملفات الرجوع للاختبارات المعزولة فقط.

```powershell
pwsh -NoProfile -File backend/verification/circle-history-time.ps1
```


```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Attendance-Up.sql'
$probeDown = Join-Path $env:TEMP 'QuranCircles-Attendance-Down.sql'
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'Up SQL generation failed' }
dotnet ef migrations script AddAuditSnapshots AddRevisionsAndHomeworks --no-transactions --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --output $probeDown
if ($LASTEXITCODE -ne 0) { throw 'Down SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/attendance-integration.ps1 -SchemaSql $probeSql -RollbackSql $probeDown
```

هذه ملفات SQL للفحص المعزول؛ **لا تطبق Down على قاعدة تطوير أو إنتاج تحتوي بيانات أعمال**. يزيل Down جدولَي الحضور، ويحافظ على Audit وأكواد 57..60 عمداً. SQL وحسابات وأدلة الاختبار المؤقتة في مجلد Attendance-isolated ضمن TEMP؛ لا حذف متكرر للمجلدات من السكربت.

النتيجة السابقة للحضور: 47 تحققاً فعلياً. يسجل الجهاز اصطناعياً داخل القاعدة المعزولة لا عبر endpoint غير منفذ؛ لا FCM أو إرسال فعلي.

## الاختبارات — M-06.2

```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Examinations-Up.sql'
$probeDown = Join-Path $env:TEMP 'QuranCircles-Examinations-Down.sql'
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'Up SQL generation failed' }
dotnet ef migrations script AddAuditSnapshots AddAttendance --no-transactions --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --output $probeDown
if ($LASTEXITCODE -ne 0) { throw 'Down SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/examinations-integration.ps1 -SchemaSql $probeSql -RollbackSql $probeDown
```

Down يزيل جدولي الاختبارات ويحافظ على Audit وأكواد 61..63. السكربت يكتشف مسارات PostgreSQL 16 على Windows أو Linux. لا FCM أو إرسال فعلي.

يعيد كل سكربت التحقق من data_directory قبل أي تجهيز، ويوقف API وPostgreSQL الخاصتين به في finally ويعيد متغيرات البيئة. يسمح بشرط فشل اصطناعي للتدقيق داخل القاعدة المؤقتة فقط لاختبار المعاملة؛ لا trigger جديد في التطبيق أو Migration. لا يعتمد على DOM أو يدعي نجاح الفحص المرئي.

## M-09.2 • تقارير على PostgreSQL مؤقت في Windows

من جذر المستودع بعد تثبيت أدوات المشروع، يبني الأمر ملف المخطط فقط. يجهز سكربت الحضور عنقود اختبار جديداً قبل استدعاء `reports-checks.ps1`. لا تشغّل الملف المساعد منفرداً.

```powershell
dotnet build backend/QuranCircles.slnx
$probeSql = Join-Path $env:TEMP ("reports-" + [guid]::NewGuid() + ".sql")
dotnet ef migrations script 0 AddAuditSnapshots --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
pwsh -NoProfile -File backend/verification/attendance-integration.ps1 -SchemaSql $probeSql -ReportsOnly
```

تشمل الحالات الأدوار والعزل وسحب ربط الولي والتداخل والحذف وأعداد الطلاب والمعلمين والحلقات والحالات المسجّلة عبر الصفحات وتغطية الإيقاف والتاريخ والتصدير. اختبارات عميل الإدارة من `frontend/admin` بالأمر `npm.cmd test`. الفحص المرئي مستقل.

## M-09.3 — التدقيق

من جذر المشروع على Windows مع PostgreSQL 16. يعمل الفحص على عنقود مؤقت ويتحقق من مساره. يشمل التراجع الفعلي على هذه القاعدة فقط. لا تمرّر قاعدة التطوير ولا تشغّل ملف audit-checks منفرداً.

```powershell
dotnet build backend/QuranCircles.slnx
if ($LASTEXITCODE) { throw 'Build failed' }
$probeSql = Join-Path $env:TEMP ("audit-" + [guid]::NewGuid() + ".sql")
$down = Join-Path $env:TEMP ("audit-down-" + [guid]::NewGuid() + ".sql")
dotnet ef migrations script 0 AddAuditSnapshots -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build --no-transactions --idempotent -o $probeSql
if ($LASTEXITCODE) { throw 'Schema failed' }
dotnet ef migrations script AddAuditSnapshots AddCircleHistory -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build --no-transactions -o $down
if ($LASTEXITCODE) { throw 'Down failed' }
pwsh -NoProfile -File backend/verification/attendance-integration.ps1 -SchemaSql $probeSql -AuditRollbackSql $down
```

## M-10 — فحص عقد API

استخدم Windows وPowerShell 7 وPostgreSQL 16 مع ملفات امتداد pg_stat_statements. تتطلب التجربة شهادة HTTPS محلية موثوقة. نفذ بناء Debug وتوليد `$probeSql` كما في M-09.3 أعلاه. لا يحتاج هذا الوضع إلى ملف التراجع.

```powershell
pwsh -NoProfile -File backend/verification/attendance-integration.ps1 -SchemaSql $probeSql -ApiContract
```

يحمل السكربت الامتداد في العنقود المؤقت فقط ثم يبني 30 طالباً عبر API ويقارن عدد أوامر الحساب التجريبي عند استرجاع طالب واحد و30. يعزل القياس عن العمل الدوري بأخذ أدنى عدد من ثلاث عينات بعد الإحماء. لا تشغّل `api-contract-checks.ps1` منفرداً.

الفحص يطابق [الفهرس](api-v1.md) مع العقد المولّد. عند تغيير عقد معتمد، راجع التغييرات أولاً. لتوليد فهرس مرشح من خادم التطوير المشغّل، استخدم من جذر المشروع ما يلي.

```powershell
$doc = (Invoke-WebRequest 'https://localhost:7143/openapi/v1.json' -NoProxy).Content | ConvertFrom-Json -Depth 100 -AsHashtable
& ./backend/verification/api-index.ps1 -Document $doc | Set-Content -Encoding utf8 ./backend/verification/api-v1.md
git diff -- backend/verification/api-v1.md
```

# فحص الحضور — M-06.1

يشغل attendance-integration.ps1 سير عمل حقيقياً على PostgreSQL 16 مؤقتة ومنفذ عشوائي وAPI HTTPS منفصلة. لا يستخدم قاعدة التطوير أو كلمة مرورها. كلمات المرور والمفاتيح مؤقتة مولدة عشوائياً، ولا تُطبع. يحتاج شهادة ASP.NET محلية موثوقة وإتاحة خدمة فحص كلمات المرور الحالية، ولا يعطل التحقق من TLS.

من جذر المستودع، ولّد SQL من EF ثم شغّل السكربت في عملية PowerShell مستقلة:

```powershell
dotnet tool restore
dotnet restore backend/QuranCircles.slnx
dotnet build backend/QuranCircles.slnx --no-restore
$probeSql = Join-Path $env:TEMP 'QuranCircles-Attendance-Up.sql'
$probeDown = Join-Path $env:TEMP 'QuranCircles-Attendance-Down.sql'
dotnet ef migrations script 0 AddAttendance --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --idempotent --no-transactions --output $probeSql
if ($LASTEXITCODE -ne 0) { throw 'Up SQL generation failed' }
dotnet ef migrations script AddAttendance AddRevisionsAndHomeworks --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --no-build --output $probeDown
if ($LASTEXITCODE -ne 0) { throw 'Down SQL generation failed' }
pwsh -NoLogo -NoProfile -File backend/verification/attendance-integration.ps1 -SchemaSql $probeSql -RollbackSql $probeDown
```

هذه ملفات SQL للفحص المعزول؛ **لا تطبق Down على قاعدة تطوير أو إنتاج تحتوي بيانات أعمال**. يزيل Down جدولَي الحضور، ويحافظ على Audit وأكواد 57..60 عمداً. SQL وحسابات وأدلة الاختبار المؤقتة في مجلد Attendance-isolated ضمن TEMP؛ لا حذف متكرر للمجلدات من السكربت.

النتيجة: 47 تحققاً فعلياً، منها الحفظ الجزئي ومصفوفة الغياب والتصحيح، no-op والملاحظات، النسخة والrollback، race لأول إدراج، نطاق المدير والمعلم والولي والطالب، الإيقاف والإغلاق، جهاز اصطناعي ومهام Outbox وإلغاؤها، قيود الحالة والفرادة والمراجع المركبة والصلاحيات، وDown ثم Up مع حفظ التدقيق. يسجل الجهاز اصطناعياً داخل القاعدة المعزولة لا عبر endpoint غير منفذ؛ لا FCM أو إرسال فعلي.

يعيد السكربت التحقق من data_directory قبل أي تجهيز، ويوقف API وPostgreSQL الخاصتين به في finally ويعيد متغيرات البيئة. يسمح بشرط فشل اصطناعي للتدقيق داخل القاعدة المؤقتة فقط لاختبار المعاملة؛ لا trigger جديد في تطبيق الحضور أو Migration. لا يعتمد على DOM أو يدعي نجاح الفحص المرئي.

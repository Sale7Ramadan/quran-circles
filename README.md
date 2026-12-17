# حلقات القرآن الكريم | Quran Circles

منصة لإدارة حلقات القرآن الكريم في الجوامع، من تسجيل الطلاب وتنظيم الحلقات إلى متابعة الحضور والحفظ والمراجعة.

**الحالة الحالية** · أُضيف أول ترحيل لقاعدة البيانات ضمن `M-01.3`. ينشئ تسعة جداول للحسابات والجلسات ورموز التجديد ويضيف الأدوار الخمسة. لا ينشئ حسابات، ولم تُنفّذ مسارات تسجيل الدخول بعد. تعرض [خارطة الطريق](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) نتائج التحقق وحدود كل مرحلة.

## تشغيل الباك إند محلياً

من جذر المستودع، استخدم PowerShell 7 و.NET SDK `11.0.101` كما في [global.json](global.json). يلزم PostgreSQL 16 مع قاعدة تطوير محلية وحساب تطبيق يملك صلاحية الاتصال بها. لا يحتاج الحساب إلى صلاحيات إدارية. لتجهيز قاعدة جديدة، طبّق الترحيل أدناه بعد حفظ سلسلة الاتصال.

1. تأكد من وجود شهادة HTTPS محلية موثوقة واسترجع الحزم.

   ```powershell
   dotnet dev-certs https --trust
   dotnet tool restore
   dotnet restore backend/QuranCircles.slnx
   ```

2. احفظ سلسلة الاتصال مرة واحدة في User Secrets. أدخلها عند الطلب بصيغة `Host=localhost;Port=5432;Database=<database>;Username=<user>;Password=<password>` بعد استبدال القيم. لا تضعها في ملفات المستودع.

   ```powershell
   $api = 'backend/src/QuranCircles.Api'
   @{ 'ConnectionStrings:QuranCircles' = (Read-Host 'PostgreSQL connection string' -MaskInput) } |
       ConvertTo-Json -Compress | dotnet user-secrets set --project $api
   ```

3. ابنِ الحل وشغّل ملف التطوير.

   ```powershell
   dotnet build backend/QuranCircles.slnx --no-restore
   dotnet run --project backend/src/QuranCircles.Api --no-build --launch-profile QuranCircles.Api
   ```

افتح [Swagger UI](https://localhost:7143/swagger) أو [مستند OpenAPI](https://localhost:7143/openapi/v1.json) في بيئة `Development`. تظهر قائمة العمليات فارغة حالياً ويعيد الجذر `/` الحالة `404` لعدم وجود مسارات أعمال بعد. لا ينشئ التشغيل قاعدة بيانات أو جداول ولا يطبّق migrations.

## تطبيق أول ترحيل على قاعدة تطوير جديدة

نفّذ الخطوات التالية مرة واحدة لكل قاعدة محلية بعد إعداد User Secrets. يستخدم المثال قاعدة `quran_circles_dev` وحساب التطبيق `quran_circles_app_dev` على المنفذ 5432. عدّل الأسماء ومسار `psql.exe` إن اختلفت إعدادات جهازك.

ولّد SQL من [ملفات الترحيل](backend/src/QuranCircles.Data/Migrations) وراجعه قبل التطبيق. يحتفظ EF Core بسجل التطبيق في `__EFMigrationsHistory`.

```powershell
$data = 'backend/src/QuranCircles.Data'
$api = 'backend/src/QuranCircles.Api'
$sql = Join-Path $env:TEMP 'QuranCircles-InitialIdentityAndSessions.sql'
dotnet ef migrations script 0 InitialIdentityAndSessions --project $data --startup-project $api --idempotent --no-transactions --output $sql
if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
Get-Content -LiteralPath $sql
```

طبّق SQL و[صلاحيات حساب التطبيق](backend/database/identity-grants.sql) معاً. يتولى `psql` إدارة معاملة واحدة ويتوقف عند أول خطأ. أدخل كلمة مرور `postgres` عند طلبها محلياً، وأبقِ سلسلة اتصال التطبيق على حسابه المحدود.

```powershell
& 'C:\Program Files\PostgreSQL\16\bin\psql.exe' -X -h localhost -p 5432 -U postgres -W `
    -d quran_circles_dev -v ON_ERROR_STOP=1 -v app_role=quran_circles_app_dev `
    --single-transaction -f $sql -f backend/database/identity-grants.sql
if ($LASTEXITCODE -ne 0) { throw 'Migration failed' }
dotnet ef migrations list --project $data --startup-project $api
```

ينبغي أن يظهر `InitialIdentityAndSessions` دون علامة `Pending`. يضيف الترحيل `SuperAdmin` كدور فقط. لا توجد كلمة مرور افتراضية أو حساب مدير جاهز.

## بنية المشروع

| المسار | المسؤولية |
|---|---|
| [Api](backend/src/QuranCircles.Api) | استقبال HTTP، تركيب الخدمات، معالجة الأخطاء والتوثيق المحلي |
| [BS](backend/src/QuranCircles.BS) | طبقة منطق الأعمال عند تنفيذ الوحدات |
| [Data](backend/src/QuranCircles.Data) | سياق EF Core وPostgreSQL ونموذج Identity والجلسات |
| [وثائق التصميم](Quran_Project_Docs/README.md) | المتطلبات والقرارات المعتمدة والمخططات |

اتجاه الاعتماد `Api → BS → Data`. يستخدم `Api` مرجعه المباشر إلى `Data` لتسجيل الخدمات فقط. تشرح [معايير API](Quran_Project_Docs/08_REST_API_AR.md) بنية الأخطاء، وتحدد [إرشادات العمل](Quran_Project_Docs/WORKING_GUIDELINES.md) أسلوب متابعة التنفيذ.

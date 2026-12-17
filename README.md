# حلقات القرآن الكريم | Quran Circles

منصة لإدارة حلقات القرآن الكريم في الجوامع، من تسجيل الطلاب وتنظيم الحلقات إلى متابعة الحضور والحفظ والمراجعة.

**الحالة الحالية** · اعتُمد أساس الباك إند `M-00`. أضيف نموذج الحسابات والأدوار والجلسات ورموز التجديد إلى EF Core ضمن `M-01.1` و`M-01.2`. لم تُنشأ الجداول بعد، ولم تُضف حسابات أو مسارات تسجيل دخول. تعرض [خارطة الطريق](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) نتائج التحقق وحدود كل مرحلة.

## تشغيل الباك إند محلياً

من جذر المستودع، استخدم PowerShell 7 و.NET SDK `11.0.101` كما في [global.json](global.json). يلزم PostgreSQL 16 مع قاعدة تطوير محلية وحساب تطبيق يملك صلاحية الاتصال بها. لا يحتاج الحساب إلى صلاحيات إدارية.

1. تأكد من وجود شهادة HTTPS محلية موثوقة واسترجع الحزم.

   ```powershell
   dotnet dev-certs https --trust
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

## بنية المشروع

| المسار | المسؤولية |
|---|---|
| [Api](backend/src/QuranCircles.Api) | استقبال HTTP، تركيب الخدمات، معالجة الأخطاء والتوثيق المحلي |
| [BS](backend/src/QuranCircles.BS) | طبقة منطق الأعمال عند تنفيذ الوحدات |
| [Data](backend/src/QuranCircles.Data) | سياق EF Core وPostgreSQL ونموذج Identity والجلسات |
| [وثائق التصميم](Quran_Project_Docs/README.md) | المتطلبات والقرارات المعتمدة والمخططات |

اتجاه الاعتماد `Api → BS → Data`. يستخدم `Api` مرجعه المباشر إلى `Data` لتسجيل الخدمات فقط. تشرح [معايير API](Quran_Project_Docs/08_REST_API_AR.md) بنية الأخطاء، وتحدد [إرشادات العمل](Quran_Project_Docs/WORKING_GUIDELINES.md) أسلوب متابعة التنفيذ.

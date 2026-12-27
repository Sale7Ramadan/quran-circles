# حلقات القرآن الكريم | Quran Circles

منصة لإدارة حلقات القرآن الكريم في الجوامع، من تسجيل الطلاب وتنظيم الحلقات إلى متابعة الحضور والحفظ والمراجعة.

**الحالة الحالية** · دُمجت الاختبارات ودفعات الإشعارات حتى M-07.3. إعادة تصميم واجهة الإدارة على فرع `feat/admin-redesign` للمراجعة؛ [تفاصيل التصميم والمراجعة](frontend/admin/REDESIGN_REVIEW.md). الإرسال الحقيقي عبر Firebase لم يُختبر على جهاز بعد. ابدأ من [دليل التجربة](MANUAL_TESTING_AR.md). الدمج لصاحب المشروع.

## تجربة واجهة الإدارة

**على الجهاز المجهّز** افتح `C:\Projects\QuranCircles` واضغط مرتين على [Start.cmd](Start.cmd). بعد التجربة اضغط مرتين على [Stop.cmd](Stop.cmd). تُحفظ البيانات محلياً داخل `backend/.local` خارج Git. راجع [دليل التجربة](MANUAL_TESTING_AR.md) للحسابات وحدود التشغيل.

**للإعداد اليدوي** شغّل Backend بإعداد Origin للواجهة، ثم `npm ci` و`npm start` داخل frontend/admin وافتح [الدخول المحلي](https://localhost:4200/login). الأوامر الكاملة وإعداد HTTPS في [دليل التشغيل](frontend/admin/README.md)، و[ترتيب القراءة وخطورة كل ملف](frontend/admin/REVIEW.md). تحتاج الخدمتين للمصادقة الفعلية. أبقي Node 24.11.1 حسب قرار صاحبه، والتنبيه المتبقي في أدوات التطوير موثق في [سجل المكتبات](frontend/admin/DEPENDENCIES.md).

## تشغيل الباك إند محلياً

من جذر المستودع، استخدم PowerShell 7.2 أو أحدث و.NET SDK `11.0.101` كما في [global.json](global.json). يلزم PostgreSQL 16 مع قاعدة تطوير محلية وحساب تطبيق يملك صلاحية الاتصال بها. لا يحتاج الحساب إلى صلاحيات إدارية.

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

3. جهّز مفتاح توقيع JWT وكلمة مرور المدير المحلي. يولّد السكربت القيم المفقودة في User Secrets، ويحافظ على الموجود منها. طبّق الترحيلات الواردة أدناه عند تجهيز قاعدة جديدة أو تحديث قاعدة التطوير.

   ```powershell
   & ./backend/setup-development.ps1
   dotnet build backend/QuranCircles.slnx --no-restore
   ```

4. بعد الترحيل، شغّل الأمر الأول مرة واحدة لإنشاء `admin` في قاعدة فارغة. الأمر خاص بـ Development ويتوقف إذا كان فيها أي حساب. يحتاج تعيين كلمة مرور إلى اتصال بخدمة فحص التسريبات. يشغّل الأمر الثاني الخادم للاستخدام المعتاد.

   ```powershell
   dotnet run --project backend/src/QuranCircles.Api --no-build --launch-profile QuranCircles.Api -- bootstrap-superadmin
dotnet run --project backend/src/QuranCircles.Api --no-build --launch-profile QuranCircles.Api
```

لإرسال Push محلياً احفظ حساب خدمة Firebase في User Secrets بالمفتاح `Firebase:CredentialsJson`. عند النشر استخدم متغير البيئة `Firebase__CredentialsJson`. غياب القيمة لا يمنع تشغيل API. لا تضع ملف الاعتماد أو قيمته في Git.

افتح [Swagger UI](https://localhost:7143/swagger) أو [OpenAPI](https://localhost:7143/openapi/v1.json) في Development. جرّب `POST /api/v1/auth/login` باسم `admin` وكلمة المرور الأولية من المفتاح `DevelopmentAdmin:Password` عبر **Manage User Secrets** لمشروع API. انسخ `accessToken` إلى **Authorize** وجرّب `GET /api/v1/auth/me`. يضيف Swagger ترويسة CSRF تلقائياً لطلبات الويب التي تحتاجها. تغيير كلمة المرور لا يحدّث سر التهيئة ولا يعيد أمر التهيئة ضبط الحساب.

## ترحيلات قاعدة التطوير

لا يطبّق بدء التشغيل أي ترحيل تلقائياً. يستخدم المثال قاعدة `quran_circles_dev` وحساب التطبيق `quran_circles_app_dev` على المنفذ 5432. عدّل الأسماء ومسار `psql.exe` إن اختلفت إعدادات جهازك.

ولّد SQL من [ملفات الترحيل](backend/src/QuranCircles.Data/Migrations) وراجعه قبل التطبيق. يحتفظ EF Core بسجل التطبيق في `__EFMigrationsHistory`.

```powershell
$data = 'backend/src/QuranCircles.Data'
$api = 'backend/src/QuranCircles.Api'
$sql = Join-Path $env:TEMP 'QuranCircles-Development.sql'
dotnet ef migrations script 0 AddExaminations --project $data --startup-project $api --idempotent --no-transactions --output $sql
if ($LASTEXITCODE -ne 0) { throw 'SQL generation failed' }
Get-Content -LiteralPath $sql
```

طبّق SQL و[صلاحيات الهوية](backend/database/identity-grants.sql) و[صلاحيات التدقيق](backend/database/auth-grants.sql) و[صلاحيات الجوامع](backend/database/mosques-grants.sql) و[صلاحيات التحصيل الدراسي](backend/database/education-levels-grants.sql) و[صلاحيات المعلمين](backend/database/teachers-grants.sql) و[صلاحيات الطلاب](backend/database/students-grants.sql) و[صلاحيات الأولياء](backend/database/guardians-grants.sql) و[صلاحيات مستويات الحلقات](backend/database/circle-levels-grants.sql) و[صلاحيات الحلقات](backend/database/circles-grants.sql) و[صلاحيات التسجيلات](backend/database/enrollments-grants.sql) و[صلاحيات الإشعارات](backend/database/notifications-grants.sql) و[صلاحيات تنظيف الإشعارات](backend/database/notifications-cleanup-grants.sql) و[صلاحيات التسميع](backend/database/recitations-grants.sql) و[صلاحيات المراجعة](backend/database/revisions-grants.sql) و[صلاحيات الواجبات](backend/database/homeworks-grants.sql) و[صلاحيات الحضور](backend/database/attendance-grants.sql) و[صلاحيات الاختبارات](backend/database/examinations-grants.sql) معاً. يتولى `psql` إدارة معاملة واحدة ويتوقف عند أول خطأ. أدخل كلمة مرور `postgres` عند طلبها محلياً، وأبقِ سلسلة اتصال التطبيق على حسابه المحدود.

```powershell
& 'C:\Program Files\PostgreSQL\16\bin\psql.exe' -X -h localhost -p 5432 -U postgres -W `
    -d quran_circles_dev -v ON_ERROR_STOP=1 -v app_role=quran_circles_app_dev `
    --single-transaction -f $sql -f backend/database/identity-grants.sql -f backend/database/auth-grants.sql -f backend/database/mosques-grants.sql -f backend/database/education-levels-grants.sql -f backend/database/teachers-grants.sql -f backend/database/students-grants.sql -f backend/database/guardians-grants.sql -f backend/database/circle-levels-grants.sql -f backend/database/circles-grants.sql -f backend/database/enrollments-grants.sql -f backend/database/notifications-grants.sql -f backend/database/notifications-cleanup-grants.sql -f backend/database/recitations-grants.sql -f backend/database/revisions-grants.sql -f backend/database/homeworks-grants.sql -f backend/database/attendance-grants.sql -f backend/database/examinations-grants.sql
if ($LASTEXITCODE -ne 0) { throw 'Migration failed' }
dotnet ef migrations list --project $data --startup-project $api
```

ينبغي أن تظهر الترحيلات السبعة عشر حتى `AddExaminations` دون علامة `Pending`. تضيف الترحيلات الأدوار الخمسة وقيم التحصيل الدراسي الأولية. أنشئ حساب التطوير كما في الخطوة الرابعة.

## تجربة إدارة الجوامع

بعد تسجيل الدخول كـ `admin` وإضافة Access Token في Swagger، أرسل `POST /api/v1/mosques` باسم الجامع. يقبل الإنشاء `name` و`description` و`address` و`phoneNumber` و`isActive`، وقيمته الافتراضية `true`.

اقرأ `version` من التفاصيل وأرسلها مع الحقول المطلوبة في `PATCH /api/v1/mosques/{mosqueId}`. غياب الحقل يحتفظ بقيمته، و`null` تمسح الحقل الاختياري. يرسل التفعيل والتعطيل الجسم `{"version":123}` بعد استبدال الرقم بالنسخة الحالية. راجع [عقود إدارة الجوامع](Quran_Project_Docs/08_REST_API_AR.md) للصلاحيات والفلترة.

لتجربة تعيين المديرين، أنشئ حساباً عبر `POST /api/v1/mosque-admins` ببيانات `userName,password,phoneNumber?`. يثبت الخادم دور `MosqueAdmin`. عيّنه عبر `POST /api/v1/mosques/{mosqueId}/admins` بالجسم `{"userId":"معرف الحساب"}`. احتفظ بـ `id` المعاد بوصفه معرّف التعيين واستخدمه في `DELETE /api/v1/mosques/{mosqueId}/admins/{assignmentId}` لإنهائه. يظل الحساب متاحاً لبقية تعييناته. يدير SuperAdmin الحسابات العامة، ويقرأ مدير الجامع قائمة التعيينات الفعالة ضمن جامعه. راجع [عقود API-02](Quran_Project_Docs/08_REST_API_AR.md) لتفاصيل التعديل والنسخ.

## تجربة التحصيل الدراسي

اقرأ `GET /api/v1/education-levels` بحساب SuperAdmin أو MosqueAdmin. تعيد القائمة مصفوفة مباشرة مرتبة حسب `displayOrder` ثم `id`، وتقبل `?isActive=true` أو `false`. أنشئ مستوى كـ SuperAdmin عبر POST بالجسم `{"name":"تحصيل جديد","displayOrder":7}`. يكون المستوى الجديد فعالاً.

أرسل `version` المقروءة مع الحقول المعدّلة إلى PATCH، أو وحدها إلى التفعيل والإيقاف وDELETE. تعاد 409 للنسخة القديمة أو الاسم المكرر أو المرجع الذي يمنع الحذف. عند التفعيل أو الإيقاف بنجاح اقرأ القائمة للحصول على النسخة الجديدة. يُضاف ارتباط الطلاب في M-03.3. التفاصيل في [API-04](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة المعلمين

بـ SuperAdmin أو مدير جامع مخول، أنشئ المعلم عبر `POST /api/v1/mosques/{mosqueId}/teachers` ببيانات `userName,password,fullName,gender,phoneNumber?`. الجنس 1 ذكر أو 2 أنثى، والهاتف اختياري. لربط حساب موجود أرسل `{"userName":"اسم الحساب الكامل","relationshipConfirmed":true}` إلى `/teachers/link` بعد التحقق الإداري من العلاقة.

اقرأ التفاصيل وأرسل `version` النصية مع الحقول المطلوبة في PATCH. يحمل إنهاء العضوية DELETE الجسم `{"membershipId":"معرف العضوية"}`، ويحفظ الحساب والعضويات الأخرى. يتاح للمعلم `GET /api/v1/teacher/profile` و`GET /api/v1/teacher/mosques`، ويعدل هاتفه عبر `PATCH /api/v1/users/me/phone` بالجسم `{"version":"النسخة المقروءة","phoneNumber":"الرقم"}` أو null لمسح الرقم.

يحتاج الحساب المشترك إلى SuperAdmin لتعديل الاسم وبيانات الحساب أو إعادة كلمة المرور والتفعيل، ويبقى تعديل الهاتف الذاتي متاحاً. اقرأ [API-03](Quran_Project_Docs/08_REST_API_AR.md) لحدود النطاق والنسخ. الحلقات والتاريخ التعليمي في M-04/M-05 والصور عند تجهيز التخزين.

## تجربة الطلاب

أنشئ الطالب عبر `POST /api/v1/mosques/{mosqueId}/students` ببيانات `userName,password,fullName,fatherName,motherName,gender,birthYear,educationLevelId`، و`country,phoneNumber,circleId` اختياريين. سنة الميلاد من 1900 حتى السنة الحالية UTC، والتحصيل المختار فعال. يبدأ الطالب بعضوية فعالة وحساب فعال. إذا أرسلت circleId يُسجّل بالحَلقة ضمن معاملة الإنشاء نفسها؛ فشل التسجيل يرجع إنشاء الحساب والعضوية والتدقيق أيضاً. تقبل القائمة `circleId` للحلقة الحالية و`levelId` لمستوى حلقتها، مع الفلاتر السابقة. يمكن إنشاء الطالب دون حلقة ثم تسجيله لاحقاً، وربط الولي بعملية مستقلة.

اقرأ القائمة أو التفاصيل واستخدم Version النصية مع PATCH. Status للعضوية 1 فعال و2 منتهٍ، وIsActive لحالة الحساب. يحمل DELETE الجسم `{"membershipId":"معرف الفترة"}`، وتعيد `POST /students/{studentId}/reactivate` بنفس الجسم إنشاء فترة جديدة في الجامع نفسه. يبقى الملف الذاتي `GET /api/v1/student/profile` متاحاً للحساب الفعال بعد إنهاء العضوية، ويستخدم مسار الهاتف الذاتي نفسه مع النسخة المقروءة. التفاصيل في [API-04](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة أولياء الأمور

بـ SuperAdmin أو مدير مخول، أرسل `userName,password,fullName,phoneNumber,studentId,relationshipConfirmed:true` إلى `POST /api/v1/mosques/{mosqueId}/guardians`. الهاتف مطلوب حتى 20 محرفاً، ويُنشأ الحساب وملفه وأول ربط في معاملة واحدة. تعيد الاستجابة `id` لفترة الربط و`studentId,linkedAt,guardian`، حيث `guardian.id` معرّف الملف. اقرأ قائمة الأولياء أو تفاصيلهم ضمن الجامع، واستخدم `guardian.version` النصية مع PATCH لتعديل الاسم أو اسم الدخول أو الهاتف.

لربط حساب موجود بعد التحقق من العلاقة، أرسل `{"userName":"اسم الحساب الكامل","relationshipConfirmed":true}` إلى `POST /api/v1/mosques/{mosqueId}/students/{studentId}/guardian`. يحمل DELETE للمسار نفسه `{"linkId":"معرف فترة الربط"}`. فك الربط يحجب الابن فوراً ويحفظ الفترة القديمة؛ إعادة الربط تنشئ فترة جديدة. بعد فك آخر ربط يبقى حساب الولي وملفه الذاتي فعالين.

يتاح للولي `GET /api/v1/guardian/profile` و`GET /api/v1/guardian/children` و`GET /api/v1/guardian/children/{studentId}`، ويعدل هاتفه عبر مسار الهاتف الذاتي مع النسخة المقروءة، دون قبول رقم فارغ. بيانات الأبناء المعادة محدودة؛ السجلات التعليمية والملخص متاحان عبر المسارات أدناه، وصندوق الإشعارات في M-07. راجع [عقود API-04](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة مستويات الحلقات

أنشئ مستوى كـSuperAdmin أو مدير جامع مخول عبر `POST /api/v1/mosques/{mosqueId}/circle-levels` ببيانات `{"name":"مبتدئ","description":null,"displayOrder":0}`. الاسم مطلوب حتى 100 محرف وفريد ضمن الجامع، والترتيب غير سالب، والمستوى الجديد فعال. القائمة مصفوفة صغيرة مرتبة بالترتيب ثم المعرف، وتقبل `?isActive=true` أو `false`؛ لا مستويات أولية مفروضة.

اقرأ `version` الرقمية من GET التفاصيل، واستخدمها مع PATCH لتعديل الاسم والوصف والترتيب. يمسح null الوصف فقط. يحمل التفعيل والإيقاف وDELETE الجسم `{"version":123}` بعد استبدال الرقم بالنسخة الحالية؛ النسخة القديمة تعيد 409. نُفّذ ربط المستوى بالحلقات وحمايته من الحذف عند الاستخدام في M-04.2. راجع [API-05](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة الحلقات والمعلم والمواعيد

أنشئ حلقة عبر `POST /api/v1/mosques/{mosqueId}/circles` ببيانات `name,gender,description?,levelId?,teacherId?,schedules?`. الجنس 1 ذكر أو 2 أنثى، والاسم حتى 150 محرفاً وفريد ضمن الجامع. المستوى والمعلم يجب أن يكونا ضمن الجامع نفسه؛ المعلم بحساب وعضوية فعالين وجنس مطابق. تبدأ الحلقة موقوفة، حتى عند اكتمال البيانات. تضيف GET القائمة فلاتر الاسم والحالة والجنس والمستوى والمعلم الحالي وترقيم الصفحات المعتمد.

كل موعد يتكون من `{"dayOfWeek":0,"startTime":"08:00:00","endTime":"09:00:00"}`؛ السبت 0 والجمعة 6، وموعد واحد لكل يوم. اقرأ `version` من التفاصيل قبل أي تعديل. PATCH يعدّل الاسم والوصف والمستوى والجنس، ويثبت الجنس بعد أول تعيين. التفعيل والإيقاف وDELETE تحمل `{version}`؛ لا تحذف حلقة لها تاريخ تعيينات. تفعيل الحلقة يحتاج معلماً متاحاً وموعداً واحداً على الأقل.

اقرأ `GET /circles/{circleId}/teacher` أو `/teacher-history` ضمن بادئة الجامع. يربط PUT `/teacher` الجسم `{version,teacherId}`، ويستبدل المعلم بفترة جديدة ويحفظ السابقة؛ DELETE بالجسم `{version}` ينهي الحالي ويوقف الحلقة. يعيد GET `/schedules` النسخة والمواعيد، ويستبدل PUT الجدول كاملاً بالجسم `{version,schedules:[...]}`. تفريغ المواعيد يوقف الحلقة، وإرجاع المعلم أو المواعيد لا يفعلها تلقائياً.

إنهاء عضوية المعلم ينهي تعييناتها ويوقف حلقاتها بنفس المعاملة. إيقاف حسابه يوقف حلقاته ويحفظ التعيينات، وإعادة تفعيل حسابه لا تعيدها للعمل تلقائياً. التفاصيل في [API-05](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة تسجيل الطلاب والنقل

بعد إنشاء الطالب والحلقة وتفعيلها، أرسل `POST /api/v1/mosques/{mosqueId}/students/{studentId}/enrollments` بالجسم `{"circleId":"معرف الحلقة"}`. يحتاج التسجيل حساب طالب وعضوية فعالين وحلقة فعالة ضمن الجامع نفسه وبجنس مطابق. يعيد الإنشاء 201 وفترة تسجيل جديدة؛ يمنع وجود تسجيل حالي آخر. يعيد GET `/enrollments/current` الجسم `{enrollment:null}` عند عدم وجود تسجيل، ويعيد GET `/enrollments` الفترات مع pagination.

للنقل، اقرأ معرّف التسجيل الحالي وأرسل `{expectedEnrollmentId,targetCircleId,reason?}` إلى POST `/transfer` ضمن بادئة الطالب نفسها. يُغلق القديم ويُنشأ الجديد بالوقت نفسه ضمن معاملة تشمل Audit؛ يرفض المعرف القديم بـ409. لإنهاء التسجيل فقط، أرسل DELETE `/enrollments/current` بالجسم `{enrollmentId}`؛ تكرار إنهاء الفترة القديمة يعيد 204 ويحفظ أي فترة أحدث. العودة للحلقة تنشئ فترة جديدة دائماً.

إيقاف الحلقة أو حساب الطالب يحفظ التسجيل. إنهاء عضوية الطالب ينهي تسجيلها ذرياً، وإعادة العضوية لا تعيد التسجيل تلقائياً. يعرض GET `/circles/{circleId}/students` ضمن بادئة الجامع قائمة محدودة دون بيانات الدخول أو الاتصال، ويعيد `/summary` عددي الفترات الحالية والمنتهية فقط. الحساب الموقوف ذو التسجيل المفتوح محسوب ضمن الحالي.

للمعلم `GET /api/v1/teacher/circles` و`/schedules` و`/circle-history` و`/circles/{circleId}/students`. قائمة الطلاب للمعلم الحالي بعضوية وجامع فعالين؛ المعلم السابق يقرأ بيانات فترات تعيينه فقط، حتى بعد انتهاء آخر عضوية مع بقاء حسابه فعالاً. للطالب `/api/v1/student/circle` و`/enrollments` لبياناته وحده. تضيف قراءة ابن الولي الحالي `circleId,circleName,isCircleActive` وتزيل الوصول فور فك الربط. لا تشمل هذه الدفعة سجلات تعليمية أو إحصاءاتها. العقود الدقيقة في [API-06](Quran_Project_Docs/08_REST_API_AR.md).

## تجربة التسميع

بعد وجود طالب مسجّل ومعلم معيّن وحسابات وجامع وحلقة فعالين، أرسل `POST /api/v1/mosques/{mosqueId}/students/{studentId}/recitations` كالمعلم الحالي أو المدير المخوّل:

```json
{"juzNumber":1,"fromPage":1,"toPage":2,"memorizationText":null,"recitationText":null,"notes":"تسميع اليوم"}
```

يحدد الخادم وقت التسميع وتسجيل الطالب وتعيين المعلم. إن أرسلت recitationAt، استخدم وقت ISO كاملاً مع Z أو offset، ضمن الفترة المفتوحة ودون مستقبل. النصوص اختيارية حتى 10,000 محرف لكل منها. اقرأ التفاصيل والنسخة الرقمية version، ثم أرسلها مع الحقول المطلوبة إلى PATCH `/recitations/{id}` أو وحدها إلى DELETE للمسار نفسه. لا تغيير للنسبة الأصلية؛ النسخة القديمة 409، والإيقاف يمنع الكتابة، وانتهاء التسجيل أو التعيين يغلق السجل نهائياً. الحذف منطقي ويخفي السجل عن القراءة.

تقبل القائمة page/pageSize وenrollmentId وfromDate/toDate، من البداية شاملة إلى النهاية غير شاملة، وترجع ملخصات دون النصوص الثلاثة. يقرأ المعلم الحالي تاريخ حلقاته وطلابه الحاليين، والسابق سجلاته المنسوبة لتعييناته فقط. للطالب GET `/api/v1/student/recitations` وللولي `/api/v1/guardian/children/{studentId}/recitations`، مع `/{id}` للتفاصيل، ضمن الحساب والربط الحاليين. تحفظ العملية مع Audit والإشعار وOutbox ذرياً؛ الإرسال الفعلي في M-07. التفاصيل في [API-07](Quran_Project_Docs/08_REST_API_AR.md#عقد-التسميع-المنفذ-في-m-053).

## تجربة المراجعة والواجبات وملخص الطالب

تستخدم المراجعة بادئة الطالب نفسها مع `/revisions` وبجسم مثل `{"juzNumber":1,"fromPage":1,"toPage":3,"revisionText":null,"notes":null}`؛ revisionAt اختياري كوقت كامل مع Z أو offset، وافتراضه وقت الخادم. يستخدم الواجب `/homeworks` وبجسم مثل `{"juzNumber":1,"fromPage":1,"toPage":3,"description":null,"dueDate":"2026-12-25"}`. DueDate اختياري ويقبل الماضي أيضاً، دون حالة إنجاز. النصوص حتى 10,000 محرف، والتعديل والحذف المنطقي يحتاجان version مثل التسميع.

للطالب والولي GET قوائم وتفاصيل المراجعة والواجبات ضمن مساراتهما الذاتية. يقرأ المسؤول والمعلم المخوّل `/api/v1/mosques/{mosqueId}/students/{studentId}/summary`، والطالب `/api/v1/student/summary`، والولي `/api/v1/guardian/children/{studentId}/summary`. يعرض الملخص عدد السجلات ومجموع الصفحات والصفحات المختلفة للتسميع والمراجعة منفصلين، وعدد الواجبات ومجموع صفحاتها فقط، ضمن صلاحية القارئ وبعد استبعاد المحذوف. يقبل enrollmentId/fromDate/toDate؛ فلترة الواجب حسب إنشائه، دون استنتاج إتقان أو إنجاز. تفاصيل العقود في [API-07](Quran_Project_Docs/08_REST_API_AR.md#عقد-المراجعة-والواجبات-والملخص-المنفذ-في-m-054).

## بنية المشروع

أساس الإشعارات في M-05.2: تجهز NotificationService الحدث المؤهل ولقطته ومهمة لكل جهاز مؤهل ضمن معاملة الخدمة التعليمية نفسها، دون حفظ مستقل. يلغى العمل المعلق عند فك فترة ربط الولي، وتتعطل تسجيلات الجلسات الملغاة وتزال FID وتلغى مهامها مع العملية نفسها. لا توجد endpoints للإشعارات أو الأجهزة أو إرسال FCM في هذه الدفعة؛ تستخدم خدمة التسميع هذا الأساس، ويستكمل التدفق في M-07. تفاصيل النطاق والأهلية والأقفال في [تصميم الإشعارات](Quran_Project_Docs/10_Notification_Design_AR.md).

مرجع المصحف في M-05.1: `MushafReference` داخل BS يثبت 604 صفحات و30 جزءاً، و`QuranPageRangeValidator.TryCountPages` يتحقق من الجزء وحدود الصفحات ويعيد العدد شاملاً الطرفين. تعيد الدالة false وعدداً صفراً للنطاق غير الصحيح. تُقبل الصفحات المشتركة 62 و121 و201 و502 مع أي من جزأيها وفق القرار المعتمد. المصدر وخريطة الحدود في [مرجع المصحف](Quran_Project_Docs/03_Database_Design_AR.md#مرجع-المصحف-المعتمد-في-m-051). لم تحتج M-05.1 إلى ترحيل قاعدة جديد؛ تستخدمها السجلات التعليمية بعد تجهيز أساس الإشعارات، ولا تضيف M-05.1 مسارات HTTP.

| المسار | المسؤولية |
|---|---|
| [Api](backend/src/QuranCircles.Api) | استقبال HTTP، تركيب الخدمات، معالجة الأخطاء والتوثيق المحلي |
| [BS](backend/src/QuranCircles.BS) | طبقة منطق الأعمال عند تنفيذ الوحدات |
| [Data](backend/src/QuranCircles.Data) | سياق EF Core وPostgreSQL ونموذج Identity والجلسات |
| [وثائق التصميم](Quran_Project_Docs/README.md) | المتطلبات والقرارات المعتمدة والمخططات |

اتجاه الاعتماد `Api → BS → Data`. يستخدم `Api` مرجعه المباشر إلى `Data` لتسجيل الخدمات فقط. تشرح [معايير API](Quran_Project_Docs/08_REST_API_AR.md) بنية الأخطاء، وتحدد [إرشادات العمل](Quran_Project_Docs/WORKING_GUIDELINES.md) أسلوب متابعة التنفيذ.

داخل كل ميزة في Data تبقى Entities وRepositories وواجهاتها وEnums في جذر الميزة، وتجمع أنواع مدخلات المستودع ونتائج الاستعلام ضمن `Models`، مثل [نماذج التسميع](backend/src/QuranCircles.Data/Features/Recitations/Models) و[نماذج التسجيلات](backend/src/QuranCircles.Data/Features/Enrollments/Models). تشمل هذه الأنواع Page وEntry وFilter وScope وبيانات العلاقات؛ لا تضيف جداول إلى DB ولا تمثل استجابات HTTP. تعيد Data المعلومات اللازمة، وتطبق BS قواعد العمل والمابينغ؛ حساب IsClosed موحد داخل EducationAccess للتفاصيل والقائمة والكتابة.

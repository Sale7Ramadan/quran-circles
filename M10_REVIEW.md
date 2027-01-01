# مراجعة M-10 وتجهيز الربط مع Flutter

## من وين تبدأ؟

1. افتح [فهرس العمليات](backend/verification/api-v1.md) وابحث عن `CircleAttendance_Save`. كان الوصف الآلي يعطي 200 للحفظ. الاستجابة الفعلية 204، لذلك لا تحاول تحويل جسمها إلى JSON.
2. اقرأ [CircleAttendanceController](backend/src/QuranCircles.Api/Features/Attendance/CircleAttendanceController.cs) عند `Save` ثم [ApiContract](backend/src/QuranCircles.Api/OpenApi/ApiContract.cs). تحدد السمات الرد الناجح ويضيف المحوّل وصف المصادقة والأخطاء. تتحقق الخدمات من الأذونات الفعلية كما كانت.
3. اقرأ [فحص العقد](backend/verification/api-contract-checks.ps1) عند `Invoke-Mobile` ثم تتبّع تسجيل الدخول وتغيير الحضور وإعادة إرسال النسخة القديمة.
4. راجع باقي المتحكمات بالفروقات. التعديلات عليها تصف الردود فقط.

## الربط الأول

كل المسارات تحت `/api/v1`. يوفر خادم التطوير [OpenAPI](https://localhost:7143/openapi/v1.json) و[Swagger](https://localhost:7143/swagger) عند تشغيل المشروع محلياً. يُستخدم عنوان HTTPS موثوق يمكن لجهاز Android الوصول إليه عند الربط. عنوان localhost على الهاتف يعود للهاتف نفسه.

- **الدخول** يرسل التطبيق `POST /auth/login` مع `X-Client: Android` وحقلي `userName` و`password`، و`deviceName` اختياري. لا ترسل كوكيز أو ترويسات المتصفح. احتفظ برمز الوصول في الذاكرة وبرمز التجديد في التخزين الآمن. استخدم `Authorization: Bearer <accessToken>` واقرأ `GET /auth/me` لتحديد الدور.
- **التجديد** يطلب التطبيق `POST /auth/refresh` بترويسة Android و`refreshToken` في الجسم. نسّق طلباً واحداً للتجديد عند تزامن الطلبات واحفظ الرمز البديل. إعادة استعمال الرمز القديم قد تُلغي الجلسة. الويب يستخدم الكوكيز وCSRF.
- **الخروج** يرسل التطبيق `POST /auth/logout` مع ترويسة Android ورمز الوصول. الرد 204. لا تسجل الرموز في السجلات.
- **المعلم** ابدأ من `GET /teacher/circles` للحصول على معرّفي الجامع والحلقة، ثم `GET /teacher/circles/{circleId}/students`. استخدم التاريخ المحلي في دمشق مع `GET` و`PATCH /mosques/{mosqueId}/circles/{circleId}/attendance?date=yyyy-MM-dd`.
- **الطالب** ابدأ من `GET /student/profile` و`GET /student/circle`. الحضور الذاتي عبر `GET /student/attendance`.
- **الولي** ابدأ من `GET /guardian/children`. احصل على سجل الابن عبر `GET /guardian/children/{studentId}/attendance`. يخص تسجيل الجهاز حساب الولي عبر `PUT /devices/current` بحقل `fid`.
- **الزائر** يبدأ من `GET /library/categories` دون مصادقة. تدعم مرفقات MP3 ترويسة `Range` وردّ 206.
- **الأخطاء** يُستخدم `code` للمعالجة و`title` للنص و`traceId` للمتابعة و`errors` لأخطاء الحقول عند وجودها. 403 منع وصول و404 يشمل المورد خارج النطاق. عند 409 أعد القراءة واحفظ مدخل المستخدم للمقارنة. احترم `Retry-After` عند 429.

### مثال حضور

حالة 1 حاضر، 2 غائب، 3 غائب بعذر. أرسل الطلاب المتغيّرين فقط. استخدم معرّف الطالب ونسخة سجله الفعلية. عند إنشاء سجل للمرة الأولى احذف `version`. إغفال `notes` يبقيها، و`null` يمسحها.

```json
{
  "students": [
    { "studentId": "936e944b-ce72-497a-a07d-dd5206c060fd", "status": 1, "version": 45 }
  ]
}
```

بعد 204 أعد جلب اللوحة لتحصل على النسخ الجديدة. عند وصول تعديلين بنفس النسخة ينجح الأول ويعيد الثاني 409.

## نطاق التحقق

- فحص OpenAPI لـ197 عملية على 140 مساراً ومطابقة الفهرس والترويسات الأساسية والمراجع، وتجريب طلبات محددة عبر HTTPS بحسابات اصطناعية في PostgreSQL مؤقتة. [خطوات الإعادة](backend/verification/README.md).
- عند تحميل طالب واحد ثم 30 طالباً من قائمة المعلم بقي عدد أوامر SQL ثمانية في الحالتين. تشمل العينة معالجة الطلب والمصادقة. هذا فحص محدود لزيادة الاستعلامات مع حجم الصفحة. لا يقيس ضغط الإنتاج.
- فحص Android يحاكي ترويسات التطبيق بطلبات HTTP. لم يُبن تطبيق Flutter ولم يُختبر جهاز حقيقي أو إرسال Firebase فعلي في هذه الدفعة. لا تغيير لمخطط قاعدة البيانات.
- مقارنة الفهرس تكشف تغيّر المسار أو نوع الطلب أو نوع النتيجة أو رمز النجاح. تغييرات الحقول الداخلية تتطلب مراجعة المخططات وفحوص السيناريوهات.

## مراجعة الملفات

| الملف | الخطورة | القراءة | نقطة التركيز |
|---|---|---|---|
| [`ApiContract.cs`](backend/src/QuranCircles.Api/OpenApi/ApiContract.cs) | متوسطة | سطراً سطراً للتعديل وسياقه | مطابقة هوية العملية والأدوار ونقل التوكن والأخطاء والملفات |
| [`CircleAttendanceController.cs`](backend/src/QuranCircles.Api/Features/Attendance/CircleAttendanceController.cs) | متوسطة | الفروقات فقط | حفظ الحضور وحذفه بدون جسم استجابة |
| [`AuthController.cs`](backend/src/QuranCircles.Api/Features/Auth/AuthController.cs) | متوسطة | الفروقات فقط | إنهاء الجلسات وتغيير كلمة المرور يعيدان 204 |
| [`api-contract-checks.ps1`](backend/verification/api-contract-checks.ps1) | عالية | سطراً سطراً للتعديل وسياقه | مقارنة الفهرس، صلاحيات الأدوار، تعارض النسخة وعدد الاستعلامات |
| [`api-v1.md`](backend/verification/api-v1.md) | منخفضة | الفروقات فقط | راجع صفوف الربط التي تهمك وخصوصاً الحضور والتجديد والمكتبة |
| [`Program.cs`](backend/src/QuranCircles.Api/Program.cs) | متوسطة | الفروقات فقط | تسجيل إعدادات OpenAPI في التطوير فقط وبقاء ترتيب الحماية |
| [`AdminLibraryController.Media.cs`](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.Media.cs) | متوسطة | الفروقات فقط | نوع الملف، مجال الصوت، نجاح الرفع لأول مرة وتكراره |
| [`PublicLibraryController.cs`](backend/src/QuranCircles.Api/Features/Library/PublicLibraryController.cs) | متوسطة | الفروقات فقط | أنواع الوسائط المنشورة وردود طلب نطاق الصوت |
| [`ReportsController.cs`](backend/src/QuranCircles.Api/Features/Reports/ReportsController.cs) | متوسطة | الفروقات فقط | شكل خيارات الفلاتر ونوعا التصدير |
| [`attendance-integration.ps1`](backend/verification/attendance-integration.ps1) | عالية | سطراً سطراً للتعديل وسياقه | عزل قاعدة الاختبار وإتاحة قياس الاستعلامات لوضع العقد فقط |
| [`api-index.ps1`](backend/verification/api-index.ps1) | متوسطة | الفروقات فقط | توليد فهرس قابل للمراجعة من العقد الحي |
| [`UsersController.cs`](backend/src/QuranCircles.Api/Features/Accounts/UsersController.cs) | منخفضة | الفروقات فقط | إعادة تعيين كلمة المرور وتغيير التفعيل تعيد 204 |
| [`CircleLevelsController.cs`](backend/src/QuranCircles.Api/Features/CircleLevels/CircleLevelsController.cs) | منخفضة | الفروقات فقط | الإنشاء يعيد المستوى، والتفعيل والحذف بلا جسم |
| [`CircleTeachersController.cs`](backend/src/QuranCircles.Api/Features/Circles/CircleTeachersController.cs) | منخفضة | الفروقات فقط | إنهاء التعيين بلا جسم |
| [`CirclesController.cs`](backend/src/QuranCircles.Api/Features/Circles/CirclesController.cs) | منخفضة | الفروقات فقط | تفاصيل الحلقة عند الإنشاء وحالات التفعيل والحذف |
| [`EducationLevelsController.cs`](backend/src/QuranCircles.Api/Features/EducationLevels/EducationLevelsController.cs) | منخفضة | الفروقات فقط | إنشاء مستوى التحصيل وأوامر التفعيل والحذف |
| [`StudentEnrollmentsController.cs`](backend/src/QuranCircles.Api/Features/Enrollments/StudentEnrollmentsController.cs) | منخفضة | الفروقات فقط | التسجيل يعيد التفاصيل والإنهاء يعيد 204 |
| [`ExaminationsController.cs`](backend/src/QuranCircles.Api/Features/Examinations/ExaminationsController.cs) | منخفضة | الفروقات فقط | تسجيل الاختبار وحذفه |
| [`GuardiansController.cs`](backend/src/QuranCircles.Api/Features/Guardians/GuardiansController.cs) | منخفضة | الفروقات فقط | بيانات الربط الناتجة عن إنشاء الولي |
| [`StudentGuardiansController.cs`](backend/src/QuranCircles.Api/Features/Guardians/StudentGuardiansController.cs) | منخفضة | الفروقات فقط | الربط بالطالب وفك الارتباط |
| [`HomeworksController.cs`](backend/src/QuranCircles.Api/Features/Homeworks/HomeworksController.cs) | منخفضة | الفروقات فقط | إنشاء الواجب وحذفه |
| [`AdminLibraryController.cs`](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.cs) | منخفضة | الفروقات فقط | إنشاء وحذف التصنيفات والدروس والأقسام وترتيبها |
| [`MosqueAdminAssignmentsController.cs`](backend/src/QuranCircles.Api/Features/MosqueAdmins/MosqueAdminAssignmentsController.cs) | منخفضة | الفروقات فقط | تعيين مدير الجامع وإنهاء التعيين |
| [`MosqueAdminsController.cs`](backend/src/QuranCircles.Api/Features/MosqueAdmins/MosqueAdminsController.cs) | منخفضة | الفروقات فقط | الرد عند إنشاء حساب المدير |
| [`MosquesController.cs`](backend/src/QuranCircles.Api/Features/Mosques/MosquesController.cs) | منخفضة | الفروقات فقط | صيغة الشعار وإنشاء الجامع وأوامر التفعيل |
| [`DevicesController.cs`](backend/src/QuranCircles.Api/Features/Notifications/DevicesController.cs) | منخفضة | الفروقات فقط | تسجيل جهاز الولي وإلغاء التسجيل بدون جسم |
| [`NotificationsController.cs`](backend/src/QuranCircles.Api/Features/Notifications/NotificationsController.cs) | منخفضة | الفروقات فقط | تعليم كل الإشعارات كمقروءة بدون جسم |
| [`RecitationsController.cs`](backend/src/QuranCircles.Api/Features/Recitations/RecitationsController.cs) | منخفضة | الفروقات فقط | إنشاء التسميع وحذفه |
| [`RevisionsController.cs`](backend/src/QuranCircles.Api/Features/Revisions/RevisionsController.cs) | منخفضة | الفروقات فقط | إنشاء المراجعة وحذفها |
| [`StudentsController.cs`](backend/src/QuranCircles.Api/Features/Students/StudentsController.cs) | منخفضة | الفروقات فقط | الإنشاء والعودة يعيدان 201 وإنهاء العضوية يعيد 204 |
| [`TeachersController.cs`](backend/src/QuranCircles.Api/Features/Teachers/TeachersController.cs) | منخفضة | الفروقات فقط | ملف الصورة ونتيجة الإنشاء والربط وإنهاء العضوية |
| [`devices-integration.ps1`](backend/verification/devices-integration.ps1) | متوسطة | الفروقات فقط | تشغيل PostgreSQL لاختبار الأجهزة على Windows |
| [`notifications-dispatch-integration.ps1`](backend/verification/notifications-dispatch-integration.ps1) | متوسطة | الفروقات فقط | تشغيل قاعدة اختبار الإرسال والتنظيف دون تعليق |
| [`notifications-inbox-integration.ps1`](backend/verification/notifications-inbox-integration.ps1) | متوسطة | الفروقات فقط | تشغيل قاعدة اختبار صندوق الوارد دون تعليق |
| [`README.md`](backend/verification/README.md) | منخفضة | الفروقات فقط | أوامر إعادة الفحص وتحديث الفهرس |
| [`05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | الفروقات فقط | حالة المراحل وحدود الدفعة |
| [`08_REST_API_AR.md`](Quran_Project_Docs/08_REST_API_AR.md) | منخفضة | الفروقات فقط | الفرق بين الوصف العام والعقد التنفيذي |
| [`M10_REVIEW.md`](M10_REVIEW.md) | منخفضة | الفروقات فقط | خطوات الربط وحدود الفحص وترتيب القراءة |

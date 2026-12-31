# مراجعة M-09.3 — سجل التدقيق

ابدأ بمثال تعديل الحضور. غيّر المدير حالة طالب من غائب إلى حاضر وأضاف ملاحظة. عند فتح «سجل التدقيق» واختيار «تعديل حضور» يظهر اسم الطالب وقت التسجيل حتى لو تغيّر اسمه اليوم. افتح الحدث لترى الحالة والملاحظة. جرّب البحث بالاسم السابق والحالي، ثم إعادة الضبط.

## مسار القراءة

1. تتبّع `AttendanceService` ثم `AuditValues` و`AuditContract`. افحص أين تُلتقط الحالة القديمة قبل التعديل وما يُسمح بحفظه.
2. اقرأ `AuditService` ثم `AuditSnapshots` و`QuranCirclesDbContext`. الخطأ في حفظ التدقيق يُرجع المعاملة كلها. لا ينفذ التدقيق حفظاً منفصلاً.
3. ابدأ القراءة من `AuditController` إلى `AuditReadService` ثم `AuditRepository`. تتبع معرّف سجل من جامع آخر يصل مباشرة إلى مسار التفاصيل.
4. في `audit-field-mapping.ts` راقب الفرق بين الحالة 2 للحضور والعضوية. في `audit.component.ts` راقب الاستجابة المتأخرة بعد تغيير النطاق.
5. راجع اختبار تغيير الاسم والعزل في `audit-checks.ps1`، ثم راجع الترحيل. يزيل Down حقول اللقطات وبياناتها ويفقد الأسماء المحفوظة رغم بقاء سجلات العمليات.

## أسئلة التصميم والتدريب

**ليش DTO مشترك لبعض العمليات؟** إنشاء الحضور وتعديله يشتركان بالحقول المسموحة. يفحص العقد النوع الفعلي لكل عملية. تغيير كلمة المرور أو الهاتف يسجّل وقوع العملية فقط. بعض الخدمات تبني قاموس التغييرات الجزئية داخلياً، ويمرّ عبر `Changes<T>` قبل الوصول للخدمة. تُرفض المفاتيح الجديدة غير المعروفة عند الكتابة بعد استبعاد الحقول الخاصة، وعند القراءة تُحجب الحقول غير المسموحة حتى داخل أسئلة الاختبار. لا تعرض الواجهة JSON الخام.

**ليش الاسم والمعرّف؟** الاسم المحفوظ يوثّق وقت الحدث، والمعرّف يسمح بالعثور على السجل عند تغيّر اسم الطالب. إذا لم يُحفظ الاسم قديماً يظهر ذلك بوضوح. اسم الجامع يُقرأ من بياناته الحالية. النصوص الحرة المسموحة قد تحتوي بيانات شخصية كتبها المستخدم. يلزم حسم الاحتفاظ والخصوصية قبل الإنتاج.

**شو بصير إذا انضاف حقل؟** اكتب السطر التالي في مكانه ضمن `differences` وجرّب حذف مفاتيح after من السطر مؤقتاً في تمرينك. اختبار الحقل المضاف يوضح المشكلة.

```ts
const keys = new Set([...Object.keys(before), ...Object.keys(after)]);
```

## التحقق

- بناء .NET وAngular وفحص تطابق نموذج EF. [تشغيل الاختبارات المعزولة](backend/verification/README.md). اختبارات العميل من `frontend/admin` بواسطة `npm.cmd test`.
- فحص التدقيق وعودة الترحيل ثم إعادة تطبيقه على PostgreSQL مؤقت. اختُبرت ترقية مخطط الحضور حتى التدقيق ضمن قاعدة اختبار معزولة.
- فحص Playwright مخفي مع API حقيقية وبيانات اصطناعية بعروض 1440 و768 و390. شمل البحث والتفاصيل وEscape والنتيجة الفارغة وإعادة الضبط والنطاق العام. ظهر 401 متوقع لمحاولة تجديد جلسة قبل تسجيل الدخول.
- ترحيل قاعدة التطوير خطوة مستقلة. يلزم تطبيق الترحيلات الناقصة بالترتيب والصلاحيات التابعة لها قبل تجربة الكود على قاعدة قديمة.

## كل الملفات

الخطورة تقدير لأثر الخطأ. في الخدمات القائمة ركّز على الأسطر المعدّلة وسياق المعاملة. الملفات المولّدة تكفي مطابقة بنيتها مع الترحيل.

| الملف | الخطورة | القراءة | الوظيفة وما تراجعه |
|---|---|---|---|
| [`AttendanceService.cs`](backend/src/QuranCircles.BS/Features/Attendance/AttendanceService.cs) | عالية | سطراً سطراً للتعديل وسياقه | تسجيل الحضور على دفعات، تتبّع اسم كل طالب قبل الحفظ وتغيير الحالة |
| [`AuditValues.cs`](backend/src/QuranCircles.BS/Features/Audit/Models/AuditValues.cs) | عالية | سطراً سطراً | قائمة الحقول المسموحة لكل عائلة عمليات والأنواع المتداخلة |
| [`AuditContract.cs`](backend/src/QuranCircles.BS/Features/Audit/AuditContract.cs) | عالية | سطراً سطراً | مطابقة العملية لنوع DTO وتصفية JSON القديم والمفاتيح المتداخلة |
| [`AuditService.cs`](backend/src/QuranCircles.BS/Features/Audit/AuditService.cs) | عالية | سطراً سطراً | إضافة السجل بلا حفظ مستقل وتحديد صاحب العملية |
| [`AuditSnapshots.cs`](backend/src/QuranCircles.Data/Features/Audit/AuditSnapshots.cs) | عالية | سطراً سطراً | إسناد اسم المنفّذ والطالب بقراءات مجمّعة وتمييز حساب الهدف |
| [`QuranCirclesDbContext.cs`](backend/src/QuranCircles.Data/Persistence/QuranCirclesDbContext.cs) | عالية | سطراً سطراً | استكمال اللقطات قبل الحفظ غير المتزامن داخل المعاملة |
| [`AuditController.cs`](backend/src/QuranCircles.Api/Features/Audit/AuditController.cs) | عالية | سطراً سطراً | صلاحيات المسارات الأربعة ومنع التخزين المؤقت |
| [`AuditReadService.cs`](backend/src/QuranCircles.BS/Features/Audit/AuditReadService.cs) | عالية | سطراً سطراً | النطاق حسب الدور وحدود يوم دمشق وأخطاء الفلاتر |
| [`AuditRepository.cs`](backend/src/QuranCircles.Data/Features/Audit/AuditRepository.cs) | عالية | سطراً سطراً | قيد الجامع والتعيين في القائمة والتفاصيل والبحث بالاسم الحالي وترتيب الصفحات |
| [`audit-field-mapping.ts`](frontend/admin/src/app/features/audit/audit-field-mapping.ts) | متوسطة | سطراً سطراً | ترجمة الأكواد حسب الكيان واتحاد المفاتيح ومقارنة البنى المتداخلة |
| [`audit.component.ts`](frontend/admin/src/app/features/audit/audit.component.ts) | عالية | سطراً سطراً | إلغاء نتيجة الطلب السابق عند تغيير الحساب أو النطاق وإغلاق التفاصيل |
| [`audit-checks.ps1`](backend/verification/audit-checks.ps1) | عالية | سطراً سطراً | محاولات اختراق نطاق الجامع وتغيير الاسم والقيم القديمة والتراجع |
| [`20261231112600_AddAuditSnapshots.cs`](backend/src/QuranCircles.Data/Migrations/20261231112600_AddAuditSnapshots.cs) | عالية | سطراً سطراً | افحص Up وDown وفقدان حقول اللقطات عند التراجع |
| [`03_Database_Design_AR.md`](Quran_Project_Docs/03_Database_Design_AR.md) | منخفضة | الفروقات فقط | قاموس القاعدة وحدود الأسماء وفهارس البحث |
| [`05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | الفروقات فقط | تحديث المرحلة ونقطة التوقف قبل تثبيت API |
| [`08_REST_API_AR.md`](Quran_Project_Docs/08_REST_API_AR.md) | منخفضة | الفروقات فقط | عقد القراءة ونطاق كل مسار وشكل المعرّف |
| [`09_Open_Decisions_AR.md`](Quran_Project_Docs/09_Open_Decisions_AR.md) | منخفضة | الفروقات فقط | سلوك الأسماء القديمة والخصوصية والاحتفاظ |
| [`ERD_05_Operations.dot`](Quran_Project_Docs/diagrams/ERD_05_Operations.dot) | منخفضة | الفروقات فقط | مصدر مخطط العمليات والحقول الاختيارية الثلاثة |
| [`ERD_05_Operations.svg`](Quran_Project_Docs/diagrams/ERD_05_Operations.svg) | منخفضة | الفروقات فقط | رسم جدول التدقيق ومطابقته للمصدر |
| [`schema.json`](Quran_Project_Docs/diagrams/schema.json) | منخفضة | الفروقات فقط | تمثيل الحقول وأنواعها من دون علاقة حذف |
| [`DependencyInjection.cs`](backend/src/QuranCircles.BS/DependencyInjection.cs) | متوسطة | الفروقات فقط | تسجيل خدمتي القراءة والكتابة ضمن نطاق الطلب |
| [`AccountService.cs`](backend/src/QuranCircles.BS/Features/Accounts/AccountService.cs) | عالية | سطراً سطراً للتعديل وسياقه | تدقيق الحساب، ميّز الهدف عن المنفّذ وتأكد من غياب بيانات الدخول |
| [`CircleLevelService.cs`](backend/src/QuranCircles.BS/Features/CircleLevels/CircleLevelService.cs) | متوسطة | الفروقات فقط | استخدام حقول المستوى ضمن الجامع الصحيح |
| [`CircleAccess.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleAccess.cs) | عالية | سطراً سطراً للتعديل وسياقه | تمييز الحلقة عن تعيين المعلّم ومتابعة التفعيل والإيقاف |
| [`CircleLifecycle.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleLifecycle.cs) | عالية | سطراً سطراً للتعديل وسياقه | إنهاء التعيين وأسباب التعليق مع العملية الأصلية |
| [`CircleScheduleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleService.cs) | متوسطة | الفروقات فقط | لقطة المواعيد قبل الاستبدال وبعده وترتيب الأيام |
| [`CircleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleService.cs) | متوسطة | الفروقات فقط | بيانات الإنشاء والتعديل الجزئي والحذف |
| [`CircleTeacherService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleTeacherService.cs) | متوسطة | الفروقات فقط | سجل التعيين والمعلم وتاريخ البدء |
| [`EducationAccess.cs`](backend/src/QuranCircles.BS/Features/Education/EducationAccess.cs) | عالية | سطراً سطراً للتعديل وسياقه | تمرير معرّف الطالب ضمن معاملة السجل التعليمي |
| [`EducationLevelService.cs`](backend/src/QuranCircles.BS/Features/EducationLevels/EducationLevelService.cs) | متوسطة | الفروقات فقط | القاموس العام بلا جامع وحصر الحقول |
| [`EnrollmentAccess.cs`](backend/src/QuranCircles.BS/Features/Enrollments/EnrollmentAccess.cs) | عالية | سطراً سطراً للتعديل وسياقه | إسناد التسجيل لعضوية الطالب وجامعه |
| [`EnrollmentLifecycle.cs`](backend/src/QuranCircles.BS/Features/Enrollments/EnrollmentLifecycle.cs) | عالية | سطراً سطراً للتعديل وسياقه | إغلاق التسجيل تلقائياً عند انتهاء العضوية |
| [`EnrollmentService.cs`](backend/src/QuranCircles.BS/Features/Enrollments/EnrollmentService.cs) | عالية | سطراً سطراً للتعديل وسياقه | النقل بين حلقتين وتاريخ التسجيل السابق واللاحق |
| [`ExaminationService.cs`](backend/src/QuranCircles.BS/Features/Examinations/ExaminationService.cs) | عالية | سطراً سطراً للتعديل وسياقه | الأسئلة المتداخلة وربط النتيجة بالطالب |
| [`GuardianLinkService.cs`](backend/src/QuranCircles.BS/Features/Guardians/GuardianLinkService.cs) | عالية | سطراً سطراً للتعديل وسياقه | معرّف الطالب الصحيح في الربط وفكّه |
| [`GuardianService.cs`](backend/src/QuranCircles.BS/Features/Guardians/GuardianService.cs) | عالية | سطراً سطراً للتعديل وسياقه | ربط إنشاء الولي بأول طالب واستبعاد الهاتف |
| [`HomeworkService.cs`](backend/src/QuranCircles.BS/Features/Homeworks/HomeworkService.cs) | متوسطة | الفروقات فقط | تدقيق الواجب مع تاريخ الاستحقاق الاختياري |
| [`LibraryService.Attachments.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Attachments.cs) | عالية | سطراً سطراً للتعديل وسياقه | بيانات المرفق وترتيبه دون مسار التخزين أو البصمة |
| [`LibraryService.Catalog.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Catalog.cs) | متوسطة | الفروقات فقط | حقول التصنيف والمادة وحالة النشر |
| [`LibraryService.Media.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Media.cs) | متوسطة | الفروقات فقط | وجود الصورة دون مفتاح الملف |
| [`LibraryService.Sections.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Sections.cs) | متوسطة | الفروقات فقط | حقول القسم وترتيب الأقسام |
| [`LibraryService.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.cs) | عالية | سطراً سطراً للتعديل وسياقه | تمرير عمليات المكتبة ضمن النطاق العام |
| [`MosqueAdminAccountService.cs`](backend/src/QuranCircles.BS/Features/MosqueAdmins/MosqueAdminAccountService.cs) | عالية | سطراً سطراً للتعديل وسياقه | تحديد بيانات حساب المدير المسموحة |
| [`MosqueAdminAssignmentService.cs`](backend/src/QuranCircles.BS/Features/MosqueAdmins/MosqueAdminAssignmentService.cs) | عالية | سطراً سطراً للتعديل وسياقه | نطاق الجامع وتاريخ تعيين المدير وإنهائه |
| [`MosqueService.cs`](backend/src/QuranCircles.BS/Features/Mosques/MosqueService.cs) | متوسطة | الفروقات فقط | تغييرات الجامع والشعار دون مسار الملف |
| [`RecitationService.cs`](backend/src/QuranCircles.BS/Features/Recitations/RecitationService.cs) | متوسطة | الفروقات فقط | ربط التسميع بالطالب وتحديد الحقول المعدلة |
| [`RevisionService.cs`](backend/src/QuranCircles.BS/Features/Revisions/RevisionService.cs) | متوسطة | الفروقات فقط | تغييرات المراجعة والحذف المنطقي للطالب |
| [`StudentMembershipService.cs`](backend/src/QuranCircles.BS/Features/Students/StudentMembershipService.cs) | عالية | سطراً سطراً للتعديل وسياقه | إسناد إنهاء العضوية والعودة إلى الطالب نفسه |
| [`StudentService.cs`](backend/src/QuranCircles.BS/Features/Students/StudentService.cs) | عالية | سطراً سطراً للتعديل وسياقه | لقطة الاسم الجديد واستبعاد بيانات الوالدين والهاتف |
| [`TeacherMembershipService.cs`](backend/src/QuranCircles.BS/Features/Teachers/TeacherMembershipService.cs) | متوسطة | الفروقات فقط | إسناد العضوية للمعلم عند الربط والإنهاء |
| [`TeacherService.cs`](backend/src/QuranCircles.BS/Features/Teachers/TeacherService.cs) | متوسطة | الفروقات فقط | حصر بيانات المعلم ودلالة تغيير الصورة |
| [`AuditLog.cs`](backend/src/QuranCircles.Data/Features/Audit/AuditLog.cs) | عالية | سطراً سطراً | الحقول الاختيارية ومعنى القيم المفقودة تاريخياً |
| [`IAuditRepository.cs`](backend/src/QuranCircles.Data/Features/Audit/IAuditRepository.cs) | متوسطة | الفروقات فقط | عقد المستودع وتمرير النطاق للقراءتين |
| [`QuranCirclesDbContextModelSnapshot.cs`](backend/src/QuranCircles.Data/Migrations/QuranCirclesDbContextModelSnapshot.cs) | منخفضة | الفروقات فقط | مطابقة فروقات نموذج EF للأعمدة والفهارس فقط |
| [`AuditLogConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/AuditLogConfiguration.cs) | عالية | سطراً سطراً | أطوال الأسماء وفهارس الترتيب والمستخدم والطالب |
| [`README.md`](backend/verification/README.md) | منخفضة | الفروقات فقط | أوامر تشغيل الفحوص المعزولة والعودة إلى المخطط السابق |
| [`attendance-integration.ps1`](backend/verification/attendance-integration.ps1) | عالية | سطراً سطراً | اختيار وضع التدقيق داخل عنقود الاختبار المؤقت |
| [`app.routes.ts`](frontend/admin/src/app/app.routes.ts) | متوسطة | الفروقات فقط | مسار الإدارة المحمي والتحميل عند الطلب |
| [`admin-layout.component.html`](frontend/admin/src/app/layout/admin-layout/admin-layout.component.html) | منخفضة | الفروقات فقط | ظهور رابط السجل للدور المناسب |
| [`icon.component.ts`](frontend/admin/src/app/shared/icon.component.ts) | منخفضة | الفروقات فقط | رمز السجل في القائمة |
| [`run-tests.mjs`](frontend/admin/tests/run-tests.mjs) | منخفضة | الفروقات فقط | تسجيل ملف اختبارات التدقيق في التجميع والتنفيذ |
| [`AuditRequest.cs`](backend/src/QuranCircles.Api/Features/Audit/AuditRequest.cs) | متوسطة | الفروقات فقط | ربط الفلاتر والافتراضات بعقد الأعمال |
| [`AuditPage.cs`](backend/src/QuranCircles.BS/Features/Audit/Models/AuditPage.cs) | متوسطة | الفروقات فقط | فصل الملخص عن التفاصيل وإرسال المعرّف كنص |
| [`AuditQuery.cs`](backend/src/QuranCircles.Data/Features/Audit/Models/AuditQuery.cs) | عالية | سطراً سطراً | عقود الاستعلام والنتيجة ونطاق المدير |
| [`20261231112600_AddAuditSnapshots.Designer.cs`](backend/src/QuranCircles.Data/Migrations/20261231112600_AddAuditSnapshots.Designer.cs) | منخفضة | الفروقات فقط | نموذج EF المولّد، طابق جدول التدقيق فقط |
| [`audit.api.ts`](frontend/admin/src/app/features/audit/audit.api.ts) | متوسطة | الفروقات فقط | عناوين طلب القائمة والتفاصيل |
| [`audit.component.html`](frontend/admin/src/app/features/audit/audit.component.html) | متوسطة | الفروقات فقط | الحالات الفارغة ورسائل الخطأ وعرض النصوص قبل وبعد |
| [`audit.component.scss`](frontend/admin/src/app/features/audit/audit.component.scss) | منخفضة | الفروقات فقط | اتجاه RTL ووضوح الأسماء على الشاشات الصغيرة |
| [`audit.models.ts`](frontend/admin/src/app/features/audit/audit.models.ts) | عالية | سطراً سطراً | تحديد مسار الجامع ومنع عودة المدير للنطاق العام |
| [`audit.spec.ts`](frontend/admin/tests/audit.spec.ts) | متوسطة | الفروقات فقط | حالات الإضافة والإزالة والفارغ وترتيب القوائم وتوقيت دمشق |
| [`M09_3_REVIEW.md`](M09_3_REVIEW.md) | منخفضة | الفروقات فقط | ترتيب القراءة والتجربة وحدود التحقق |

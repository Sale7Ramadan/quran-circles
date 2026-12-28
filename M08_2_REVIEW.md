# مراجعة M-08.2 — المكتبة النصية

## من وين تبدأ؟

1. تتبّع طلب الزائر من `PublicLibraryController` إلى `LibraryService.Read` ثم `LibraryRepository`. أعد كتابة الميثودات من `PublicContents` حتى `GetPublicContentsAsync` في مكانها واقرأ `PageAsync`. جرّب تفسير سبب استخدام الاستعلام نفسه عند طلب قسم بمعرّفه.
2. راجع `LibraryService` ثم `LibraryService.Catalog` و`LibraryService.Sections` مع `AdminLibraryController`. انتبه لتحديث نسخة الدرس عند تغيير أقسامه.
3. راجع الترحيل والمنح واختبار التكامل، ثم انتقل إلى `library.component.ts` وشاشة المحرّر.

## تجربة محلية

شغّل [Start.cmd](Start.cmd) وسجّل بحساب SuperAdmin. افتح «المكتبة التعليمية» من القائمة، وأنشئ تصنيف «التجويد» ثم درساً كمسودة. أضف قسمين وبدّل ترتيبهما، عاين الدرس ثم انشره. جرّب إيقاف التصنيف وإعادة تفعيله، ثم إلغاء نشر الدرس. استخدم [Stop.cmd](Stop.cmd) بعد الانتهاء.

- المكتبة عامة ومركزية. لا تحتاج لاختيار جامع. الزائر يقرأ عبر `/api/v1/library` والإدارة عبر `/api/v1/admin/library`. شاشة الزائر في Flutter لاحقاً.
- التصنيف يبدأ فعالاً، والدرس يبدأ مسودة بعنوان وتصنيف. أمر النشر صريح. يمكن نشر درس بلا أقسام أو تحت تصنيف موقوف. يظهر للزائر عند اجتماع النشر وتفعيل التصنيف. التعديل على درس منشور يسري فور الحفظ. ألغِ نشره أولاً إذا أردت إخفاء التعديلات لحين اكتمالها.
- البحث في العنوان والوصف ضمن التصنيف والحالة المحددين، والترتيب حسب `displayOrder` ثم المعرّف. القائمة العامة والتفاصيل وطلبات الأقسام تستبعد المخفي. الطلب المباشر يعيد 404 بالرسالة نفسها للغائب والمخفي.
- PATCH يقبل الحقول المرسلة فقط مع `version`. يمكن تصفير الوصف أو النص بإرسال null. النشر وإلغاؤه والحذف تستخدم نسخة المورد. إنشاء قسم وترتيب الأقسام يستخدمان `contentVersion`، وإعادة الترتيب تتطلب جميع `sectionIds` مرة واحدة. تعارض النسخة يعيد 409. الحذف النهائي لدرس يزيل أقسامه، وحذف تصنيف مرتبط مرفوض.
- أحداث التدقيق 64–66 للتصنيفات، 67–69 للدروس، 70–71 للنشر وإلغائه، 72–74 للأقسام و75 للترتيب. تكتب ضمن معاملة التعديل. المرفقات والصوتيات والأغلفة خارج هذه الدفعة.

## نتائج التحقق

- نجح بناء .NET وAngular ونجح 348 اختبار عميل. ولّد EF Core ترحيل `AddLibrary` ولا توجد تغييرات معلّقة في النموذج. وُحّدت فواصل الأسطر داخل نصوص القيود السابقة في الملفين المولّدين حتى تبقى فروقاتها محصورة بالمكتبة.
- شُغّل اختبار التكامل على PostgreSQL 16 مؤقتة، مع فحص إضافي للتراجع قبل إدخال أي بيانات مكتبة ثم الترقية من جديد. نجح 78 طلب HTTPS و26 تحققاً، منها تحقّقا التراجع والترقية. يشمل الاختبار رفض المدير، حماية الرابط القديم، منع اختلاط الأقسام، وعودة البيانات عند فشل التدقيق. لا تشغّل Down على بيانات فعلية، فهو يسقط الجداول وقد تمنع أحداث التدقيق الجديدة استعادة القيد القديم.
- عند ترقية بيئة أخرى، طبّق ترحيل EF بعد `AddExaminations` ومنح [library-grants.sql](backend/database/library-grants.sql) مع متغير psql المسمّى `app_role` لدور التطبيق المحدود. لا تمنح حساب التطبيق صلاحية إدارة المخطط.
- فُحص `/library` في Chrome مخفي عبر Playwright باستخدام بناء Angular وAPI حقيقية وقاعدة اختبار. التقطت صور الفهرس والمحرّر والنافذة والمعاينة بعروض 1440 و768 و390. تم إصلاح فقدان التصنيف عند إرسال البحث باعتماد FormGroup، ثم أُعيد الفحص بالزر وEnter. نجحت جولة تضم 61 طلباً بعد الدخول بلا أخطاء. ظهر 401 المتوقع لمحاولة استعادة جلسة قبل الدخول. لم يُجرَ اختبار على هاتف فعلي أو تدقيق إتاحة شامل.

لإعادة فحص التكامل من جذر المستودع بعد البناء على Windows مع شهادة HTTPS المحلية وPostgreSQL 16، استخدم PowerShell 7 مع ملف SQL كامل جديد يشمل كل الترحيلات.

```powershell
dotnet build backend/QuranCircles.slnx
dotnet ef migrations script -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build -o backend/.local/library-schema.sql
& ./backend/verification/library-integration.ps1 -SchemaSql (Resolve-Path backend/.local/library-schema.sql).Path
```

## الملفات حسب ترتيب القراءة

| الملف | الوظيفة | الخطورة | ركّز على | القراءة |
|---|---|---|---|---|
| [PublicLibraryController.cs](backend/src/QuranCircles.Api/Features/Library/PublicLibraryController.cs) | مداخل قراءة الزائر | عالية | الوصول المجهول محصور بالقراءة العامة دون معاينة المسودات | سطراً سطراً في التغيير |
| [AdminLibraryController.cs](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.cs) | مداخل إدارة المكتبة | عالية | حصر الإدارة بـ SuperAdmin وفصل النشر عن التعديل | سطراً سطراً في التغيير |
| [LibraryRequests.cs](backend/src/QuranCircles.Api/Features/Library/Requests/LibraryRequests.cs) | طلبات الإنشاء والإصدار والترتيب | متوسطة | لا يقبل الإنشاء حالة النشر، تحقق من contentVersion وsectionIds | الفروقات مع تتبع المسار أول مرة |
| [PatchCategoryRequest.cs](backend/src/QuranCircles.Api/Features/Library/Requests/PatchCategoryRequest.cs) | تعديل التصنيف | متوسطة | الفرق بين حذف الوصف وعدم إرساله | الفروقات مع تتبع المسار أول مرة |
| [PatchContentRequest.cs](backend/src/QuranCircles.Api/Features/Library/Requests/PatchContentRequest.cs) | تعديل الدرس | عالية | منع تمرير isPublished وتقييد الحقول القابلة للكتابة | سطراً سطراً في التغيير |
| [PatchSectionRequest.cs](backend/src/QuranCircles.Api/Features/Library/Requests/PatchSectionRequest.cs) | تعديل القسم | متوسطة | إفراغ النص دون تغيير الأب | الفروقات مع تتبع المسار أول مرة |
| [LibraryService.cs](backend/src/QuranCircles.BS/Features/Library/LibraryService.cs) | التحقق والمعاملة المشتركة | عالية | إعادة فحص الحساب والجلسة والدور والتزامن والتدقيق | سطراً سطراً في التغيير |
| [LibraryService.Read.cs](backend/src/QuranCircles.BS/Features/Library/LibraryService.Read.cs) | تحديد نطاق القراءة | عالية | الحماية في التفاصيل والقوائم ورفض الصفحات غير الصالحة | سطراً سطراً في التغيير |
| [LibraryRepository.cs](backend/src/QuranCircles.Data/Features/Library/LibraryRepository.cs) | تنفيذ استعلامات EF | عالية | PublicContents وPublicSections وبقاء الفلترة في SQL وأقفال التعديل | سطراً سطراً في التغيير |
| [ILibraryRepository.cs](backend/src/QuranCircles.Data/Features/Library/ILibraryRepository.cs) | العقد بين BS وData | متوسطة | فصل مداخل الإدارة عن العامة دون راية isAdmin | الفروقات مع تتبع المسار أول مرة |
| [ContentFilter.cs](backend/src/QuranCircles.Data/Features/Library/Models/ContentFilter.cs) | معايير البحث | متوسطة | التصنيف والبحث وحجم الصفحة | الفروقات مع تتبع المسار أول مرة |
| [ContentPage.cs](backend/src/QuranCircles.Data/Features/Library/Models/ContentPage.cs) | نتيجة الاستعلام | منخفضة | الإجمالي قبل الاقتطاع | الفروقات |
| [LibraryMapping.cs](backend/src/QuranCircles.BS/Features/Library/LibraryMapping.cs) | تحويل النتائج | عالية | الحقول العامة لا تكشف المسارات أو بيانات المحررين | سطراً سطراً في التغيير |
| [PublicLibrary.cs](backend/src/QuranCircles.BS/Features/Library/Models/PublicLibrary.cs) | حقول الزائر | عالية | استبعاد إصدارات التعديل والبيانات الداخلية | سطراً سطراً في التغيير |
| [LibraryDetails.cs](backend/src/QuranCircles.BS/Features/Library/Models/LibraryDetails.cs) | بيانات المحرّر | متوسطة | حالة النشر والإصدار المناسب لكل مورد | الفروقات مع تتبع المسار أول مرة |
| [LibraryPage.cs](backend/src/QuranCircles.BS/Features/Library/Models/LibraryPage.cs) | ترقيم النتائج | متوسطة | الصفحة الفارغة وعدد الصفحات | الفروقات مع تتبع المسار أول مرة |
| [LibraryService.Catalog.cs](backend/src/QuranCircles.BS/Features/Library/LibraryService.Catalog.cs) | تعديل التصنيفات والدروس والنشر | عالية | المسودة الابتدائية والإيقاف دون تغيير الدروس والتحقق من النسخة | سطراً سطراً في التغيير |
| [LibraryService.Sections.cs](backend/src/QuranCircles.BS/Features/Library/LibraryService.Sections.cs) | تحرير الأقسام وإعادة ترتيبها | عالية | عدم خلط الدروس وتحديث نسخة الأب في المعاملة نفسها | سطراً سطراً في التغيير |
| [LibraryException.cs](backend/src/QuranCircles.BS/Features/Library/LibraryException.cs) | حالات أخطاء المكتبة | منخفضة | رقابة الرسالة العامة | الفروقات |
| [GlobalExceptionHandler.cs](backend/src/QuranCircles.Api/Errors/GlobalExceptionHandler.cs) | ترجمة الأخطاء | متوسطة | 404 موحدة و409 للتعارض | الفروقات مع تتبع المسار أول مرة |
| [DependencyInjection.cs](backend/src/QuranCircles.BS/DependencyInjection.cs) | تسجيل خدمة المكتبة | منخفضة | نطاق الطلب | الفروقات |
| [DependencyInjection.cs](backend/src/QuranCircles.Data/DependencyInjection.cs) | تسجيل المستودع | منخفضة | ربط العقد بالتنفيذ | الفروقات |
| [EducationalCategory.cs](backend/src/QuranCircles.Data/Features/Library/EducationalCategory.cs) | كيان التصنيف | متوسطة | IsActive وترتيب العرض | الفروقات مع تتبع المسار أول مرة |
| [EducationalContent.cs](backend/src/QuranCircles.Data/Features/Library/EducationalContent.cs) | كيان الدرس | عالية | ارتباط التصنيف وحالة النشر والمحرر | سطراً سطراً في التغيير |
| [EducationalSection.cs](backend/src/QuranCircles.Data/Features/Library/EducationalSection.cs) | كيان القسم | متوسطة | الأب والنص ونسخة التعديل | الفروقات مع تتبع المسار أول مرة |
| [QuranCirclesDbContext.cs](backend/src/QuranCircles.Data/Persistence/QuranCirclesDbContext.cs) | ربط جداول EF | متوسطة | تطبيق إعدادات الجداول الثلاثة | الفروقات مع تتبع المسار أول مرة |
| [EducationalCategoryConfiguration.cs](backend/src/QuranCircles.Data/Persistence/Configurations/EducationalCategoryConfiguration.cs) | قيود التصنيف | عالية | الاسم والترتيب وxmin | سطراً سطراً في التغيير |
| [EducationalContentConfiguration.cs](backend/src/QuranCircles.Data/Persistence/Configurations/EducationalContentConfiguration.cs) | قيود الدرس | عالية | ارتباطات المستخدمين ومنع حذف التصنيف المستخدم | سطراً سطراً في التغيير |
| [EducationalSectionConfiguration.cs](backend/src/QuranCircles.Data/Persistence/Configurations/EducationalSectionConfiguration.cs) | قيود القسم | عالية | حذف الأقسام التابعة مع الدرس فقط | سطراً سطراً في التغيير |
| [AuditAction.cs](backend/src/QuranCircles.Data/Features/Audit/AuditAction.cs) | أحداث المكتبة | عالية | ثبات الأكواد السابقة وإضافة 64 إلى 75 | سطراً سطراً في التغيير |
| [AuditLogConfiguration.cs](backend/src/QuranCircles.Data/Persistence/Configurations/AuditLogConfiguration.cs) | قيد سجل التدقيق | عالية | مطابقة الأكواد المضافة | سطراً سطراً في التغيير |
| [20261228221610_AddLibrary.cs](backend/src/QuranCircles.Data/Migrations/20261228221610_AddLibrary.cs) | ترقية قاعدة البيانات | عالية | راجع Up وDown والقيد وسلوك الحذف | سطراً سطراً في التغيير |
| [20261228221610_AddLibrary.Designer.cs](backend/src/QuranCircles.Data/Migrations/20261228221610_AddLibrary.Designer.cs) | وصف النموذج المولد | عالية | الجداول والمفاتيح وقيد التدقيق | البنية والفروقات المولّدة |
| [QuranCirclesDbContextModelSnapshot.cs](backend/src/QuranCircles.Data/Migrations/QuranCirclesDbContextModelSnapshot.cs) | لقطة EF | عالية | اتساق النموذج مع الترقية | البنية والفروقات المولّدة |
| [library-grants.sql](backend/database/library-grants.sql) | صلاحيات حساب التطبيق | عالية | الجداول الثلاثة فقط | سطراً سطراً في التغيير |
| [library.component.ts](frontend/admin/src/app/features/library/library.component.ts) | تنسيق الشاشة والطلبات | عالية | تأكيد النشر والحذف ومنع إعادة الطلب الملتبس | سطراً سطراً في التغيير |
| [library-api.service.ts](frontend/admin/src/app/features/library/library-api.service.ts) | اتصال Angular بالـAPI | متوسطة | المسارات وإرسال نسخة الدرس أو القسم مع الطلب الصحيح | الفروقات مع تتبع المسار أول مرة |
| [library.models.ts](frontend/admin/src/app/features/library/library.models.ts) | أنواع البيانات والتبديل | متوسطة | الحدود وعدم تعديل الترتيب قبل نجاح الطلب | الفروقات مع تتبع المسار أول مرة |
| [library.component.html](frontend/admin/src/app/features/library/library.component.html) | الفهرس والمحرر والمعاينة | متوسطة | رسائل المسودة والتصنيف الموقوف والنصوص الآمنة | الفروقات مع تتبع المسار أول مرة |
| [library.component.scss](frontend/admin/src/app/features/library/library.component.scss) | تنسيق المكتبة | منخفضة | التفاف العناصر عند عرض الهاتف | الفروقات |
| [library-editor.component.ts](frontend/admin/src/app/features/library/library-editor.component.ts) | نموذج الإدخال | متوسطة | تطبيع النص والترتيب وحالة الطلب | الفروقات مع تتبع المسار أول مرة |
| [library-editor.component.html](frontend/admin/src/app/features/library/library-editor.component.html) | نافذة الكتابة | متوسطة | العناوين والتنبيه عند تعديل درس منشور | الفروقات مع تتبع المسار أول مرة |
| [app.routes.ts](frontend/admin/src/app/app.routes.ts) | مسار المكتبة | عالية | تفعيل حارس SuperAdmin | سطراً سطراً في التغيير |
| [admin-layout.component.html](frontend/admin/src/app/layout/admin-layout/admin-layout.component.html) | التنقل | منخفضة | ظهور رابط المكتبة للدور المخصص | الفروقات |
| [library-integration.ps1](backend/verification/library-integration.ps1) | تجربة API مع PostgreSQL | عالية | عزل قاعدة الاختبار وحالات 404 و409 واختبار تراجع التدقيق | سطراً سطراً في التغيير |
| [library.spec.ts](frontend/admin/tests/library.spec.ts) | اختبارات العميل | متوسطة | فلترة المسودات والطلبات المكررة وحالة التعارض | الفروقات مع تتبع المسار أول مرة |
| [run-tests.mjs](frontend/admin/tests/run-tests.mjs) | مشغل فحوص العميل | منخفضة | تضمين الاختبارات الجديدة | الفروقات |
| [05_Implementation_Roadmap_AR.md](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | تحديث التقدم | منخفضة | حدود الدفعة وما يبقى للمرفقات | الفروقات |
| [M08_2_REVIEW.md](M08_2_REVIEW.md) | دليل التسليم | منخفضة | مسار المراجعة وحدود التحقق | الفروقات |

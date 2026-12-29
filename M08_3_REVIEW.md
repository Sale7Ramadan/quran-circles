# مراجعة M-08.3 — صور المكتبة ومرفقات الدروس

## ابدأ بملف واحد يتعثر رفعه

1. في [`attachment-upload.component.ts`](frontend/admin/src/app/features/library/attachment-upload.component.ts) تابع `newUpload → send → retry`. جرّب إعادة كتابة `retry` بيدك في مكانها. توليد UUID عند الاختيار يتيح إعادة إرسال العملية ذاتها حتى مع ضياع الرد.
2. تابع الترويسات في [`library-api.service.ts`](frontend/admin/src/app/features/library/library-api.service.ts) ثم الملف في [`AdminLibraryController.Media.cs`](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.Media.cs) و[`LibraryUpload.cs`](backend/src/QuranCircles.BS/Features/Files/LibraryUpload.cs). المؤقت يجعل قراءة الملف ثانية ممكنة دون إبقاء التسجيل كاملاً في مصفوفة بايتات.
3. اقرأ [`LibraryService.Attachments.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Attachments.cs) مع [`EducationalAttachmentConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/EducationalAttachmentConfiguration.cs). تحقق من البصمة قبل تحويل الصورة أو إزالة الوسوم. افحص العملية السابقة قبل رفض النسخة القديمة، فالرفع الأول يمكن أن يكون هو من غيّرها. يحسم الفهرس الفريد سباق طلبين حتى إن دخلا معاً.
4. اقرأ [`LibraryService.Media.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Media.cs) مع [`LibraryRepository.Media.cs`](backend/src/QuranCircles.Data/Features/Library/LibraryRepository.Media.cs). تتبع متى يصبح حذف الملف آمناً، ولماذا يراعي التنظيف مراجع المسودات أيضاً. راجع [`AudioProcessor.cs`](backend/src/QuranCircles.BS/Features/Files/AudioProcessor.cs) ثم [`library-audio.component.ts`](frontend/admin/src/app/features/library/library-audio.component.ts) لتتبّع الانتقال داخل الصوت.
5. في [`library-media-checks.ps1`](backend/verification/library-media-checks.ps1) راجع حالتي ضياع الرد وفشل كتابة التدقيق. طابقهما مع [`library.spec.ts`](frontend/admin/tests/library.spec.ts).

## تجربة محلية

شغّل [Start.cmd](Start.cmd) ثم افتح «المكتبة التعليمية» بحساب SuperAdmin. اختر تصنيفاً أو أنشئه بصورة اختيارية، ثم احفظ درساً بغلاف. أضف قسماً واضغط «إضافة مرفقات». اختر صورة وتسجيل MP3 ثم اضغط «رفع الملفات». جرّب تغيير الترتيب ومعاينة المسودة وتشغيل التسجيل. انشر الدرس تحت تصنيف فعال وجرّب الانتقال داخل التسجيل. عند إلغاء النشر يُمنع طلب رابط الملف العام مجدداً. أوقف البيئة عبر [Stop.cmd](Stop.cmd).

يتوقف الطابور عند غياب تأكيد الحفظ. أعد المحاولة داخل النافذة نفسها ليصل ردّ يتضمن نسخة القسم، فتتابع الملفات التالية تلقائياً. لا تُرسل الملفات الناجحة مجدداً. إذا أُغلقت النافذة، راجع المرفقات المحفوظة قبل اختيار الملفات الناقصة. اختيار الملف مجدداً ينشئ عملية جديدة. عند التعارض 409 أغلِق النافذة وراجع القائمة المحدثة.

## الفحص والحدود

- نجح بناء .NET بلا أخطاء أو تحذيرات، ونجح بناء Angular واختبار 352 حالة. لم يرصد EF فرقاً معلّقاً في النموذج.
- ولّد EF ترحيل `20261229230158_AddLibraryMedia`. روجع SQL وطُبق الرجوع وإعادة الترقية على قاعدة مؤقتة فارغة من بيانات العمل فقط. اختبارات المكتبة مع هذين التحققين نجحت في 41 تحققاً و131 طلب HTTPS. اختبارات الصور السابقة نجحت في 45 فحصاً.
- اختُبر فشل سجل التدقيق والحفاظ على الغلاف، الرفع المتزامن، الملفات غير الصالحة وتجاوز الحجم والمدة، النشر والإخفاء، النطاقان 206 و416، الحذف والتنظيف. طُبّقت الترقية للأمام والمنح على قاعدة التطوير، وتحقّقنا من سجل الترحيل ومن القراءة بدور التطبيق. لا تستخدم Down على بيانات فعلية فهو يسقط الجدول وقد يتعارض مع سجلات التدقيق الجديدة.
- في Chrome مخفي مرّت تجربة من 101 طلب على بيئة اختبار معزولة. شملت المراجعة 390 و768 و1440 بكسل. اعترض الاختبار الرد الثاني بعد 201، ثم أعاد إرسال معرّفه واستلم 200. عمل تشغيل المسودة والانتقال إلى الثانية 19 بعد النشر. أخطاء الشبكة المتوقعة اقتصرت على فحص الجلسة الأولي قبل الدخول والانقطاع المحاكى.
- استخدم الاختبار إطارات MP3 صامتة، دون تقييم جودة تسجيل بشري أو استهلاك ذاكرة تحت ضغط. المعاينة الخاصة تحتاج MediaSource مع MP3 وتحمّل المقاطع بالتتابع. لم يُختبر Flutter أو Nginx أو متصفح آخر. مزود الفحص المحلي يتطلب Windows وAMSI. عند تعذّر إثبات حالة الحفظ أو فحص المراجع يُحتفظ بالملف للصيانة. لا توجد خدمة حذف دورية جديدة.
- أوامر إعادة الفحص من جذر المشروع في PowerShell على Windows بعد تجهيز الأدوات والشهادة المحلية واستخدام ملف SQL جديد في المجلد المحلي المتجاهل من Git

```powershell
dotnet build backend/QuranCircles.slnx
dotnet ef migrations has-pending-model-changes -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build
dotnet ef migrations script -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build -o backend/.local/media-schema.sql
$schema = (Resolve-Path backend/.local/media-schema.sql).Path
& ./backend/verification/library-integration.ps1 -SchemaSql $schema
& ./backend/verification/images-integration.ps1 -SchemaSql $schema
Push-Location frontend/admin
try {
    npm.cmd test
    npm.cmd run build
} finally { Pop-Location }
```

يُعيد السكربت المرفق فحوص المكتبة المعتادة. فحصا الرجوع وإعادة الترقية ومحاكاة قطع الرد في المتصفح نُفّذت محلياً بصورة منفصلة.

## دليل الملفات

القراءة سطراً سطراً تخص الأسطر المتغيرة وسياقها المباشر. افتح اسم الملف للوصول إلى الكود. في ملفات EF المولّدة يكفي فحص الفروقات البنيوية.

### واجهة الإدارة

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`attachment-upload.component.html`](frontend/admin/src/app/features/library/attachment-upload.component.html) | متوسطة | الفروقات فقط | يعرض حالة مستقلة لكل ملف ويتيح إعادة المحاولة عند إمكانها. |
| [`attachment-upload.component.ts`](frontend/admin/src/app/features/library/attachment-upload.component.ts) | عالية | سطراً سطراً | يدير طابور الرفع. راجع ثبات المعرّف والتوقف عند غياب التأكيد واستئناف الباقي بالنسخة الصحيحة. |
| [`image-picker.component.html`](frontend/admin/src/app/shared/image-picker/image-picker.component.html) | منخفضة | الفروقات فقط | يعرض التسمية حسب الاستخدام. |
| [`image-picker.component.ts`](frontend/admin/src/app/shared/image-picker/image-picker.component.ts) | منخفضة | الفروقات فقط | يضيف تسمية قابلة للتخصيص. حافظ على السلوك السابق للصور الأخرى. |
| [`library-api.service.ts`](frontend/admin/src/app/features/library/library-api.service.ts) | عالية | سطراً سطراً | يرسل الملفات وترويسات النسخة والعملية ويقرأ نطاقات مصادقاً عليها. |
| [`library-audio.component.ts`](frontend/admin/src/app/features/library/library-audio.component.ts) | عالية | سطراً سطراً | يشغّل الصوت. راجع الفصل بين العام والخاص وطلبات 206 وتعليق الجلب وتحرير المصادر. |
| [`library-editor.component.html`](frontend/admin/src/app/features/library/library-editor.component.html) | منخفضة | الفروقات فقط | يضع منتقي الصور ضمن تحرير التصنيف أو الدرس. |
| [`library-editor.component.ts`](frontend/admin/src/app/features/library/library-editor.component.ts) | متوسطة | الفروقات فقط | يربط تغيّر الصورة بالحفظ ويفصل القسم النصي عن الغلاف. |
| [`library-image.component.ts`](frontend/admin/src/app/features/library/library-image.component.ts) | متوسطة | الفروقات فقط | يعرض الصورة المؤقتة بهوية المدير ويلغي الطلب والرابط عند تبدّل المورد. |
| [`library.component.html`](frontend/admin/src/app/features/library/library.component.html) | متوسطة | الفروقات فقط | يعرض المرفقات والأوامر واللاعب المناسب لحالة النشر والتصنيف. |
| [`library.component.scss`](frontend/admin/src/app/features/library/library.component.scss) | منخفضة | الفروقات فقط | ينسّق الترتيب والأزرار والتفافها على الهاتف. |
| [`library.component.ts`](frontend/admin/src/app/features/library/library.component.ts) | عالية | سطراً سطراً | ينسّق حفظ البيانات ثم الصورة. راجع فشل الخطوة الثانية وتحديث النسخ بعد الإغلاق وترتيب المرفقات. |
| [`library.models.ts`](frontend/admin/src/app/features/library/library.models.ts) | متوسطة | الفروقات فقط | يصف أنواع الملفات ونتيجة الرفع والنماذج الموسعة. |
| [`library.spec.ts`](frontend/admin/tests/library.spec.ts) | متوسطة | الفروقات فقط | يختبر ثبات المعرّف ومنع الإرسال المكرر واستئناف الطابور وفشل الغلاف ونطاق الصوت. |

### API

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`AdminLibraryController.cs`](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.cs) | متوسطة | الفروقات فقط | يجمع جزأي المتحكم تحت حماية SuperAdmin ومنع التخزين المؤقت. |
| [`AdminLibraryController.Media.cs`](backend/src/QuranCircles.Api/Features/Library/AdminLibraryController.Media.cs) | عالية | سطراً سطراً | يتلقى الملف والترويسات. راجع عدد الأجزاء والحدود والتحقق قبل القراءة وإرجاع النطاقات. |
| [`appsettings.json`](backend/src/QuranCircles.Api/appsettings.json) | متوسطة | الفروقات فقط | يحدد الحجم والمدة وأبعاد الصور. قارنه مع قيود بدء التشغيل. |
| [`GlobalExceptionHandler.cs`](backend/src/QuranCircles.Api/Errors/GlobalExceptionHandler.cs) | منخفضة | الفروقات فقط | يوضح تعطل فحص الملف. راجع رسالة 503 المشتركة. |
| [`ImageRegistration.cs`](backend/src/QuranCircles.Api/Features/Files/ImageRegistration.cs) | عالية | سطراً سطراً | يسجل التخزين والفحص. تحقق من حدود الحجم والتوازي عند الإقلاع. |
| [`PublicLibraryController.cs`](backend/src/QuranCircles.Api/Features/Library/PublicLibraryController.cs) | عالية | سطراً سطراً | يقدّم الملفات للزائر. تحقق من استخدام عمليات القراءة العامة ودعم Range للصوت فقط. |
| [`ReorderAttachmentsRequest.cs`](backend/src/QuranCircles.Api/Features/Library/Requests/ReorderAttachmentsRequest.cs) | متوسطة | الفروقات فقط | يربط قائمة المعرّفات بنسخة القسم ويرفض الحقول الدخيلة. |
| [`StreamUploadAttribute.cs`](backend/src/QuranCircles.Api/Features/Library/Requests/StreamUploadAttribute.cs) | عالية | سطراً سطراً | يعطل معالجة النموذج التلقائية لمرفق القسم وحده حتى يقرأه المسار تدريجياً. |

### قواعد العمل

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`AudioProcessor.cs`](backend/src/QuranCircles.BS/Features/Files/AudioProcessor.cs) | عالية | سطراً سطراً | يفحص إطارات MP3. تتبع حدود القراءة ومعدل العينة والمدة وموضع البداية بعد إزالة الوسوم. |
| [`FileUploadOptions.cs`](backend/src/QuranCircles.BS/Features/Files/FileUploadOptions.cs) | متوسطة | الفروقات فقط | يضبط القيم الاحتياطية للحدود وجودة المعالجة. |
| [`ImageService.cs`](backend/src/QuranCircles.BS/Features/Files/ImageService.cs) | عالية | سطراً سطراً | يعالج الأنواع المشتركة. تتبع فحص الصورة واختيار الإعداد والحفظ قبل المعاملة. |
| [`LibraryDetails.cs`](backend/src/QuranCircles.BS/Features/Library/Models/LibraryDetails.cs) | متوسطة | الفروقات فقط | يضيف مؤشرات الصور والمرفقات لنموذج الإدارة ويحافظ على النسخة. |
| [`LibraryMapping.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryMapping.cs) | عالية | سطراً سطراً | يحوّل الكيانات ويرتب المرفقات. تأكد من حجب المسار والبصمة ومعرّف العملية. |
| [`LibraryMedia.cs`](backend/src/QuranCircles.BS/Features/Library/Models/LibraryMedia.cs) | متوسطة | الفروقات فقط | يحدد شكل الرد وتفاصيل المرفق وتدفق القراءة الداخلي. |
| [`LibraryService.Attachments.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Attachments.cs) | عالية | سطراً سطراً | ينسّق البصمة والمحاولة المكررة والقفل والترتيب والحذف. راجع السباق والتعارض وتحديث النسخ. |
| [`LibraryService.Catalog.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Catalog.cs) | عالية | سطراً سطراً | يجمع صورة التصنيف والغلاف ومرفقات الدرس عند الحذف قبل زوال سجلاتها. |
| [`LibraryService.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.cs) | متوسطة | الفروقات فقط | يحقن خدمات الملفات والإعدادات. تتبع انتقال العملية إلى المعاملة الحالية. |
| [`LibraryService.Media.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Media.cs) | عالية | سطراً سطراً | يفتح الملفات ويستبدلها وينظفها. تتبع نجاح المعاملة والفشل المؤكد والنتيجة المجهولة. |
| [`LibraryService.Sections.cs`](backend/src/QuranCircles.BS/Features/Library/LibraryService.Sections.cs) | عالية | سطراً سطراً | يتعامل مع حذف قسم. راجع جمع مفاتيحه وفحص نسخته وتحديث الأب. |
| [`LibraryUpload.cs`](backend/src/QuranCircles.BS/Features/Files/LibraryUpload.cs) | عالية | سطراً سطراً | ينقل إلى مؤقت. راجع قياس البايتات الفعلية والإلغاء وإغلاق الملف عند الفشل. |
| [`LocalMalwareScanner.cs`](backend/src/QuranCircles.BS/Features/Files/LocalMalwareScanner.cs) | عالية | سطراً سطراً | يفحص الصوت عبر ذاكرة مرتبطة بالملف. راجع تحرير الموارد والرفض عند تعذّر الفحص. |
| [`PublicLibrary.cs`](backend/src/QuranCircles.BS/Features/Library/Models/PublicLibrary.cs) | متوسطة | الفروقات فقط | يحدّد بيانات الزائر. لا تعرض الحقول الداخلية. |

### البيانات والتخزين

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`20261229230158_AddLibraryMedia.cs`](backend/src/QuranCircles.Data/Migrations/20261229230158_AddLibraryMedia.cs) | عالية | الفروقات البنيوية | ترحيل EF. راجع Up وDown وSQL والتفرّد والحذف المتتالي وقيد التدقيق. |
| [`20261229230158_AddLibraryMedia.Designer.cs`](backend/src/QuranCircles.Data/Migrations/20261229230158_AddLibraryMedia.Designer.cs) | عالية | الفروقات البنيوية | نموذج الترحيل المولّد. طابق القيود والفهارس مع اللقطة. |
| [`AuditAction.cs`](backend/src/QuranCircles.Data/Features/Audit/AuditAction.cs) | متوسطة | الفروقات فقط | يثبت ترقيم عمليات الوسائط من 76 إلى 80. |
| [`AuditLogConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/AuditLogConfiguration.cs) | عالية | سطراً سطراً | يوسّع قيد الأحداث المقبولة فقط حتى 80. |
| [`EducationalAttachment.cs`](backend/src/QuranCircles.Data/Features/Library/EducationalAttachment.cs) | متوسطة | الفروقات فقط | يحفظ علاقة الملف بقسمه وهويته ونوعه وبصمته. راجع ترقيم النوع. |
| [`EducationalAttachmentConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/EducationalAttachmentConfiguration.cs) | عالية | سطراً سطراً | يطبق الفهرس الفريد وطول البصمة وقيود الحجم والنوع والعلاقة. |
| [`EducationalSection.cs`](backend/src/QuranCircles.Data/Features/Library/EducationalSection.cs) | متوسطة | الفروقات فقط | يربط القسم بمجموعة مرفقاته. |
| [`ILibraryRepository.cs`](backend/src/QuranCircles.Data/Features/Library/ILibraryRepository.cs) | متوسطة | الفروقات فقط | يفصل القراءة العامة عن الإدارية ويعرّف عمليات المراجع والنسخة. |
| [`LibraryRepository.cs`](backend/src/QuranCircles.Data/Features/Library/LibraryRepository.cs) | عالية | سطراً سطراً | يحمّل المرفقات مع الأقسام. تأكد من بقاء شروط النشر والإتاحة. |
| [`LibraryRepository.Media.cs`](backend/src/QuranCircles.Data/Features/Library/LibraryRepository.Media.cs) | عالية | سطراً سطراً | يتحقق من النشر وفعلية التصنيف ويبحث عن المراجع دون استبعاد المخفي عند التنظيف. |
| [`LocalFileStorage.cs`](backend/src/QuranCircles.Data/FileStorage/LocalFileStorage.cs) | عالية | سطراً سطراً | يتيح مساراً داخلياً للمؤقت. راجع رفض الروابط والتحقق من بنية المفتاح. |
| [`QuranCirclesDbContext.cs`](backend/src/QuranCircles.Data/Persistence/QuranCirclesDbContext.cs) | متوسطة | الفروقات فقط | يعرّف مجموعة المرفقات على السياق. |
| [`QuranCirclesDbContextModelSnapshot.cs`](backend/src/QuranCircles.Data/Migrations/QuranCirclesDbContextModelSnapshot.cs) | عالية | الفروقات البنيوية | لقطة EF. افحص الجدول والفهارس والقيد دون تغييرات جانبية. |
| [`UploadSpool.cs`](backend/src/QuranCircles.Data/FileStorage/UploadSpool.cs) | عالية | سطراً سطراً | ينشئ مؤقتاً عشوائي الاسم ويضمن حذفه عند الإغلاق. |

### المنح

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`library-media-grants.sql`](backend/database/library-media-grants.sql) | عالية | سطراً سطراً | يمنح دور التطبيق العمليات الأربع على جدول المرفقات فقط. |

### التحقق

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`library-integration.ps1`](backend/verification/library-integration.ps1) | متوسطة | الفروقات فقط | يربط المنح والفحوص ببيئة مؤقتة. تحقق من دور الاختبار. |
| [`library-media-checks.ps1`](backend/verification/library-media-checks.ps1) | متوسطة | الفروقات فقط | يختبر إعادة المحاولة والتزامن والتدقيق وفشل الاستبدال وإخفاء الروابط والتنظيف. |

### الوثائق والمخططات

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`03_Database_Design_AR.md`](Quran_Project_Docs/03_Database_Design_AR.md) | متوسطة | الفروقات فقط | يحدد عمودي إعادة المحاولة والنوع وطول البصمة. |
| [`04_ERD_AR.md`](Quran_Project_Docs/04_ERD_AR.md) | منخفضة | الفروقات فقط | يربط المخطط بالتعديل دون تغيير العلاقات. |
| [`05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | الفروقات فقط | يوثق النطاق المنجز والدفعات التالية المقترحة. |
| [`08_REST_API_AR.md`](Quran_Project_Docs/08_REST_API_AR.md) | متوسطة | الفروقات فقط | يصف المسارات والإصدارات. طابق 200 و201 و409 مع التنفيذ. |
| [`11_File_Storage_Design_AR.md`](Quran_Project_Docs/11_File_Storage_Design_AR.md) | متوسطة | الفروقات فقط | يشرح التخزين والتنظيف وحدود تشغيل المسودات. |
| [`ERD_06_Library.dot`](Quran_Project_Docs/diagrams/ERD_06_Library.dot) | منخفضة | الفروقات فقط | مصدر الرسم. طابق الحقلين مع القاموس. |
| [`ERD_06_Library.svg`](Quran_Project_Docs/diagrams/ERD_06_Library.svg) | منخفضة | الفروقات فقط | مخطط المكتبة المعروض. تأكد من ظهور حقول المرفق التسعة. |
| [`schema.json`](Quran_Project_Docs/diagrams/schema.json) | متوسطة | الفروقات فقط | قاموس المخطط. راجع النوع والتفرّد والطول. |

### دليل المراجعة

| الملف | الخطورة | طريقة القراءة | دوره وما تراجعه |
|---|---|---|---|
| [`M08_3_REVIEW.md`](M08_3_REVIEW.md) | منخفضة | الفروقات فقط | يجمع دليل التجربة والنتائج وحدود الفحص ومراجعة الملفات. |

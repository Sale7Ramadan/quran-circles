# M-08.1 | شعار الجامع وصورة المعلم

ابدأ بـ ImageService ثم المسجد والمعلم لمعرفة صاحب قرار الحذف. بعد ذلك اقرأ التخزين والفحص، ثم تابع ضغطة الحفظ في Angular. رتّبنا الجدول بنفس المسار.

## تجربة محلية

شغّل Start.cmd على Windows. من الجوامع المتاحة افتح بيانات جامع، اختر شعاراً وتراجع عنه ثم اختره واحفظ. بعد إعادة التحميل جرّب الاستبدال والحذف مع التأكيد. من المعلمين افتح معلماً ذكراً أو أنشئ حساباً جديداً. الصورة اختيارية وتظهر في التفاصيل. لا يرسل الاختيار طلباً قبل الحفظ. من أمثلة الفشل الجزئي رفع صورة PNG سليمة باسم JPG عند الإنشاء. يبقى السجل محفوظاً ويمكن اختيار ملف صحيح من التفاصيل.

- التخزين المحلي الافتراضي في بيئة التطوير عند التشغيل من مجلد API هو `backend/.local/storage`. لا ترفعه إلى Git. اضبط `FileStorage__RootPath` لمسار مطلق خاص خارج التطبيق عند النشر، واحتفظ بنسخة متسقة منه مع القاعدة.
- الرفع يعتمد على موفر مكافحة البرمجيات الخبيثة المحلي عبر [Windows AMSI](https://learn.microsoft.com/en-us/windows/win32/api/amsi/nf-amsi-amsiscanbuffer). على Linux أو عند تعذّر الفحص ترجع العملية 503. يلزم ربط ماسح نشر محلي واختباره قبل إتاحة الرفع على Linux. تضمين مكتبات الصور الأصلية لا يوفّر الماسح.
- المعالجة بواسطة [SkiaSharp](https://www.nuget.org/packages/SkiaSharp/4.159.0) بترخيص MIT. حجم الصور محدود، يقرأ الخادم صورة واحدة في الذاكرة بعد فحص طولها. يبدأ فحص صلاحيات المورد قبل معالجة المحتوى ويعاد داخل المعاملة. قد يخزّن ASP.NET Core نموذج الرفع مؤقتاً أثناء ربط الطلب.
- لا تخزّن الواجهة روابط دائمة للصور. يبقى الملف القديم عند غموض نتيجة الحفظ إلى حين التحقق. تنظيف ملفات `.part` عند التشغيل يخص الملفات المؤقتة فقط. لا تحذف الملفات النهائية غير المحسومة دون مراجعة المراجع في وقت صيانة.
- لا جداول أو migrations جديدة. تُستخدم عمليتا التدقيق الموجودتان MosqueUpdated وTeacherUpdated دون تخزين أسماء ملفات المستخدمين أو مفاتيح التخزين في سجل التدقيق.

## الفحص

- نجح Debug وRelease، وفحص EF لم يجد اختلافاً عن آخر ترحيل، ولم يعرض فحص NuGet تنبيهات ثغرات معروفة للمكتبات المباشرة أو التابعة.
- نجح 45 تحققاً مع API حقيقية وقاعدة PostgreSQL 16 منفصلة تحت Windows. شمل ذلك رفض الطلبات غير المسموحة وتعارض النسخة، إعادة ترميز الملفات وفشل المعاملة أثناء الاستبدال. يعطّل الاختبار صلاحية إدراج سجل التدقيق لحساب الفحص مؤقتاً داخل القاعدة المعزولة فقط.
- نجحت اختبارات Angular البالغ عددها 343 وبناء الإنتاج وفحص التنسيق. فُحصت تسع حالات عرض عبر Playwright بالخلفية على 1440×900 و768×1024 و390×844. استُخدم بناء الإنتاج مع API الاختبار عبر HTTPS. تحققنا من اختيار الصورة وإلغائها والحفظ والحذف، ومن استكمال رفع شعار بعد رفضه دون إعادة إنشاء الجامع. ورد 401 لمحاولة تجديد جلسة الزائر قبل تسجيل الدخول، و415 للصورة المخالفة المقصودة. لم تظهر أخطاء غير متوقعة في مسار الصور.
- لم تُحاكَ خسارة تأكيد Commit على الشبكة، ولم نجر اختبار ضغط أو فحصاً على هاتف فعلي أو بيئة Linux.

لإعادة اختبار الخادم على جهاز التطوير من جذر المشروع مع أدوات EF وPostgreSQL المثبتة وشهادة HTTPS محلية موثوقة، شغّل الأوامر التالية في PowerShell 7.

```powershell
dotnet build backend/QuranCircles.slnx
dotnet ef migrations script --no-build --project backend/src/QuranCircles.Data --startup-project backend/src/QuranCircles.Api --output backend/.local/m08-schema.sql
& ./backend/verification/images-integration.ps1 -SchemaSql (Resolve-Path backend/.local/m08-schema.sql).Path
```

## ترتيب القراءة وخطورة كل ملف

| الترتيب | الملفات | الخطورة | الوظيفة ونقطة المراجعة | طريقة القراءة |
|---|---|---|---|---|
| 1 | [ImageService.cs](backend/src/QuranCircles.BS/Features/Files/ImageService.cs) | عالية | تتبع تجهيز الصورة قبل المعاملة، وقرار حذف الملف عند الفشل المؤكد أو تركه عند غموض نتيجة الحفظ. | سطر بسطر مع موضع الاستدعاء |
| 2 | [MosqueService.cs](backend/src/QuranCircles.BS/Features/Mosques/MosqueService.cs) | عالية | راجع نطاق المدير وإعادة فحص النسخة بعد القفل وتسجيل التغيير ضمن المعاملة. | سطر بسطر مع موضع الاستدعاء |
| 3 | [TeacherService.cs](backend/src/QuranCircles.BS/Features/Teachers/TeacherService.cs) | عالية | راجع قيود الجنس والعضوية المشتركة وقفل الحساب وتحديث نسخه مع الصورة. | سطر بسطر مع موضع الاستدعاء |
| 4 | [IFileStorage.cs](backend/src/QuranCircles.Data/FileStorage/IFileStorage.cs) | متوسطة | عقد الحفظ والقراءة والحذف والتحقق من الوجود. راجع ملكية الـStream. | الفروقات مع تتبّع المسار |
| 5 | [LocalFileStorage.cs](backend/src/QuranCircles.Data/FileStorage/LocalFileStorage.cs) | عالية | راجع المفتاح المولّد، رفض الروابط، حصر المسارات، تنظيف المؤقت والنقل دون استبدال ملف قائم. | سطر بسطر مع موضع الاستدعاء |
| 6 | [FileValidator.cs](backend/src/QuranCircles.BS/Features/Files/FileValidator.cs) | عالية | تطابق الامتداد والنوع والتوقيع مع الحجم الحقيقي وحدود القراءة. | سطر بسطر مع موضع الاستدعاء |
| 7 | [LocalMalwareScanner.cs](backend/src/QuranCircles.BS/Features/Files/LocalMalwareScanner.cs) | عالية | فحص AMSI المحلي. راجع رفض النتائج غير الآمنة وتعذر الفحص وإغلاق سياق الماسح. | سطر بسطر مع موضع الاستدعاء |
| 8 | [ImageProcessor.cs](backend/src/QuranCircles.BS/Features/Files/ImageProcessor.cs) | عالية | حماية الذاكرة قبل فك الصورة، رفض الحركة والتلف، اتجاه الكاميرا، WebP دون بيانات المصدر الوصفية. | سطر بسطر مع موضع الاستدعاء |
| 9 | [image-change.ts](frontend/admin/src/app/shared/image-picker/image-change.ts) | عالية | الصورتان تمران بنفس تسلسل الطلبات. تحقق من النطاق بعد الطلب الأول، النسخة الجديدة والفشل الجزئي دون إعادة الإنشاء. | سطر بسطر مع موضع الاستدعاء |
| 10 | [mosque-editor.component.ts](frontend/admin/src/app/features/mosques/mosque-editor/mosque-editor.component.ts) | عالية | راجع الفصل بين حفظ البيانات وتغيير الشعار، إعادة التحميل بعد التعارض ورسالة نجاح الإنشاء الجزئي. | سطر بسطر مع موضع الاستدعاء |
| 11 | [teacher-editor.component.ts](frontend/admin/src/app/features/teachers/teacher-editor.component.ts) | عالية | عزل الصورة حسب الحساب والجامع والمعلم والجنس، ومنع إرسالها بعد تبديل السياق. | سطر بسطر مع موضع الاستدعاء |
| 12 | [image-picker.component.ts](frontend/admin/src/app/shared/image-picker/image-picker.component.ts) | متوسطة | معاينة مؤقتة، إلغاء الطلب وتحرير رابط العرض، ومسح الاختيار السابق عند رفض البديل. | الفروقات مع تتبّع المسار |
| 13 | [image-picker.component.html](frontend/admin/src/app/shared/image-picker/image-picker.component.html) | متوسطة | تتبّع أزرار الاختيار والتراجع والتأكيد وحالات التحميل والخطأ داخل نموذج الأب. | الفروقات مع تتبّع المسار |
| 14 | [image-picker.component.scss](frontend/admin/src/app/shared/image-picker/image-picker.component.scss) | منخفضة | التفاف الأزرار ووضوح المعاينة على الهاتف. | الفروقات فقط |
| 15 | [mosque-editor.component.html](frontend/admin/src/app/features/mosques/mosque-editor/mosque-editor.component.html)، [teacher-editor.component.html](frontend/admin/src/app/features/teachers/teacher-editor.component.html) | منخفضة | ربط مكوّن الاختيار داخل النموذج، وظهور صورة المعلّم الذكر فقط. | الفروقات فقط |
| 16 | [mosques.api.ts](frontend/admin/src/app/features/mosques/mosques.api.ts)، [teachers.api.ts](frontend/admin/src/app/features/teachers/teachers.api.ts) | متوسطة | راجع عنوان المورد المشفّر وقراءة الـBlob وتمرير النسخة للطلب الخاص بالصورة. | الفروقات مع تتبّع المسار |
| 17 | [mosques.models.ts](frontend/admin/src/app/features/mosques/mosques.models.ts)، [teachers.models.ts](frontend/admin/src/app/features/teachers/teachers.models.ts) | منخفضة | علامتا وجود الصورة لا تحملان مسار التخزين. | الفروقات فقط |
| 18 | [write-operation.ts](frontend/admin/src/app/shared/write-operation.ts) | متوسطة | رسالة مخصصة للفشل الجزئي مع الإبقاء على حظر إعادة المحاولة غير الآمنة. | الفروقات مع تتبّع المسار |
| 19 | [MosquesController.cs](backend/src/QuranCircles.Api/Features/Mosques/MosquesController.cs)، [TeachersController.cs](backend/src/QuranCircles.Api/Features/Teachers/TeachersController.cs) | عالية | المسارات الستة محمية بالأدوار الحالية. راجع قيود الطلب وإرسال النسخة وقراءة الصورة الخاصة. | سطر بسطر مع موضع الاستدعاء |
| 20 | [ImageUploadRequest.cs](backend/src/QuranCircles.Api/Features/Files/ImageUploadRequest.cs) | متوسطة | استقبال ملف واحد والتخلص من المجرى بعد انتهاء العملية. | الفروقات مع تتبّع المسار |
| 21 | [UploadedFile.cs](backend/src/QuranCircles.BS/Features/Files/UploadedFile.cs) | منخفضة | عقد بيانات للملف يعزل IFormFile عن منطق الأعمال. | الفروقات فقط |
| 22 | [ImageRegistration.cs](backend/src/QuranCircles.Api/Features/Files/ImageRegistration.cs) | عالية | راجع مكان التخزين الخاص والتحقق من حدود الإعدادات وحد الرفع المشترك دون انتظار. | سطر بسطر مع موضع الاستدعاء |
| 23 | [Program.cs](backend/src/QuranCircles.Api/Program.cs) | متوسطة | تسجيل الخدمات وتنظيف بقايا الملفات المؤقتة قبل استقبال الطلبات. | الفروقات مع تتبّع المسار |
| 24 | [ImageException.cs](backend/src/QuranCircles.BS/Features/Files/ImageException.cs)، [GlobalExceptionHandler.cs](backend/src/QuranCircles.Api/Errors/GlobalExceptionHandler.cs) | متوسطة | تحويل الأخطاء إلى استجابات عربية آمنة، خصوصاً 409 و413 و415 و503. | الفروقات مع تتبّع المسار |
| 25 | [FileStorageOptions.cs](backend/src/QuranCircles.Data/FileStorage/FileStorageOptions.cs) | منخفضة | مسار التخزين يضبط على الخادم. | الفروقات فقط |
| 26 | [FileUploadOptions.cs](backend/src/QuranCircles.BS/Features/Files/FileUploadOptions.cs)، [ImageProcessingOptions.cs](backend/src/QuranCircles.BS/Features/Files/ImageProcessingOptions.cs)، [appsettings.json](backend/src/QuranCircles.Api/appsettings.json) | متوسطة | راجع حدود الأصل والناتج، عدد الرفعات المتزامنة والجودة حسب نوع الصورة. | الفروقات مع تتبّع المسار |
| 27 | [QuranCircles.BS.csproj](backend/src/QuranCircles.BS/QuranCircles.BS.csproj) | متوسطة | إصدارات SkiaSharp ومكتبات التشغيل الأصلية. راجع الفروقات وفحص الحزم. | الفروقات مع تتبّع المسار |
| 28 | [IMosqueRepository.cs](backend/src/QuranCircles.Data/Features/Mosques/IMosqueRepository.cs)، [MosqueRepository.cs](backend/src/QuranCircles.Data/Features/Mosques/MosqueRepository.cs)، [ITeacherRepository.cs](backend/src/QuranCircles.Data/Features/Teachers/ITeacherRepository.cs)، [TeacherRepository.cs](backend/src/QuranCircles.Data/Features/Teachers/TeacherRepository.cs) | عالية | تحقق من البحث عن أي مرجع قبل حذف الملف حتى ضمن السجلات غير النشطة، وإسقاط مرجع المعلم داخلياً. | سطر بسطر مع موضع الاستدعاء |
| 29 | [TeacherAccount.cs](backend/src/QuranCircles.Data/Features/Teachers/Models/TeacherAccount.cs)، [TeacherMapping.cs](backend/src/QuranCircles.BS/Features/Teachers/TeacherMapping.cs)، [TeacherDetails.cs](backend/src/QuranCircles.BS/Features/Teachers/TeacherDetails.cs)، [MosqueDetails.cs](backend/src/QuranCircles.BS/Features/Mosques/MosqueDetails.cs) | عالية | راجع أن المرجع الخاص داخلي فقط، وأن الواجهة تتلقى مؤشراً منطقياً دون المسار. | سطر بسطر مع موضع الاستدعاء |
| 30 | [images-integration.ps1](backend/verification/images-integration.ps1) | عالية | تحقق من عزل قاعدة الاختبار، فشل المعاملة، عدم حذف القديم، ومنع تعديل صورة الحساب المشترك. | سطر بسطر مع موضع الاستدعاء |
| 31 | [administration.spec.ts](frontend/admin/tests/administration.spec.ts)، [teachers.spec.ts](frontend/admin/tests/teachers.spec.ts) | متوسطة | اختبارات التعديل والنسخة والتراجع والنطاق والفشل الجزئي. | الفروقات مع تتبّع المسار |
| 32 | [05_Implementation_Roadmap_AR.md](Quran_Project_Docs/05_Implementation_Roadmap_AR.md)، [08_REST_API_AR.md](Quran_Project_Docs/08_REST_API_AR.md)، [M08_1_REVIEW.md](M08_1_REVIEW.md) | منخفضة | المرحلة المنفذة والعقود ونتائج الاختبارات وحدود التجربة. | الفروقات فقط |

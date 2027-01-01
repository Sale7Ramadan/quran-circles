# مراجعة دفعات Flutter من F-02 إلى F-04

ابدأ من app.dart ثم study_home.dart وscope.dart. تتبّع فتح طالب واحد في records_repository.dart ثم الحفظ في editor_model.dart. اقرأ بعد ذلك تغييرات التواصل في الخادم، ثم الحضور والإشعارات والصوت. راجع الملفات المحمية حسب الجدول. يمكن فتح كل ملف من اسمه.

## ما تحقق

- [x] بناء API دون تحذيرات أو أخطاء، وتحليل Flutter بلا ملاحظات، ونجاح 30 اختباراً وبناء حزمة Flutter في وضع Debug.
- [x] ربط فعلي عبر HTTPS بقاعدة PostgreSQL مؤقتة. جرى اختبار إنشاء وتعديل وحذف الأنواع التعليمية الأربعة، ورفض نسخة قديمة، وتسجيل حضور طالب واحد وتصحيحه، وتقارير الحلقة والطالب، وقراءة الأبناء والإشعارات وإخفاء المسودة. اختُبر رفض صلاحية الطالب للأرقام والقائمة الفارغة عند طلب جامع مختلف.
- [x] 20 تحققاً في فحص عقد API. 39 تحققاً و131 طلب HTTPS في فحص المكتبة والوسائط، ومنها Range وعدم كشف وسائط المسودة.
- [x] صور محلية بواسطة Flutter Widget للاستخدام العربي، من بينها الهاتف الصغير وشاشة التقرير اللوحية، والتحقق من تأكيد ترك تغييرات الحضور. بيانات الصور تجريبية.
- [ ] تعذّر بناء APK إذ لم يتمكن Gradle من تنزيل إضافة Android 9.0.1 من مستودع Google. الحزمة المفحوصة لا تصلح للتثبيت على الهاتف.
- [ ] لم يُفتح محاكي أو متصفح أو واتساب. لم يُشغّل صوت ولم يُرسل إشعار Firebase حقيقي. بقي التحقق من الجهاز والتخزين الآمن وتشغيل MP3 والإشعارات عند الإغلاق وفي الخلفية وفتح التطبيق الخارجي. راجع [دليل التشغيل](frontend/mobile/README.md).

## تمرين للمراجعة

أعد كتابة هذا الشرط من board.dart ثم تخيّل صفاً جديداً لم يُختر له حضور، وصفاً قديماً تغيرت ملاحظته فقط. أيّهما يصل للخادم؟

```dart
bool get changed =>
    writable && status != null && (status != original || notes != originalNotes);
```

## الملفات والخطورة

اختُصر مسار التطبيق بحذف frontend/mobile ومسار الخادم بحذف backend/src في عمود الاسم.

| الملف | الخطورة | الوظيفة ونقطة التركيز | القراءة |
|---|---|---|---|
| [`lib/app.dart`](frontend/mobile/lib/app.dart) | عالية | اختيار شاشة البداية وحجب بيانات التعليم عن الإدارة والزائر | سطر سطر |
| [`lib/features/study/views/study_home.dart`](frontend/mobile/lib/features/study/views/study_home.dart) | عالية | فصل الشاشات حسب الدور ومنع الكتابة من التعيينات السابقة | سطر سطر |
| [`lib/features/study/models/scope.dart`](frontend/mobile/lib/features/study/models/scope.dart) | عالية | مسار كل دور وإغلاق الكتابة والتحقق من رابط واتساب | سطر سطر |
| [`lib/core/network/session_api.dart`](frontend/mobile/lib/core/network/session_api.dart) | عالية | تمرير الهوية وفصل إعادة محاولة القراءة عن عمليات الكتابة | سطر سطر |
| [`QuranCircles.Data/Features/Education/StudentEducationRepository.cs`](backend/src/QuranCircles.Data/Features/Education/StudentEducationRepository.cs) | عالية | ربط عضوية الطالب والتسجيل والتعيين والولي والإدارة الحالية في استعلام واحد | سطر سطر |
| [`QuranCircles.BS/Features/Education/StudentEducationService.cs`](backend/src/QuranCircles.BS/Features/Education/StudentEducationService.cs) | عالية | استخراج الدور من الجلسة وتصفية الأرقام | سطر سطر |
| [`QuranCircles.Api/Features/Education/StudentEducationController.cs`](backend/src/QuranCircles.Api/Features/Education/StudentEducationController.cs) | عالية | تقييد مسار التواصل بدوري المعلم والولي ومنع التخزين المؤقت | سطر سطر |
| [`lib/features/records/models/record.dart`](frontend/mobile/lib/features/records/models/record.dart) | عالية | فحص التعيين والتسجيل للأسطر القابلة للتعديل وحدود درجات الأسئلة | سطر سطر |
| [`lib/features/records/repositories/records_repository.dart`](frontend/mobile/lib/features/records/repositories/records_repository.dart) | عالية | منع تعديل السجلات المغلقة والحسابات القارئة وتمرير النسخة | سطر سطر |
| [`lib/features/records/viewmodels/editor_model.dart`](frontend/mobile/lib/features/records/viewmodels/editor_model.dart) | عالية | التحقق من الصفحات والأسئلة والتاريخ وعدم إعادة حفظ نتيجة مجهولة | سطر سطر |
| [`lib/features/attendance/models/board.dart`](frontend/mobile/lib/features/attendance/models/board.dart) | عالية | عدم اعتبار الطالب غير المسجل غائباً وإرسال الفروق والنسخة فقط | سطر سطر |
| [`lib/features/attendance/viewmodels/attendance_model.dart`](frontend/mobile/lib/features/attendance/viewmodels/attendance_model.dart) | عالية | منع الحفظ المكرر والتعامل مع تضارب النسخة وضياع الرد | سطر سطر |
| [`lib/features/inbox/viewmodels/inbox_model.dart`](frontend/mobile/lib/features/inbox/viewmodels/inbox_model.dart) | عالية | الاشتراكات والعدّاد وإبطال ردود جلسة قديمة | سطر سطر |
| [`lib/features/inbox/views/inbox_screen.dart`](frontend/mobile/lib/features/inbox/views/inbox_screen.dart) | عالية | فحص جلسة الولي قبل فتح الإشعار وتأخير تعليمه كمقروء | سطر سطر |
| [`lib/features/library/viewmodels/audio_model.dart`](frontend/mobile/lib/features/library/viewmodels/audio_model.dart) | متوسطة | مشغل واحد وإيقافه وتحريره والأخطاء والتنقل في الزمن | الفروقات |
| [`verification/learning_checks.dart`](frontend/mobile/verification/learning_checks.dart) | عالية | إجراءات إنشاء وتعديل وحذف مقصورة على حسابات الفحص المؤقتة | سطر سطر |
| [`QuranCircles.Data/Features/Education/IStudentEducationRepository.cs`](backend/src/QuranCircles.Data/Features/Education/IStudentEducationRepository.cs) | عالية | تمرير هوية القارئ والجامع والطالب معاً | سطر سطر |
| [`backend/verification/api-v1.md`](backend/verification/api-v1.md) | منخفضة | مطابقة المسار الجديد لفهرس OpenAPI | الفروقات |
| [`backend/verification/attendance-integration.ps1`](backend/verification/attendance-integration.ps1) | متوسطة | إنشاء درس منشور ومسودة وأرقام تجريبية في القاعدة المؤقتة | الفروقات |
| [`lib/core/network/api_client.dart`](frontend/mobile/lib/core/network/api_client.dart) | عالية | معاملات الاستعلام والصور ومسار الصوت وترويسات الاتصال | سطر سطر |
| [`lib/features/devices/services/messaging_service.dart`](frontend/mobile/lib/features/devices/services/messaging_service.dart) | عالية | تهيئة Firebase وتمرير معرّف الإشعار فقط | سطر سطر |
| [`lib/features/library/models/category.dart`](frontend/mobile/lib/features/library/models/category.dart) | منخفضة | توفر صورة التصنيف | الفروقات |
| [`lib/features/library/repositories/library_repository.dart`](frontend/mobile/lib/features/library/repositories/library_repository.dart) | متوسطة | تحويل الدرس وأقسامه وتجميع مرفقاته | الفروقات |
| [`lib/features/library/services/library_api.dart`](frontend/mobile/lib/features/library/services/library_api.dart) | متوسطة | الوصول العام للقراءة والبحث والملفات دون Bearer | الفروقات |
| [`lib/features/library/views/categories_screen.dart`](frontend/mobile/lib/features/library/views/categories_screen.dart) | منخفضة | فتح التصنيف والبحث العام | الفروقات |
| [`pubspec.lock`](frontend/mobile/pubspec.lock) | متوسطة | مراجعة مصادر الحزم وإصداراتها دون قراءة كل سطر مولّد | الفروقات |
| [`pubspec.yaml`](frontend/mobile/pubspec.yaml) | متوسطة | حزم الصوت والروابط الخارجية | الفروقات |
| [`test/screens_test.dart`](frontend/mobile/test/screens_test.dart) | متوسطة | تجهيز الأدوار والصور داخل Flutter دون نوافذ خارجية | الفروقات |
| [`verification/live_contract.dart`](frontend/mobile/verification/live_contract.dart) | متوسطة | حسابات مؤقتة وفحص إخفاء المسودات | الفروقات |
| [`QuranCircles.BS/Features/Education/StudentContact.cs`](backend/src/QuranCircles.BS/Features/Education/StudentContact.cs) | عالية | اقتصار استجابة التواصل على الدور والرقم | سطر سطر |
| [`QuranCircles.Data/Features/Education/Models/ContactNumber.cs`](backend/src/QuranCircles.Data/Features/Education/Models/ContactNumber.cs) | عالية | عدم إعادة كائن حساب أو بيانات إضافية | سطر سطر |
| [`lib/features/attendance/repositories/attendance_repository.dart`](frontend/mobile/lib/features/attendance/repositories/attendance_repository.dart) | عالية | حذف سجل محدد وحفظ التغييرات المحددة | سطر سطر |
| [`lib/features/attendance/services/attendance_api.dart`](frontend/mobile/lib/features/attendance/services/attendance_api.dart) | عالية | نطاق الحلقة والتاريخ ونسخة الحذف | سطر سطر |
| [`lib/features/attendance/views/attendance_screen.dart`](frontend/mobile/lib/features/attendance/views/attendance_screen.dart) | متوسطة | تأكيد ترك التغييرات والملاحظات وحذف تسجيل واحد | الفروقات |
| [`lib/features/inbox/models/inbox_item.dart`](frontend/mobile/lib/features/inbox/models/inbox_item.dart) | عالية | عدم قبول رابط أو معرّف غير صالح من الإشعار | سطر سطر |
| [`lib/features/inbox/repositories/inbox_repository.dart`](frontend/mobile/lib/features/inbox/repositories/inbox_repository.dart) | متوسطة | القراءة من الخادم وتحديث الحالة | الفروقات |
| [`lib/features/inbox/services/inbox_api.dart`](frontend/mobile/lib/features/inbox/services/inbox_api.dart) | عالية | التمييز بين قراءة إشعار واحد وتعليم الكل كمقروء | سطر سطر |
| [`lib/features/library/models/lesson.dart`](frontend/mobile/lib/features/library/models/lesson.dart) | منخفضة | تحويل الأقسام والصور والصوت | الفروقات |
| [`lib/features/library/viewmodels/lessons_model.dart`](frontend/mobile/lib/features/library/viewmodels/lessons_model.dart) | متوسطة | تأخير البحث وترقيم النتائج | الفروقات |
| [`lib/features/library/views/lessons_screen.dart`](frontend/mobile/lib/features/library/views/lessons_screen.dart) | متوسطة | عرض الصور عند الحاجة وعناصر التحكم بالصوت | الفروقات |
| [`lib/features/records/services/records_api.dart`](frontend/mobile/lib/features/records/services/records_api.dart) | عالية | اختيار مسار الدور وPUT للاختبار وPATCH لبقية السجلات | سطر سطر |
| [`lib/features/records/views/editor_screen.dart`](frontend/mobile/lib/features/records/views/editor_screen.dart) | متوسطة | إدخال النطاق والأسئلة والموعد وتأكيد الحذف | الفروقات |
| [`lib/features/records/views/records_screen.dart`](frontend/mobile/lib/features/records/views/records_screen.dart) | متوسطة | تفاصيل السجل وإعادة تحميل القائمة والملخص بعد التعديل | الفروقات |
| [`lib/features/reports/models/report.dart`](frontend/mobile/lib/features/reports/models/report.dart) | متوسطة | ربط أعمدة التقرير وخلاياه ومعرّفات الصفوف | الفروقات |
| [`lib/features/reports/repositories/report_repository.dart`](frontend/mobile/lib/features/reports/repositories/report_repository.dart) | عالية | حصر التقرير في جامع وحلقة أو طالب محدد | سطر سطر |
| [`lib/features/reports/services/report_api.dart`](frontend/mobile/lib/features/reports/services/report_api.dart) | متوسطة | طلب تقرير مرقم من الخادم | الفروقات |
| [`lib/features/reports/viewmodels/report_model.dart`](frontend/mobile/lib/features/reports/viewmodels/report_model.dart) | متوسطة | الفترة وتفاصيل تاريخ الطالب وحالة الصفحة | الفروقات |
| [`lib/features/reports/views/report_screen.dart`](frontend/mobile/lib/features/reports/views/report_screen.dart) | متوسطة | عرض القيم كما أعادها الخادم والدخول إلى سجل للقراءة | الفروقات |
| [`lib/features/study/repositories/study_repository.dart`](frontend/mobile/lib/features/study/repositories/study_repository.dart) | عالية | فصل سجل الطالب عن الأبناء وقائمة المعلم | سطر سطر |
| [`lib/features/study/services/study_api.dart`](frontend/mobile/lib/features/study/services/study_api.dart) | عالية | الاستعلام عن الحلقات والأبناء والاتصالات في نطاق معلوم | سطر سطر |
| [`lib/features/study/viewmodels/roster_model.dart`](frontend/mobile/lib/features/study/viewmodels/roster_model.dart) | متوسطة | إلغاء تأخير البحث السابق والرجوع للصفحة الأولى | الفروقات |
| [`lib/features/study/views/student_screen.dart`](frontend/mobile/lib/features/study/views/student_screen.dart) | عالية | مشاركة عرض السجل دون خلط الأذونات وفتح واتساب بالضغط فقط | سطر سطر |
| [`lib/shared/dates.dart`](frontend/mobile/lib/shared/dates.dart) | متوسطة | التاريخ في دمشق والفصل عن اللحظات الزمنية | الفروقات |
| [`lib/shared/load_model.dart`](frontend/mobile/lib/shared/load_model.dart) | عالية | إلغاء القراءات القديمة وتجاهل النتائج المتأخرة | سطر سطر |
| [`lib/shared/widgets/learning.dart`](frontend/mobile/lib/shared/widgets/learning.dart) | منخفضة | عناصر العرض الموحدة والترقيم ورسائل الخطأ والفراغ | الفروقات |
| [`lib/shared/widgets/screen_scope.dart`](frontend/mobile/lib/shared/widgets/screen_scope.dart) | متوسطة | ربط حالة الشاشة بعمرها والتخلص منها عند الخروج | الفروقات |
| [`test/learning_test.dart`](frontend/mobile/test/learning_test.dart) | متوسطة | اختبارات التداخل والصلاحيات والتزامن والروابط | الفروقات |
| [`test/support/learning_scenarios.dart`](frontend/mobile/test/support/learning_scenarios.dart) | متوسطة | تجربة التنقل والحضور الجزئي والقراءة والإشعارات من داخل Flutter | الفروقات |
| [`Quran_Project_Docs/05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | حالة الدفعات وما ينتظر التحقق | الفروقات |
| [`Quran_Project_Docs/08_REST_API_AR.md`](Quran_Project_Docs/08_REST_API_AR.md) | عالية | عقد التواصل وشروط نطاق الهاتف | سطر سطر |
| [`Quran_Project_Docs/13_Flutter_Architecture_AR.md`](Quran_Project_Docs/13_Flutter_Architecture_AR.md) | متوسطة | مطابقة التقسيم لتطبيق Flutter | الفروقات |
| [`README.md`](frontend/mobile/README.md) | منخفضة | تشغيل التطبيق ومسار تجربة كل دور | الفروقات |
| [`F02_F04_REVIEW.md`](F02_F04_REVIEW.md) | منخفضة | ترتيب المراجعة وحدود الفحص | الفروقات |

# مراجعة F-01

ابدأ بربط التطبيق في app.dart ثم اقرأ AuthViewModel وتتبّع استدعاء login إلى AuthRepository ثم AuthApi وApiClient. ارجع بعدها إلى DeviceRepository ثم اختبارات auth_test.dart. كل مسار في الجدول يفتح الملف المعني. حُذف بادئ المسار frontend/mobile من أسماء ملفات التطبيق للاختصار.

## نتيجة الفحص

- [x] تحليل Flutter بلا ملاحظات، ونجاح 15 اختباراً وبناء Flutter debug bundle.
- [x] صور Widget عربية للفهرس والدخول بعروض 320 و390 و800، وللحساب والجلسات وكلمة المرور بعرض 390. جرى تعديل ارتفاع الشعار للشاشات القصيرة. اختبار إضافي للفهرس الفارغ بتكبير 1.6.
- [x] تشغيل HTTPS فعلي على API وPostgreSQL مؤقتين. فهرس عام، دخول المعلم والطالب وولي الأمر، تجديد واستعادة الجلسة وقراءة الجلسات وإنهاء الجلسات الأخرى والخروج، وتسجيل وإلغاء FID تجريبي لولي الأمر. لا تغيير على قاعدة التطوير أو عقد الخادم.
- [ ] تعذّر إنشاء APK لأن Google Maven أعاد 404 لطلب إضافة Android 9.0.1. يلزم إعادة بناء Android وتشغيله. لم تُختبر واجهة نظام الأذونات أو التخزين على الجهاز أو تسليم إشعار Firebase فعلي. لم تتوفر إعدادات تطبيق Firebase. [التشغيل وإعادة الفحص](frontend/mobile/README.md).

## الملفات حسب أولوية القراءة

| الملف | الخطورة | الوظيفة وما تراجعه | القراءة |
|---|---|---|---|
| [`lib/app.dart`](frontend/mobile/lib/app.dart) | عالية | ربط حقن التبعيات وحراسة المسارات وتغيّر الدور | سطر سطر |
| [`lib/features/auth/viewmodels/auth_view_model.dart`](frontend/mobile/lib/features/auth/viewmodels/auth_view_model.dart) | عالية | الاستعادة والعودة من الخلفية وتبديل الحساب ومؤقت المحاولات | سطر سطر |
| [`lib/features/auth/repositories/auth_repository.dart`](frontend/mobile/lib/features/auth/repositories/auth_repository.dart) | عالية | تدوير واحد، منع إعادة طلب الكتابة ونبذ الرد المتأخر | سطر سطر |
| [`lib/features/auth/services/auth_api.dart`](frontend/mobile/lib/features/auth/services/auth_api.dart) | عالية | محتوى طلبات الدخول والتجديد والخروج وعدم تسريب الرموز | سطر سطر |
| [`lib/core/network/api_client.dart`](frontend/mobile/lib/core/network/api_client.dart) | عالية | حدود HTTPS وترويسات Android ورفض التحويل ورسائل الخطأ | سطر سطر |
| [`lib/core/storage/session_store.dart`](frontend/mobile/lib/core/storage/session_store.dart) | عالية | تخزين رمز التجديد وحده وحذفه | سطر سطر |
| [`lib/features/auth/models/account.dart`](frontend/mobile/lib/features/auth/models/account.dart) | عالية | تفسير دور الخادم ورفض دور غير معروف وفحص الرموز | سطر سطر |
| [`lib/features/devices/repositories/device_repository.dart`](frontend/mobile/lib/features/devices/repositories/device_repository.dart) | عالية | توقيف الاشتراك القديم وفحص هوية الجلسة قبل مزامنة FID | سطر سطر |
| [`lib/features/devices/services/device_api.dart`](frontend/mobile/lib/features/devices/services/device_api.dart) | عالية | ربط وحذف معرّف الجهاز بالجلسة الحالية | سطر سطر |
| [`lib/features/devices/services/messaging_service.dart`](frontend/mobile/lib/features/devices/services/messaging_service.dart) | عالية | خيارات تطبيق Firebase وحالة الإذن واشتراك التسجيل | سطر سطر |
| [`lib/features/account/repositories/account_repository.dart`](frontend/mobile/lib/features/account/repositories/account_repository.dart) | عالية | تمرير القراءة القابلة للتكرار وفصل عمليات إلغاء الجلسات | سطر سطر |
| [`lib/features/account/services/account_api.dart`](frontend/mobile/lib/features/account/services/account_api.dart) | عالية | مسارات إنهاء جلسة أو باقي الجلسات وتغيير كلمة المرور | سطر سطر |
| [`lib/features/account/viewmodels/password_view_model.dart`](frontend/mobile/lib/features/account/viewmodels/password_view_model.dart) | عالية | مطابقة التأكيد والخروج بعد نجاح الخادم فقط | سطر سطر |
| [`lib/features/account/viewmodels/sessions_view_model.dart`](frontend/mobile/lib/features/account/viewmodels/sessions_view_model.dart) | متوسطة | منع التكرار وتحديث القائمة بعد الإلغاء | الفروقات |
| [`lib/shared/list_view_model.dart`](frontend/mobile/lib/shared/list_view_model.dart) | متوسطة | إلغاء القراءة السابقة ورفض النتيجة بعد إغلاق الشاشة | الفروقات |
| [`test/auth_test.dart`](frontend/mobile/test/auth_test.dart) | متوسطة | حالات التزامن ونتيجة التجديد المجهولة وإيقاف تسجيل الجهاز | الفروقات |
| [`verification/live_contract.dart`](frontend/mobile/verification/live_contract.dart) | متوسطة | تشغيله على خادم localhost المؤقت وإلغاء جلسات الاختبار فقط | الفروقات |
| [`backend/verification/attendance-integration.ps1`](backend/verification/attendance-integration.ps1) | متوسطة | اختيار MobileOnly وعزل PostgreSQL واسترجاع متغيرات البيئة | الفروقات |
| [`AGENTS.md`](AGENTS.md) | متوسطة | تثبيت قاعدة تنظيم Flutter قبل إضافة ميزة | الفروقات |
| [`Quran_Project_Docs/05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | تأشير M-10 وحدود ما تحقق في F-01 | الفروقات |
| [`Quran_Project_Docs/13_Flutter_Architecture_AR.md`](Quran_Project_Docs/13_Flutter_Architecture_AR.md) | متوسطة | توزيع المسؤوليات واختلاف نتيجة القراءة عن الكتابة | الفروقات |
| [`Quran_Project_Docs/WORKING_GUIDELINES.md`](Quran_Project_Docs/WORKING_GUIDELINES.md) | متوسطة | قواعد إعادة الاستخدام والأداء والفحص | الفروقات |
| [`.gitignore`](frontend/mobile/.gitignore) | متوسطة | استبعاد الشهادات وإعدادات Firebase المحلية | الفروقات |
| [`.metadata`](frontend/mobile/.metadata) | منخفضة | بيانات نسخة القالب والترقية | الفروقات |
| [`README.md`](frontend/mobile/README.md) | متوسطة | تعليمات شهادة التطوير وحدود استخدام الفحص المعزول | الفروقات |
| [`analysis_options.yaml`](frontend/mobile/analysis_options.yaml) | منخفضة | قواعد التحليل الساكن | الفروقات |
| [`android/.gitignore`](frontend/mobile/android/.gitignore) | متوسطة | استبعاد ملفات التوقيع والمسارات المحلية | الفروقات |
| [`android/app/build.gradle.kts`](frontend/mobile/android/app/build.gradle.kts) | متوسطة | هوية Android والحد الأدنى والتوقيع | الفروقات |
| [`android/app/src/debug/AndroidManifest.xml`](frontend/mobile/android/app/src/debug/AndroidManifest.xml) | منخفضة | صلاحية الإنترنت في Debug | الفروقات |
| [`android/app/src/main/AndroidManifest.xml`](frontend/mobile/android/app/src/main/AndroidManifest.xml) | عالية | منع النسخ الاحتياطي والاتصال المكشوف، وبدء تسجيل FCM بإذن | سطر سطر |
| [`android/app/src/main/kotlin/org/qurancircles/quran_circles/MainActivity.kt`](frontend/mobile/android/app/src/main/kotlin/org/qurancircles/quran_circles/MainActivity.kt) | منخفضة | تطابق الحزمة ونقطة دخول Android | الفروقات |
| [`android/app/src/main/res/drawable-v21/launch_background.xml`](frontend/mobile/android/app/src/main/res/drawable-v21/launch_background.xml) | منخفضة | شكل بدء التشغيل | الفروقات |
| [`android/app/src/main/res/drawable/book.xml`](frontend/mobile/android/app/src/main/res/drawable/book.xml) | منخفضة | أيقونة المصحف | الفروقات |
| [`android/app/src/main/res/drawable/launch_background.xml`](frontend/mobile/android/app/src/main/res/drawable/launch_background.xml) | منخفضة | خلفية بدء التشغيل | الفروقات |
| [`android/app/src/main/res/values-night/styles.xml`](frontend/mobile/android/app/src/main/res/values-night/styles.xml) | منخفضة | سمة الإقلاع الليلية | الفروقات |
| [`android/app/src/main/res/values/styles.xml`](frontend/mobile/android/app/src/main/res/values/styles.xml) | منخفضة | سمة الإقلاع الافتراضية | الفروقات |
| [`android/app/src/profile/AndroidManifest.xml`](frontend/mobile/android/app/src/profile/AndroidManifest.xml) | منخفضة | صلاحية الإنترنت عند قياس الأداء | الفروقات |
| [`android/build.gradle.kts`](frontend/mobile/android/build.gradle.kts) | متوسطة | مستودعات الحزم ومجلدات البناء | الفروقات |
| [`android/gradle.properties`](frontend/mobile/android/gradle.properties) | متوسطة | حدود موارد Gradle وإعداد Kotlin | الفروقات |
| [`android/gradle/wrapper/gradle-wrapper.properties`](frontend/mobile/android/gradle/wrapper/gradle-wrapper.properties) | متوسطة | مصدر توزيعة Gradle وإصدارها | الفروقات |
| [`android/settings.gradle.kts`](frontend/mobile/android/settings.gradle.kts) | متوسطة | إضافات Android وKotlin وقارئ مسار Flutter | الفروقات |
| [`assets/fonts/IBMPlexSansArabic-Regular.ttf`](frontend/mobile/assets/fonts/IBMPlexSansArabic-Regular.ttf) | منخفضة | الخط العربي العادي داخل الحزمة | الفروقات |
| [`assets/fonts/IBMPlexSansArabic-SemiBold.ttf`](frontend/mobile/assets/fonts/IBMPlexSansArabic-SemiBold.ttf) | منخفضة | وزن العناوين داخل الحزمة | الفروقات |
| [`assets/fonts/OFL.txt`](frontend/mobile/assets/fonts/OFL.txt) | منخفضة | ترخيص الخط وتضمين نصه | الفروقات |
| [`lib/features/account/models/session.dart`](frontend/mobile/lib/features/account/models/session.dart) | متوسطة | تمييز الجهاز الحالي ووقت آخر استعمال | الفروقات |
| [`lib/features/account/views/account_screen.dart`](frontend/mobile/lib/features/account/views/account_screen.dart) | متوسطة | ما يراه كل دور وتأكيد الخروج | الفروقات |
| [`lib/features/account/views/password_screen.dart`](frontend/mobile/lib/features/account/views/password_screen.dart) | متوسطة | إخفاء الحقول والتحقق ومنع الرجوع أثناء الإرسال | الفروقات |
| [`lib/features/account/views/sessions_screen.dart`](frontend/mobile/lib/features/account/views/sessions_screen.dart) | متوسطة | إخفاء إلغاء الجلسة الحالية وتمييز الخروج من الأجهزة الأخرى | الفروقات |
| [`lib/features/auth/views/login_screen.dart`](frontend/mobile/lib/features/auth/views/login_screen.dart) | متوسطة | التحقق والإرسال مرة واحدة ومسح كلمة المرور وتصفح الضيف | الفروقات |
| [`lib/features/auth/views/widgets/book_mark.dart`](frontend/mobile/lib/features/auth/views/widgets/book_mark.dart) | منخفضة | رسم العلامة دون صورة خارجية | الفروقات |
| [`lib/features/library/models/category.dart`](frontend/mobile/lib/features/library/models/category.dart) | منخفضة | الحقول العلنية والوصف الاختياري | الفروقات |
| [`lib/features/library/repositories/library_repository.dart`](frontend/mobile/lib/features/library/repositories/library_repository.dart) | متوسطة | تحويل استجابة التصنيفات فقط | الفروقات |
| [`lib/features/library/services/library_api.dart`](frontend/mobile/lib/features/library/services/library_api.dart) | متوسطة | قراءة عامة بلا رمز مستخدم | الفروقات |
| [`lib/features/library/viewmodels/categories_view_model.dart`](frontend/mobile/lib/features/library/viewmodels/categories_view_model.dart) | متوسطة | بدء الطلب عند الدخول وإلغاؤه عند المغادرة | الفروقات |
| [`lib/features/library/views/categories_screen.dart`](frontend/mobile/lib/features/library/views/categories_screen.dart) | منخفضة | فهرس كسول والفراغ والخطأ وإعادة المحاولة | الفروقات |
| [`lib/main.dart`](frontend/mobile/lib/main.dart) | متوسطة | تهيئة التطبيق وتفادي تشغيل عنوان غير آمن وتسجيل رخصة الخط | الفروقات |
| [`lib/shared/theme/app_theme.dart`](frontend/mobile/lib/shared/theme/app_theme.dart) | منخفضة | تباين الألوان والخط وحالة التركيز | الفروقات |
| [`lib/shared/widgets/common.dart`](frontend/mobile/lib/shared/widgets/common.dart) | متوسطة | إخفاء كلمة المرور والزر المشغول ورسائل التأكيد | الفروقات |
| [`pubspec.lock`](frontend/mobile/pubspec.lock) | متوسطة | مراجعة مصادر الحزم وإصداراتها وفروقات القفل دون قراءة آلية | الفروقات |
| [`pubspec.yaml`](frontend/mobile/pubspec.yaml) | متوسطة | الحزم المستخدمة وملفات الخط وإصدارات SDK | الفروقات |
| [`test/screens_test.dart`](frontend/mobile/test/screens_test.dart) | متوسطة | تغطية التنقل العربي والتكبير والإلغاء وتغيير كلمة المرور | الفروقات |
| [`test/support/memory_store.dart`](frontend/mobile/test/support/memory_store.dart) | منخفضة | بديل للتخزين في الاختبارات فقط | الفروقات |
| [F01_REVIEW.md](F01_REVIEW.md) | منخفضة | نطاق الفحص وما تبقّى قبل اعتماد التشغيل | الفروقات |

## تدريب صغير

أعد كتابة سطر إلغاء الطلب السابق داخل load في list_view_model.dart. تتبّع بعدها شرط فحص isCancelled. إذا تأخرت استجابة الطلب الأول حتى بعد وصول الثاني، يمنع الشرط استبدال البيانات الجديدة بنتيجة قديمة.

```dart
_request?.cancel();
final request = _request = CancelToken();
```

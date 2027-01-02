# Flutter Architecture — تصميم تطبيق الهاتف

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

**حالة التصميم الأولي قبل التنفيذ:** FLT-01..04 مكتملة تصميمياً بتاريخ 2026-12-15 بتفويض صريح من صاحب المشروع لاختيار جميع خطوات Flutter بأبسط أسلوب قريب من Angular دون اعتماد منفصل لكل خطوة. لم يبدأ التنفيذ أو الاختبار. تبقى قرارات SRS/Auth/Authorization/API/Notifications/Files سارية؛ لا تغيير DB أو ERD أو API. الإصدارات النهائية تُختار عند التنفيذ بعد تحقق التوافق.

## حالة التنفيذ في F-02 حتى F-04

يبدأ المعلم بحلقاته، وولي الأمر بأبنائه، والطالب بسجلّه. تستعمل ميزات study وrecords وattendance وreports وinbox وlibrary نماذج عرض عند فتح الشاشة. تجمع SessionApi القراءات المحمية وتفصلها عن عمليات الكتابة. يمرّر التطبيق عميل المكتبة العام دون بيانات الجلسة. يفتح الزائر الفهرس ثم الدروس والأقسام والوسائط. تنتهي حياة مشغّل الصوت عند مغادرة الدرس. طلبات التواصل تحتاج علاقة حالية وقراراً من المستخدم لفتح واتساب.

يطلب التطبيق شعار الجامع في شاشة الحلقات والأبناء وسجل الطالب عندما يكون الجامع معروفاً في السياق الحالي. تُقرأ الصورة عبر طلب مصادق بلا تخزين دائم. يظهر الرمز الافتراضي إذا غاب الشعار أو تعذّر عرضه، أو لم تكن شاشة الدخول مرتبطة بجامع.

في شاشة حضور المعلّم، يبدأ الطالب بلا تسجيل على «حاضر» عندما يسمح الموعد وصف الطالب بالكتابة. تبقى الحالات المسجّلة كما حُفظت. بعد الحفظ يستطيع المعلّم العودة إلى قائمة طلاب الحلقة. تظهر أوقات الإشعارات بنظام 12 ساعة، وتُفتح لوحة الإدارة من الموقع.

راجع [نتيجة الفحص وحدود Android](../F02_F04_REVIEW.md) قبل اعتماد التشغيل. الأقسام التالية توثّق الدفعة التأسيسية والتصميم الأصلي.

## حالة التنفيذ في F-01

توجد النسخة الفعلية في [frontend/mobile](../frontend/mobile/README.md). يركّب app.dart التوجيه والحقن، ويضبط core/network الاتصال الآمن، ويقتصر core/storage على رمز التجديد. يغلّف AuthRepository الطلب المحمي لتحديد قابلية إعادة القراءة صراحةً، ويعالج ApiClient أخطاء Dio المشتركة. يحتفظ AuthViewModel بحالة العرض. تُنشأ حالة الجلسات وتغيير كلمة المرور وفهرس المكتبة عند فتحها. تقتصر تجربة الزائر في هذه الدفعة على التصنيفات المنشورة المعادة من الخادم. تفتح واجهات الأدوار التعليمية لاحقاً. مخطط المجلدات أدناه استرشادي للدفعات التالية.

يُزال رمز التجديد المحفوظ قبل إرساله لتفادي استخدامه مرتين بعد توقف التطبيق. إذا ثبت عدم إرسال الطلب أو أعاد الخادم 429 يُعاد حفظ الرمز ويُتاح تكرار المحاولة. عند ضياع رد التجديد مع احتمال تدوير الرمز يلزم تسجيل الدخول مجدداً. أخطاء قراءة البيانات العادية لا تمسح الجلسة.

## FLT-01 — Project Structure & Technologies

- تطبيق واحد Android أولاً (iOS لاحقاً عند الحاجة)، Material 3، العربية وRTL عبر إعدادات Flutter المحلية، خط عربي محلي، واجهات حسب Teacher/Guardian/Student/Guest؛ الإدارة في Angular. المكتبة المنشورة متاحة لكل الأدوار وللزائر، ولا حساب للزائر. لا توسيع لصلاحيات المعلم أو ولي الأمر أو الطالب، والتقارير للمعلم ضمن نطاقه.
- Flutter/Dart null safety، Provider للحقن والحالة، ChangeNotifier للـ ViewModels، go_router للتنقل، Dio للـ HTTP والـ interceptors والإلغاء والمهلات، flutter_secure_storage للـ refresh، firebase_core وfirebase_messaging للإشعارات، just_audio لتشغيل MP3، url_launcher لفتح روابط WhatsApp المعتمدة خارج التطبيق. لا إضافة مكتبة إلا عند تنفيذ الميزة التي تحتاجها؛ لا BLoC/Riverpod أو GetX أو Clean Architecture كاملة، أو خدمات خارجية جديدة.
- قرار F-01 المعتمد بعد التصميم الأولي هو Feature-First + MVVM + Repository. تتولى Screen وWidgets العرض والتفاعل، وViewModel حالة العرض، وRepository تنسيق البيانات والتحويل والتخزين عند الحاجة، وAPI Service الاتصال بعقد الخادم. تبقى Models مستقلة عن العرض. يضم core عميل API والتخزين المشترك وتبقى المصادقة ضمن features/auth. الباك إند مرجع الصلاحيات وقواعد العمل. لا نفرض UseCase أو طبقة Domain لكل عملية.
- Online-first؛ لا Offline Sync/SQLite أو تخزين دائم للبيانات التعليمية والشخصية، ولا مزامنة خلفية مستقلة. الإعدادات المحلية غير الحساسة فقط عند الحاجة. لا إنشاء مجلدات فارغة مسبقاً.

```text
lib/
  core/
    api/        # Dio client, interceptors, ProblemDetails
    auth/       # AuthService, session state
    storage/    # Secure refresh storage
    routing/    # go_router, redirects
    config/     # API base URL per deployment/environment
  shared/
    widgets/
    theme/
    models/     # genuinely shared DTOs only
  features/
    auth/
    home/
    circles/
    students/
    attendance/
    recitation/
    revision/
    homework/
    exams/
    children/
    notifications/
    library/
    reports/
    account/
  app.dart
  main.dart
```
مثال attendance ضمن الميزة نفسها هو views/attendance_screen.dart وviewmodels/attendance_view_model.dart وrepositories/attendance_repository.dart وservices/attendance_api.dart وmodels/attendance_models.dart. تبقى عناصرها الخاصة داخل views/widgets وتُرفع المكونات المتكررة فعلاً إلى shared/widgets مع السمات في shared/theme. تقسيم المجلدات وأسماء الصفوف مرجع قابل للضبط. لا تكرار صفحة لمجرد اختلاف الدور. لا تغيير قاعدة البيانات.

### الأداء وإعادة الاستخدام

أنشئ كل شاشة وحالتها عند الطلب. اجلب بيانات القسم عند فتحه، وألغِ قراءة النطاق السابق وارفض النتائج المتأخرة. استعمل القوائم الكسولة وترقيم الخادم عندما يدعمه المسار. حدد إعادة البناء بالعناصر المتأثرة، وحرر موارد الشاشة عند مغادرتها. راجع المكونات المشتركة قبل إضافة زر أو حقل أو جدول. افحص الأداء بقياس فعلي في السيناريوهات المهمة.

## FLT-02 — Authentication & Navigation

- AUTH-01..10 دون تغيير: Access Token في الذاكرة فقط (15 دقيقة)، Refresh Token في flutter_secure_storage (ليس SharedPreferences)، خمول 30 يوماً وحد مطلق 90 يوماً، rotation + replay وفق Backend. لا حفظ كلمة مرور أو token في URL أو logs، ولا تضمين أسرار الخادم/FCM أو مفاتيح اعتماد خاصة داخل التطبيق. HTTPS دون تجاوز التحقق من الشهادة. إعدادات base URL من بيئة البناء الموثوقة، وليس deep link أو مدخل غير موثوق. تعامل mobile body وفق عقد 06/08؛ فصل browser/native والتحقق من عدم تجاوز CSRF يبقى نقطة إلزامية قبل الإنتاج؛ platform claim/header وحده ليس إثباتاً.
- AuthService/ChangeNotifier بحالات initializing/authenticated/guest-or-signed-out/error. عند البداية استعادة refresh من secure storage وتجديد واحد ثم /auth/me لجلب الدور والنطاق الحي؛ شاشة تحميل حتى الحسم. عند انقطاع الشبكة لا نمسح الجلسة تلقائياً؛ رسالة وإعادة محاولة آمنة أو تصفح المكتبة العامة دون عرض البيانات الخاصة. لا timer للتجديد؛ refresh عند الحاجة/401 قابل للتجديد. عند العودة إلى foreground تحديث حالة الحساب والبيانات عند الحاجة عبر الطلبات المصادق عليها؛ لا polling.
- Single-flight داخل التطبيق: جميع الطلبات التي تحتاج refresh تشارك Future واحدة، ومعالجة الرمز الذي استُعمل في الطلب لتفادي refresh جديد بسبب 401 متأخر. لا Web Locks أو cookies أو تنسيق تبويبات في Android. endpoint refresh لا يدخل حلقة interceptor نفسها. بعد دوران الرمز يُحفظ الجديد بأمان قبل استكمال الطلبات؛ الفشل/انقطاع الاستجابة أو تعذر حفظ refresh الجديد يعالج دون إعادة refresh قديم بصورة عمياء وقد يلزم دخول جديد. رفض الاستجابات القديمة بعد تغيير الحساب/الجلسة؛ لا إعادة طلب قديم تحت هوية جديدة. retry الطلب مرة واحدة بعد refresh ناجح فقط إذا كان آمناً وفق API-14. 403 لا refresh؛ 429 احترام Retry-After؛ network error لا logout تلقائياً.
- go_router + redirects وفق حالة المصادقة والدور الحالي ونطاق /auth/me؛ لا اعتبار navigation حاجزاً أمنياً. Guest يرى المكتبة المنشورة وصفحة الدخول؛ Teacher: الحلقات/الطلاب/التعليم/التقارير، Guardian: الأبناء/السجلات/الإشعارات، Student: سجله؛ account والمكتبة للمخولين. مسار الواجهة مقترح عند التنفيذ، deep links لمعرف الإشعار فقط وتفويض API قبل العرض. لا قبول redirect URL عشوائي من push. إذا حاول دور إداري الدخول للتطبيق لا تعرض له واجهات تعليمية غير مخولة؛ توجهه للوحة الإدارة، دون تغيير صلاحيات Backend.
- Logout الحالي/الكل/الآخر وإلغاء الجلسات حسب العقود. عند الخروج المحلي وقف callback/طلبات التسجيل القديمة فوراً ومحاولة إلغاء الجلسة على Backend وفق العقد باستعمال بيانات الجلسة الحالية في الطلب فقط، ومسح refresh وaccess والحالة الخاصة والملفات المعروضة حتماً عند اكتمال الطلب أو تعذره، وإيقاف المشغل وإعادة الشاشة إلى الدخول/المكتبة. لا تسمح أثناء الخروج باستعادة الجلسة أو بدء طلبات محمية جديدة. إذا لم يتأكد الإلغاء بسبب الشبكة أخبر المستخدم، لا تستعيد الجلسة تلقائياً ولا تدّعي إلغاء الخادم. لا تخزن refresh القديم لأجل إعادة إلغاء مؤجلة. تغيير الحساب/الجامع/الحلقة أو الطفل يمسح حالة النطاق السابق ويتجاهل الطلبات المتأخرة. لا revoke لجلسات أخرى عند الخروج الحالي.

## FLT-03 — State Management, API & Forms

- Provider على مستوى التطبيق لـ AuthService وAPI client والإعدادات اللازمة، وViewModels scoped للميزات/الشاشات. لا Global Store ضخم. تغيير الحالة عبر ChangeNotifier مع حالات Loading/Success/Empty/Error/Saving؛ عرض مناسب عند تعذر الاتصال، إعادة محاولة القراءة يدوياً عند الملاءمة. لا الاحتفاظ بكل الطلاب أو السجلات طوال الجلسة.
- Dio client بإعداد base URL وtimeouts، Bearer فقط للـ API الموثوق والمحمي، لا token إلى مصدر خارجي أو redirect غير موثوق، معالجة مشتركة للمصادقة وProblemDetails في AuthRepository وApiClient، DTOs typed وتحويل JSON صريح. Feature API لكل ميزة، دون generic CRUD أو Base Service متضخم. لا auto-retry للكتابة بنتيجة مجهولة. إلغاء طلبات القراءة السابقة بـ CancelToken مع generation/session/scope check لتجاهل late responses؛ الإلغاء لا يضمن إلغاء عملية كتابة على الخادم.
- server-side pagination/filter/sort وفق 08 (30 افتراضياً و100 حداً أقصى حيث العقد يدعم الترقيم)، debounce مبدئياً 300ms، reset page عند تغير البحث أو الفلاتر. عرض قوائم Flutter lazy builder، لا تنزيل كامل لأجل البحث. لا polling أو cache معقد؛ refresh يدوي أو عند فتح الشاشة/العودة حسب الحاجة.
- Form وTextFormField وvalidators المدمجة، إدارة/dispose controllers وsubscriptions، تحقق required/length/format لتحسين UX، Backend هو المرجع. عدم افتراض غياب للطالب لم تسجل حالته؛ احترام حفظ الحضور الجزئي وقواعد السجل المفتوح وقواعد النطاق السابقة. منع النقر المكرر وتعطيل الحفظ أثناء الطلب؛ النجاح بعد تأكيد الخادم. عند 409 Version/xmin اعرض التعارض وأعد تحميل البيانات بعد موافقة المستخدم ومراجعة تعديلاته، دون حفظ أعمى. ProblemDetails وأخطاء حقول عربية، رسائل 401/403/404/413/415/429/503 بحسب العقود؛ لا Stack Trace أو أسرار. لا حاجة إلى form library إضافية.
- التواريخ: UTC للحظات الزمنية، تاريخ الجلسة المحلي حسب timezone الجامع، لا تحويل date-only إلى instant عشوائياً. تصدير التقرير للمعلم ضمن الصلاحية المعتمدة فقط؛ جلبه عند الطلب وفتح/مشاركة الملف الناتج بطريقة نظام التشغيل مع تنظيف النسخة المؤقتة الخاصة عند انتهاء استخدامها، دون أرشيف محلي أو صلاحيات وصول عامة إلى التخزين. تفاصيل آلية المشاركة وحفظ المستخدم للتقرير تُختبر عند التنفيذ.

## FLT-04 — Notifications, Media & Final Review

- الالتزام الكامل بـ NOT-01..07. firebase_messaging يدعم FID (وفق دليل الانتقال الرسمي SDK >=17.0.0؛ تثبيت الإصدار الفعلي المتوافق عند التنفيذ). configure FID mode، onRegistered/register() لا getToken()/onTokenRefresh. التسجيل للـ Guardian فقط عند أهلية الجلسة وإذن الإشعارات؛ لا عرقلة login عند الرفض/تعذر Firebase. يفضّل تعطيل auto-init للتسجيل حتى تحقق الأهلية، ومزامنة كل callback صالح عبر PUT /devices/current {fid} وفق NOT-05، وعدم تجاهل callback لأنه نفس FID فقط، واستعادة التسجيل عند بدء/عودة التطبيق إذا احتاج الأمر، دون polling. فشل المزامنة يعاد عند فرصة اتصال مناسبة لنفس الجلسة. عند سحب الإذن أو الخروج وقف التسجيل وتحديث Backend (DELETE /devices/current أو logout)، unregister() وتعطيل auto-init لمنع إعادة التسجيل التلقائية، مع حماية السباق مع دخول حساب جديد؛ لا تؤثر callback متأخرة على حساب آخر. فشل unregistration أو offline logout لا يضمن وقف Push السابق؛ generic payload وAPI authorization يبقيان حماية المحتوى. FID ليس مصادقة أو إثبات ملكية.
- Push عام Title/Body/NotificationId/Action فقط وفق 10، لا معلومات طالب. Foreground يجلب القائمة والعداد عند الحاجة دون local notification مكرر؛ Background/Terminated العرض العام بواسطة النظام حيث يدعم ذلك، Android Tag ثابت من NotificationId. عند الضغط استخدم onMessageOpenedApp/getInitialMessage بحسب الحالة مع التحقق من الجلسة والدور أولاً، ثم طلب GET /notifications/{id}؛ لا استدعاء read قبل نجاح فتح التفاصيل؛ PATCH /notifications/{id}/read وفق العقد. إن انتهى الارتباط/الإشعار أو تعذر الوصول، رسالة مناسبة والعودة للصندوق عند توفر الدور. API مصدر الحقيقة للعداد والقراءة المشتركة، لا زيادة عمياء للعداد ولا جدول dedup محلي أو acknowledgment أو ضمان ترتيب Push. لا تعديل polling/retry/TTL/retention الخاصة بالـ Backend.
- Media: عرض الصور المنشورة من endpoint الموارد؛ الصور الخاصة بطلب مصادق عليه في الذاكرة دون persistent cache أو token في الرابط، مسح/evict بيانات الصور عند تغيير الحساب أو النطاق. no-store وفق 11، لا thumbnail service. just_audio لتشغيل MP3 عبر HTTPS وRange، play/pause/seek وإظهار buffering/errors، player واحد عند الحاجة وتحرير موارده/إيقافه عند الخروج أو مغادرة الشاشة، لا تنزيل للاستعمال دون إنترنت أو HLS أو background audio service في MVP. المحتوى الصوتي المنشور متاح دون auth؛ إن ظهرت حالة صوت خاص لا يفتح إلا بمصادقة المورد، لا proxy غير آمن أو تعطيل TLS. اختبار Range وإلغاء النشر، ولا ضمان سحب محتوى سبق تسليمه. WhatsApp عبر url_launcher بعد جلب الرقم المخول من API، لا chat داخل النظام.
- UI: Material 3 theme موحد وعناصر Flutter الأصلية، RTL، العربية، مكونات مشتركة فقط عند الحاجة، loading/empty/error، شاشة بدء بسيطة حسب الدور، لا مكتبة UI ثانية ولا نظام تعدد لغات. الشاشات النهائية والتصميم البصري تحدد عند التنفيذ.
- تحقق اختبارات لاحقاً: restore/rotation/parallel 401/failure/offline logout/late callbacks، session revoke/account switch وguards، عدم حفظ أو تسرب البيانات، منع replay/CSRF bypass من native path، تبديل نطاق، pagination/بحث/409 وحضور جزئي وحفظ غامض، رفض الإذن وFID callbacks/unregister/auto-init وتوافق Android SDK، push مفقود/مكرر/متأخر وcold start وread/unread عبر جهازين، audio range/وقف/خطأ الشبكة وصور خاصة وتقارير، RTL وإتاحة الوصول. لا نتائج اختبارات فعلية. تفاصيل إصدارات Flutter/packages وإعداد Android SDK وsigning وFirebase وقياس الذاكرة مؤجلة للتنفيذ/Deployment؛ لا إعادة تصميم أو إضافة بنية دون سبب حقيقي.

## مراجع تقنية لاختيار الحزم
- https://docs.flutter.dev/app-architecture/recommendations
- https://pub.dev/packages/dio
- https://pub.dev/packages/flutter_secure_storage
- https://pub.dev/packages/just_audio
- https://firebase.google.com/docs/cloud-messaging/migrate/tokens-to-fids

## نقطة الاستئناف التاريخية وقت اعتماد هذه المرحلة
FLT-01..04 مكتملة تصميمياً بتفويض صاحب المشروع. التالي Testing Strategy ثم Deployment & Infrastructure والتوثيق النهائي والتنفيذ. لا تغييرات Schema/ERD، لا كود أو migrations أو اختبارات فعلية.

# Angular Architecture — تصميم لوحة الإدارة

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

**الحالة:** ANG-01..04 معتمدة بتاريخ 2026-12-15؛ لا تنفيذ برمجي أو نتائج اختبارات. قاعدة البساطة والاستضافة المستقلة لكل جامع معتمدة في WORKING_GUIDELINES.

## مراحل التصميم

| المرحلة | الحالة |
|---|---|
| ANG-01 — Project Structure & Technologies | معتمدة |
| ANG-02 — Authentication, Routing & Security | معتمدة |
| ANG-03 — State Management, API & Forms | معتمدة |
| ANG-04 — UI Components & Final Review | معتمدة بتعديل Bootstrap وTailwind CSS |

## ANG-01 — القرارات السبعة المعتمدة

1. Angular لوحة الإدارة لـ SuperAdmin وMosqueAdmin؛ Flutter الواجهة الأساسية لـ Teacher وGuardian وStudent وGuest. لا تغيير لمصفوفة الصلاحيات أو نطاق API؛ تبقى صلاحيات المعلم في التقارير والتصدير ضمن نطاقه عبر Flutter. عدم تكرار واجهات الأدوار دون حاجة.
2. Standalone Components وTypeScript Strict Mode. لا NgModules خاصة بالمشروع لمجرد التنظيم.
3. تنظيم Feature-based، تجميع صفحات ونماذج وخدمات API ومسارات كل ميزة في مجلدها.
4. Core وShared وLayout وFeatures، دون طبقات Repository/Domain/Use Cases إضافية داخل Angular. Components للعرض والتفاعل، Feature API Services للطلبات، HttpClient/interceptors للعمليات المشتركة؛ قواعد العمل والصلاحيات والتحقق النهائي في Backend.
5. Angular Router وHttpClient وReactive Forms وSignals لحالة الواجهة وRxJS للعمليات غير المتزامنة، دون مكتبات إدارة حالة إضافية في MVP.
6. SPA مع Lazy Loading للميزات الرئيسية. لا SSR أو NgRx أو Micro Frontends أو PWA/Offline Mode أو WebSocket أو Nx Monorepo في MVP.
7. الواجهة عربية RTL ومتجاوبة مع الكمبيوتر والهاتف.

### الهيكل المرجعي (الأسماء الدقيقة قابلة للضبط عند التنفيذ)

```text
src/app/
  core/
    auth/
    http/
    config/
  layout/
    sidebar/
    header/
    admin-layout/
  shared/
    components/
    pipes/
    directives/
  features/
    auth/
    dashboard/
    mosques/
    administrators/
    students/
    teachers/
    guardians/
    circles/
    education/
    library/
    reports/
    audit/
    account/
  app.routes.ts
  app.config.ts
```
مثال students: student-list/ وstudent-details/ وstudent-form/ وstudents.api.ts وstudents.models.ts وstudents.routes.ts. لا إنشاء مجلدات فارغة مسبقاً، ولا تكرار Feature لمجرد اختلاف الدور عندما يمكن استعمال الصفحة ضمن الصلاحيات المعتمدة. اختيار مكتبات UI معتمد في ANG-04؛ الإصدارات الدقيقة المتوافقة تحدد قبل التنفيذ. نموذج React السابق مرجع بصري فقط.

## ANG-02 — Authentication, Routing & Security (معتمدة)

وافق صاحب المشروع على القرارات السبعة بتاريخ 2026-12-15. لا تعديل لسياسات AUTH-01..10 أو صلاحيات 07 أو مسارات المصادقة المعتمدة في 08.

1. الالتزام بـ Authentication Design: Access Token في الذاكرة فقط (15 دقيقة)، Refresh Cookie host-only HttpOnly Secure SameSite=Strict بمسار /api/v1/auth، لا رموز في localStorage/sessionStorage أو URL، ولا حفظ كلمات المرور. Angular وAPI نفس Origin خلف Nginx. بيانات المستخدم والدور والنطاق من /auth/me في الذاكرة، لا تعتبر مصدراً أمنياً.
2. تسجيل الدخول عبر POST /auth/login ثم GET /auth/me؛ عرض لوحة الإدارة لـ SuperAdmin/MosqueAdmin وفق النطاق. عند reload تستعيد الجلسة عبر /auth/refresh ثم /auth/me مع شاشة تحميل حتى الحسم؛ لا تجديد دوري. تجديد Access عند الحاجة أو 401 قابل للتجديد؛ انقطاع الشبكة المؤقت لا يعني انتهاء الجلسة.
3. AuthService لتسجيل الدخول والخروج والتجديد والحالة؛ AuthInterceptor للطلبات المحمية إلى API المشروع فقط؛ AuthGuard للتنقل حسب المصادقة والدور. لا Auth Store أو مكتبة خارجية. لا إرسال Bearer إلى مواقع خارجية.
4. Single-flight داخل التبويب، Web Locks API لتسلسل عمليات refresh التي تشترك بالـ cookie بين تبويبات Origin نفسه، ويمكن استخدام BroadcastChannel للإبلاغ عن logout وتغيير الحساب دون مشاركة الرموز. المتصفحات الحديثة الداعمة هي المستهدفة؛ لا تنفيذ refresh متزامن غير محمي. بعد القفل إعادة التحقق من حالة الجلسة قبل التجديد؛ عدم إعادة refresh عند نتيجة مجهولة بصورة عمياء، وقد يلزم تسجيل الدخول مجدداً. معالجة إغلاق التبويب/انقطاع الشبكة وتبديل الحساب في الاختبارات؛ لا تغيير لسياسة replay.
5. حماية صفحات الإدارة حسب الدور عبر guards وتحسين UX فقط، ولا تحل محل تحقق Backend في كل طلب. منع إظهار بيانات غير مخولة والالتزام بمصفوفة 07. مسارات UI المرجعية: /login، /dashboard، /mosques، /administrators (SuperAdmin)، /students، /teachers، /circles، /library (إدارتها SuperAdmin)، /reports، /audit، /account، /forbidden، /not-found. الأسماء النهائية قابلة للضبط؛ لا توسيع للصلاحيات، وبقية الميزات ضمن النطاق المعتمد.
6. اختيار الجامع تلقائياً إن كان المتاح واحداً، وإظهار اختيار عند التعدد، ورسالة مناسبة عند غياب جامع مخول؛ SuperAdmin يختار الجامع المراد إدارته. تغيير الجامع يمسح الحالة الخاصة بالسابق ويجلب البيانات الجديدة. اختيار الواجهة ليس تفويضاً أو Tenant Management مستقلاً.
7. 401 قابل للتجديد: محاولة refresh واحدة وإعادة الطلب الأصلي مرة واحدة فقط إذا كانت آمنة وفق API-14؛ 403 لا refresh، 404 رسالة مناسبة، 429 احترام Retry-After، network error لا logout تلقائي، ولا auto-retry لإنشاء بنتيجة مجهولة. Logout يلغي الجلسة الحالية على الخادم ويمسح حالة الحساب المحلية ويبلغ التبويبات ويعيد إلى login. Offline logout: مسح محلي وإبلاغ المستخدم بعدم تأكد الإلغاء على الخادم، ومنع استعادة الجلسة تلقائياً بعد خروج محلي غير مكتمل. الحفاظ على HTTPS وCSRF token وOrigin validation وcookie flags وCSP وAngular sanitization. الصور الخاصة تُطلب عبر HttpClient مصادق عليه وتُعرض باستخدام Blob URL مؤقت يحرر بعد الاستعمال، دون رموز في URL.

### نقاط التنفيذ والاختبار
- اختبار reload وrefresh وreplay، تبويبات متزامنة، logout وتبديل الحساب مع طلبات قائمة، عدم إعادة محاولة طلب قديم تحت حساب مختلف، انقطاع الاستجابة أثناء refresh/logout، والتحقق من صلاحيات Backend رغم تجاوز guard. تفاصيل آلية المنع المحلي بعد offline logout والتنسيق الدقيق بين التبويبات تحدد وتختبر في التنفيذ دون حفظ أسرار أو تغيير عقد المصادقة.
- التحقق من CSRF/Origin وعدم تجاوز حماية المتصفح بمسار native، CSP وBlob URL وإلغاء عرض البيانات الخاصة عند الخروج أو تبديل الجامع، التعامل مع 401/403/404/429 وانقطاع الشبكة. لا اختبارات فعلية بعد.

## ANG-03 — State Management, API & Forms (معتمدة)

وافق صاحب المشروع على القرارات السبعة بتاريخ 2026-12-15. لا تعديل للـ Backend أو العقود أو قاعدة البيانات، ولا تنفيذ فعلي.

1. Signals لحالة العرض وRxJS للطلبات والعمليات غير المتزامنة، دون NgRx أو Global Store عام. AuthService للحساب والمصادقة، وخدمة مشتركة بسيطة للجامع المختار؛ بيانات الميزات والفلاتر وحالة التحميل والحفظ والنوافذ محلية قدر الإمكان. جلب البيانات عند فتح الصفحة والتخلص من حالتها عند المغادرة ما لم تظهر حاجة فعلية.
2. خدمة API لكل ميزة (مثل StudentsApiService وTeachersApiService وCirclesApiService وAttendanceApiService وLibraryApiService وReportsApiService)، باستخدام HttpClient وDTOs TypeScript مطابقة للعقود. لا Generic Repository أو Base Service ضخم أو طبقة اتصال إضافية.
3. Server-side pagination/filtering/sorting وفق API: 30 افتراضياً و100 حداً أقصى. Search debounce مبدئياً 300ms، وإلغاء الطلبات القديمة باستخدام switchMap حتى لا تحل نتائج قديمة محل الحديثة. لا تحميل جميع السجلات لأجل البحث.
4. Typed Reactive Forms، والتحقق الأولي من الحقول المطلوبة والطول والتنسيق لتحسين UX فقط، دون تكرار قواعد العمل أو الصلاحيات؛ Backend المرجع النهائي.
5. تعطيل الحفظ أثناء الطلب، عدم إظهار نجاح قبل تأكيد Backend، تحديث البيانات من API عند الحاجة. لا auto-retry لطلب إنشاء بنتيجة مجهولة وفق API-14.
6. الالتزام بـ Version/xmin و409 Conflict: إعلام المستخدم وإعادة تحميل السجل ومراجعة التغيير دون استبدال Version وإعادة الحفظ تلقائياً. ProblemDetails المعتمدة لرسائل الخطأ العربية وأخطاء الحقول.
7. حالات Loading/Success/Empty/Error/Saving، معالجة مشتركة للأخطاء العامة ومحلية للأخطاء الخاصة بالنموذج. منع الطلبات المتكررة بلا حاجة، Lazy Loading، track بمعرف السجل، إلغاء الطلبات وتنظيف subscriptions، عدم الحساب الثقيل في templates، مسح حالة الحساب/الجامع السابق وتجاهل الاستجابات المتأخرة، عدم تخزين البيانات الشخصية والتعليمية بشكل دائم في المتصفح. لا cache معقد أو virtual scrolling دون حاجة.

### نقاط التنفيذ والاختبار
- اختبار البحث السريع، الطلبات المتأخرة عند تغيير الجامع/الحساب، الحدود 30/100، منع النقر المكرر، فشل الشبكة بنتيجة مجهولة، تعارض Version، عرض أخطاء الحقول وحالات الصفحة، وإلغاء الطلبات عند مغادرة الصفحة. هذه حالات اختبار مخططة وليست نتائج.

## ANG-04 — UI Components & Final Review (معتمدة)

وافق صاحب المشروع بتاريخ 2026-12-15 على القرارات الستة مع تعديل صريح: استخدام Bootstrap وTailwind CSS بالإضافة إلى PrimeNG، بدلاً من استبعادهما.

1. PrimeNG مكتبة المكونات الأساسية للجداول والنماذج والقوائم والنوافذ، مع Bootstrap وTailwind CSS حسب توزيع المسؤوليات أدناه.
2. اعتماد PrimeNG للمكونات، Bootstrap للـ Grid/Layout والتجاوب، Tailwind CSS للـ utility styling، وCSS/SCSS عند الحاجة؛ لا Angular Material. لا تكرار مكونات أو أنظمة تنسيق لنفس الغرض. تضبط إصدارات المكتبات وتوافقها وترتيب CSS/Cascade Layers وتداخل الـ reset، مع تعطيل Tailwind Preflight أو استخدام prefix عند الحاجة، واختبار RTL والتجاوب وحجم الحزمة في التنفيذ.
3. AdminLayout واحد مشترك لـ SuperAdmin وMosqueAdmin مع إظهار الصفحات والإجراءات حسب الدور والنطاق المعتمد؛ لا توسيع للصلاحيات.
4. Shared Components فقط عند الحاجة الفعلية (page header، loading/empty state، status badge، form errors)، والاستفادة من مكونات PrimeNG دون Generic CRUD شامل.
5. العربية RTL بالكامل، خط عربي محلي، ترجمة مكونات UI وتنسيق التواريخ وفق نوع البيانات والمنطقة الزمنية المعتمدة؛ تصميم متجاوب للكمبيوتر والهاتف وإتاحة استخدام لوحة المفاتيح. لا نظام متعدد اللغات في MVP.
6. اعتماد المراجعة النهائية وإغلاق Angular Architecture (4/4). تبقى قرارات ANG-01..03 سارية.

### نقاط التنفيذ والاختبار
- الإصدارات الدقيقة وترتيب تحميل CSS وتوزيع reset/prefix/layers تحدد عند التنفيذ؛ لا افتراض نجاح التكامل قبل الاختبار. مكونات Bootstrap JS ليست مطلوبة عند وجود نظير PrimeNG. اختبار تداخل utility classes والأنماط وRTL والجداول والنماذج والنوافذ والاستجابة للشاشات الصغيرة وإتاحة الاستخدام.
- التصميم البصري المعروض في الحوار توضيحي وليس اعتماد ألوان أو wireframes نهائية. لا تغيير DB أو ERD أو API أو Auth؛ لا تنفيذ برمجي أو اختبارات فعلية.

### نقطة الاستئناف التاريخية وقت اعتماد هذه المرحلة
اكتمل Angular Architecture. اكتمل لاحقاً Flutter Architecture (FLT-01..04 في 13 بتفويض صاحب المشروع). التالي Testing Strategy وDeployment & Infrastructure والتوثيق النهائي والتنفيذ.

## تنفيذ W-01.1 المعتمد — 2026-12-20 UTC

تبدأ الواجهة في frontend/admin بـStandalone وStrict وZoneless وLazy Loading. لا تُنشأ مجلدات أو خدمات مصادقة واتصال فارغة؛ تضاف عند W-01.2. AdminLayout يجمع التنقل والرأس ومساحة الصفحة، ويستعمل القالب نفسه في Sidebar سطح المكتب وDrawer الهاتف. المعاينة أمثلة مستويات حلقات غير مرتبطة ببيانات فعلية، مع نموذج وتحقق وعرض نافذة فقط؛ القيد التجريبي لترتيب العرض 0..1000 لا يغير عقد Backend.

التكامل المثبت: PrimeNG 21.1.10 Community، Angular 21.2.28 وCLI/Build 21.2.34 وCDK 21.2.14، Bootstrap 5.3.9 Grid RTL فقط، Tailwind 4.3.5 ببادئة tw: ودون Preflight. ترتيب الطبقات base ثم bootstrap ثم primeng ثم utilities. الملف العالمي CSS مع PostCSS، وأنماط المكونات SCSS؛ لا Bootstrap Reboot أو JS أو مكتبة مكونات إضافية. الإصدارات المباشرة ثابتة وpackage-lock يثبت الشجرة؛ راجع سجل المكتبات للتحديثات العابرة والتنبيه المتبقي المعتمد محلياً.

اعتمد اتجاه بصري بسيط: أخضر #145249، علامة هامش ذهبية #B68A35، خلفية #F5F7F6، سطح #FFFFFF، نص #172F2B وثانوي #526762. خط IBM Plex Sans Arabic محلي 400/500/600 بعربية ولاتينية، ووضع فاتح ثابت. التنقل يميناً بعرض 16rem، ويتحول إلى Drawer تحت 992px؛ الحقول تستعمل Bootstrap Grid. لا إحصاءات وهمية أو حساب مسجل مزيف أو روابط ميزات غير منفذة. هذه هوية أساس الواجهة، وليست إضافة سياسات أو صفحات إدارة جديدة.

فُحصت التفاعلات الأساسية ومظهر 390px والحجم المتوسط وسطح المكتب؛ حدود تجربة الهاتف والكيبورد مذكورة في 05. المصادقة الفعلية وتنسيق تبويباتها واختيار الجامع ومعالجة API للدفعات التالية؛ لا تُعتبر صفحة المعاينة اختباراً لها أو ميزة تشغيلية مكتملة.

## تنفيذ W-01.2 — 2026-12-20 UTC

W-01.2 تنفذ Core/Auth بخدمة للجلسة وأخرى لتنسيق التبويبات وfunctional interceptor وguards؛ Features/Auth للدخول وforbidden، وLayout يعرض الحساب الفعلي والخروج فقط للمسؤول. يبدأ الجذر restore مع شاشة تحقق؛ login ثم me، ولا تصدر guards صلاحية خادم. طلبات auth تستعمل HttpBackend مباشرة لمنع دوران interceptor، وتطبق CSRF صراحة. لا Auth Store أو generic API layer.

تستعمل التبويبات Web Lock واحداً لعمليات الجلسة، وlocalStorage marker غير سري دون user/session IDs أو tokens، مع BroadcastChannel وstorage وpageshow/visibilitychange. active يسمح بالتجديد، pending يوثّق عملية لم تُحسم، وblocked يمنع restore بعد الخروج. بعد القفل يعاد فحص epoch؛ استجابات السياق السابق لا تصل للمستهلك. الدخول الصريح يبدأ epoch جديدة ويمسح ذاكرة السياق القديم. لا مشاركة Bearer بين التبويبات أو refresh timer أو إعادة تلقائية لطلب كتابة.

التشغيل المحلي يستخدم شهادة ASP.NET الحالية في Angular وNODE_EXTRA_CA_CERTS لعملية proxy مع secure=true وOrigin=https://localhost:4200؛ لا تغيير ثقة OS أو عقود Backend. بُني login بعرض عربي RTL وبنفس palette وخط W-01.1، عمود هوية هادئ مع النموذج على الكمبيوتر ونموذج عمودي على الهاتف؛ لا mock لحساب أو صلاحيات. حد تحذير initial bundle أصبح 600 kB بعد قياس نحو 529 kB مع HttpClient والمصادقة، وبقي hard limit 1 MB.

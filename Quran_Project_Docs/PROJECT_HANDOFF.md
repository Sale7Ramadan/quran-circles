# نقطة تسليم المشروع — النسخة النهائية للتصميم
2026-12-16 | Handoff v25 | Quran Circles Management System

**المشروع:** منصة إدارة حلقات القرآن الكريم — الجوامع، وليس نظام معهد آخر.  
**الحالة:** اكتمل التصميم العام والمراجعة النهائية. لا كود أو migrations أو نتائج اختبارات تشغيل في الحزمة.  
**نقطة الاستئناف الوحيدة:** M-00 Foundation بعد موافقة صاحب المشروع على نطاقها. لا تبدأ تنفيذ الوحدات أو إنشاء المشاريع تلقائياً. القرار المعتمد بشأن نقل IFileStorage إلى Data مثبت في 02 و11.

## اقرأ بالترتيب
1. هذا الملف و[WORKING_GUIDELINES.md](WORKING_GUIDELINES.md) و[15_Final_Review_AR.md](15_Final_Review_AR.md).
2. [01_SRS_AR.md](01_SRS_AR.md)، [02_System_Architecture_AR.md](02_System_Architecture_AR.md)، [03_Database_Design_AR.md](03_Database_Design_AR.md)، [04_ERD_AR.md](04_ERD_AR.md)، [05_Implementation_Roadmap_AR.md](05_Implementation_Roadmap_AR.md).
3. [06_Authentication_AR.md](06_Authentication_AR.md)، [07_Authorization_AR.md](07_Authorization_AR.md)، [08_REST_API_AR.md](08_REST_API_AR.md)، [09_Open_Decisions_AR.md](09_Open_Decisions_AR.md).
4. [10_Notification_Design_AR.md](10_Notification_Design_AR.md)، [11_File_Storage_Design_AR.md](11_File_Storage_Design_AR.md)، [12_Angular_Architecture_AR.md](12_Angular_Architecture_AR.md)، [13_Flutter_Architecture_AR.md](13_Flutter_Architecture_AR.md)، [14_Deployment_Architecture_AR.md](14_Deployment_Architecture_AR.md)، [diagrams/schema.json](diagrams/schema.json).

القرارات المعتمدة الأحدث مقدمة على المقترحات والأمثلة التاريخية. عند تعارض مؤثر لا تختر أحد الطرفين بصمت؛ وضّح التعارض واطلب اعتماد صاحب المشروع. التفاصيل غير المحسومة في 09 وداخل وثائق الميزات ليست قرارات. لا تفترض وجود كود أو مستودع أو نتائج اختبار. هذه الحزمة مبنية على وثائق التسليم السابقة والقرارات المتوفرة، لا تفريغ حرفي للمحادثات.

## المرجع السريع
- الأدوار: SuperAdmin، MosqueAdmin، Teacher، Guardian، Student؛ الزائر بلا حساب. العربية RTL؛ Angular للإدارة، Flutter Android أولاً لبقية الأدوار والزائر.
- ASP.NET Core Web API + BS + Data؛ اتجاه الاعتماد API → BS → Data، DI فقط يسمح بمرجع API إلى Data. Specific Repositories + UoW، PostgreSQL، EF Core، Identity، FCM، Docker/Nginx/Linux.
- 38 جدولاً (7 Identity و31 مشروع) و85 FK منطقية، لا migrations. عزل الجامع والمنطق في قاعدة البيانات وقواعد العمل؛ VPS مستقلة لكل جامع، Backend واحدة لكل استضافة، دون توسع أفقي مفترض.
- Authentication AUTH-01..10 وAuthorization بمراحلها الثماني وREST API-01..14 معتمدة. JWT قصير العمر وrefresh دوار، تحقق حي من الجلسة والحساب والدور والنطاق.
- NOT-01..07: إشعارات تعليمية للولي المؤهل فقط، in-app وoutbox ذري مع العملية، push عام دون بيانات الطالب؛ polling 10s، Lease 60s، Timeout 15s، FID وفق التصميم مع تحقق SDK عند التنفيذ.
- FS-01..05: Local Storage دائم، قواعد العمل في BS وعقد IFileStorage وتنفيذه في Data؛ FS-03 المبسطة. لا خدمات جديدة.
- ANG-01..04: Standalone، feature-based، Signals/RxJS، PrimeNG + Bootstrap + Tailwind + CSS/SCSS.
- FLT-01..04: MVVM مبسطة، Provider/ChangeNotifier، Dio، go_router، secure storage، Material 3، online-first.
- DEP-01..02: النشر والنسخ الاحتياطي المتناسق والتشغيل؛ التفاصيل العملية قبل الإنتاج.
- Testing Strategy التفصيلية مؤجلة بطلب صاحب المشروع: تحقق يدوي أو بمساعدة Codex دون إلزام بأدوات أو نسب تغطية. معايير القبول والأمان وسلامة البيانات لا تُلغى.

## رسالة البدء مع Codex
اقرأ AGENTS.md الموجود بجذر التسليم ثم وثائق Quran_Project_Docs حسب ترتيب PROJECT_HANDOFF.md. نحن جاهزون لبدء التخطيط لتطبيق تصميم منصة إدارة حلقات القرآن الكريم. لا تكتب الكود قبل أن أعتمد نطاق M-00 Foundation. افحص المستودع الموجود إن وجد ثم اقترح فقط نطاق المرحلة الأولى والملفات والمشاريع والإصدارات التي تتطلب قراراً، مبرراً كل اختيار بطريقة بسيطة. لا تغيّر القرارات المعتمدة، ولا تنشئ جداول أو تطبيقات أو طبقات إضافية دون طلب. تبقى القرارات التنفيذية غير المحسومة في 09 للمراحل التي تعتمد عليها. اشرح بالعربية، ونفّذ دفعات صغيرة بعد موافقتي ثم اعرض ما تغيّر وما تحققت منه فعلياً.

## سجل الاعتمادات التاريخي
ما يلي محفوظ لتتبع التغييرات فقط. **ليس تعليمات استئناف حالية.** الإشارات إلى المراحل التالية كانت صحيحة في وقتها وتم تجاوزها.

تم تحديث القاموس وschema.json وERD بعد إضافة حقلَي Outbox في NOT-03.B وحقل StudentGuardianId وعلاقته وفهرسه في NOT-03.C. 38 جدولاً و85 FK. NOT-04 وNOT-05 وNOT-06 وNOT-07 معتمدة؛ FS-01..05 معتمدة؛ التالي Angular Architecture.

تحديث NOT-04: خمس محاولات إجمالية لكل مهمة؛ 60/120/240/480s backoff مع jitter 0–20% وRetry-After، عمر إرسال ساعة، لا تأثير على الإشعار الداخلي، تسجيل آمن. لا تغييرات ERD/schema؛ 38 جدولاً و85 FK. راجع 10 و09. لا ترسل الملفات مع كل تحديث؛ تسليمها عند الطلب فقط.

تحديث NOT-05: اعتمد FID وتسجيل Guardian فقط، ملكية ثابتة للسجل وتسجيل جديد عند تغيير FID/الجلسة، قيود وفهارس وAPI محدثة. 38 جدولاً و85 FK. التالي NOT-06؛ لا تنفيذ. لا ترسل الملفات إلا عند الطلب.

تحديث NOT-06: اعتماد dedup وFCM TTL والاحتفاظ ثلاثة أشهر تقويمية UTC من الإنشاء، واستبعاد المنتهي من API، وتنظيف يومي وعند بدء التشغيل على دفعات 500، وفهرس Notifications(CreatedAt, Id). 38 جدولاً و85 FK. التالي NOT-07؛ لا تنفيذ. تسليم الملفات عند الطلب فقط.


تحديث NOT-07: اعتماد المراجعة النهائية، حدود SDK retry والمهلة، تنسيق أقفال الأجهزة، اختبار POST ودلالة retention ومؤشرات الأداء والاختبارات؛ لا تغيير schema أو ERD، 38 جدولاً و85 FK. التالي FS-01؛ تسليم الملفات عند الطلب فقط.

تحديث FS-01: اعتماد القرارات التسعة لمعمارية الملفات وفئاتها في 11. لا تعديل schema/ERD؛ 38 جدولاً و85 FK. التالي FS-02؛ لا تنفيذ أو اختبارات فعلية، تسليم الملفات عند الطلب فقط.

تحديث FS-02: اعتماد 11 قراراً للتحقق من الملفات وأنواعها وأحجامها ومعالجة الصور إلى WebP والصوت MP3 وفحص malware محلياً وحدود التزامن؛ التفاصيل والاختبارات في 11. لا تعديل Schema/ERD؛ 38 جدولاً و85 FK. التالي FS-03؛ لا تنفيذ أو اختبارات فعلية؛ تسليم الملفات عند الطلب فقط.

تحديث FS-03: تشغيل صغير إلى متوسط يستهدف جامعاً واحداً لكل استضافة مستقلة؛ نسخة Backend واحدة وPostgreSQL واحدة وLocal Storage مستقل لكل استضافة. عند تشغيل جامع آخر تُستخدم استضافة مستقلة وحسابات وبيانات منفصلة. يبقى دعم تعدد الجوامع والعزل المنطقي الموجود في نموذج البيانات والصلاحيات دون تغيير، لكن لا يُبنى النشر على افتراض تعدد النسخ أو التوسع الأفقي. زيادة موارد السيرفر عند الحاجة المقاسة. KISS/YAGNI وSOLID دون إفراط وSecurity First وMeasure Before Optimize. FS-03 المبسطة معتمدة؛ لا عامل تنظيف ملفات مستقل ولا Advisory Locks، تنظيف الأيتام عند الحاجة. تصميم الإشعارات باقٍ. لا تغيير Schema/ERD، لا تنفيذ أو اختبارات فعلية. التالي FS-04. تسليم الملفات عند الطلب فقط.

تحديث FS-04: اعتماد تقديم الملفات مباشرة بواسطة ASP.NET Core، endpoints مرتبطة بالموارد ضمن الصلاحيات والنشر، FileStreamResult/Range للصوت، no-store مبدئياً ودون خدمات تقديم إضافية. 38 جدولاً و85 FK؛ لا تغيير Schema/ERD أو تنفيذ فعلي. التالي FS-05، مقترحات المراجعة غير معتمدة في 11. تسليم الملفات عند الطلب فقط.

تحديث FS-05: اعتماد المراجعة النهائية وإغلاق File Storage Design، حماية طلبات الملفات الخاصة، تأجيل تفاصيل المكتبات والفحص والنسخ والاستعادة إلى التنفيذ وDeployment، التحسين بناء على القياسات فقط. 38 جدولاً و85 FK دون تغيير schema أو ERD؛ لا تنفيذ أو اختبار فعلي. المرحلة التالية Angular Architecture؛ ANG-01 مقترح بانتظار الاعتماد. تسليم الملفات عند الطلب فقط.

تحديث ANG-01: اعتماد القرارات السبعة (Angular للإدارة وFlutter لبقية الأدوار والزائر؛ Standalone وStrict TS وهيكل feature-based وCore/Shared/Layout/Features وSPA/Lazy Loading وRouter/HttpClient/Reactive Forms/Signals/RxJS وRTL متجاوبة، دون طبقات أو مكتبات غير لازمة). وثيقة 12؛ التالي ANG-02. 38 جدولاً و85 FK دون تعديل schema/ERD. لا تنفيذ ولا اختبارات فعلية. تسليم الملفات عند الطلب فقط.

تحديث ANG-02: اعتماد القرارات السبعة في 12 للمصادقة والمسارات والأمان: استعادة الجلسة وتجديد عند الحاجة وSingle-flight وWeb Locks للتبويبات، خدمات AuthService/Interceptor/Guard، اختيار الجامع، أخطاء API والخروج وحماية الملفات الخاصة. AUTH-01..10 والصلاحيات والعقود باقية؛ 38 جدولاً و85 FK، لا تعديل schema/ERD أو تنفيذ أو اختبار فعلي. التالي ANG-03؛ تسليم الملفات عند الطلب فقط.

تحديث ANG-03: اعتماد القرارات السبعة للحالة وخدمات API والنماذج في 12؛ Signals/RxJS، Feature API Services، server pagination 30/100 وdebounce 300ms، Typed Reactive Forms، منع حفظ مكرر وauto-retry للإنشاء بنتيجة مجهولة، Version/409/ProblemDetails، إدارة دورة حياة الطلبات والحالة. 38 جدولاً و85 FK دون تغيير schema/ERD؛ لا تنفيذ أو اختبار فعلي. التالي ANG-04؛ تسليم الملفات عند الطلب فقط.

تحديث ANG-04: اعتماد القرارات الستة مع تعديل صاحب المشروع باستخدام Bootstrap وTailwind CSS مع PrimeNG. اعتماد PrimeNG للمكونات، Bootstrap للـ Grid/Layout والتجاوب، Tailwind CSS للـ utility styling، وCSS/SCSS عند الحاجة؛ لا Angular Material. لا تكرار مكونات أو أنظمة تنسيق لنفس الغرض. تضبط إصدارات المكتبات وتوافقها وترتيب CSS/Cascade Layers وتداخل الـ reset، مع تعطيل Tailwind Preflight أو استخدام prefix عند الحاجة، واختبار RTL والتجاوب وحجم الحزمة في التنفيذ.
اكتمل Angular Architecture (4/4)، التالي Flutter Architecture. 38 جدولاً و85 FK دون تعديل schema/ERD؛ لا تنفيذ أو اختبار فعلي. تسليم الملفات عند الطلب فقط.

تحديث FLT-01..04: صاحب المشروع فوض اختيار جميع خطوات Flutter بشكل بسيط وقريب من Angular دفعة واحدة. اكتملت مرحلة التصميم في 13: Android أولاً، Material 3 عربي RTL، Provider/ChangeNotifier، go_router، Dio، secure storage، FID، MVVM مبسطة حسب الميزات، just_audio وفتح WhatsApp خارجي، online-first دون Offline Sync. لا تغيير لسياسات Auth/Authorization/API/Notifications/Files ولا DB/ERD؛ 38 جدولاً و85 FK، لا كود أو اختبار فعلي. كانت Testing Strategy تالية ثم أُجلت تفاصيلها إلى التنفيذ؛ التالي Deployment & Infrastructure، مع الاعتماد التدريجي للمراحل الأخرى. تسليم الملفات عند الطلب فقط.

تحديث 2026-12-16: صاحب المشروع طلب تأجيل Testing Strategy التفصيلية، والاعتماد على التجربة اليدوية أو تكليف Codex بالاختبار وقت التنفيذ وتقديم النتائج. لا إلزام بأطر أو مراحل اختبار مفصلة الآن؛ حالات التحقق السابقة باقية كمرجع عملي. لا تنفيذ أو اختبارات فعلية، لا تغيير DB/ERD/API. التالي Deployment & Infrastructure ثم Final Documentation. تسليم الملفات عند الطلب فقط.


## تحديث DEP-01 — 2026-12-16
اعتمد صاحب المشروع القرارات التسعة لـ DEP-01؛ المرجع 14_Deployment_Architecture_AR.md. نقطة الاستئناف DEP-02 (مقترح غير معتمد)، ثم التوثيق النهائي. لا تنفيذ أو اختبارات فعلية؛ لا تغيير DB/schema/ERD أو API.


## تحديث DEP-02 — 2026-12-16
اعتمد صاحب المشروع القرارات الثمانية لـ DEP-02 كما في 14_Deployment_Architecture_AR.md. اكتمل Deployment & Infrastructure؛ التالي Final Documentation ثم التنفيذ بعد الاعتماد. تفاصيل الاختبارات مؤجلة للتنفيذ. لا تغيير DB/schema/ERD/API ولا تنفيذ أو اختبارات فعلية. تسليم الملفات عند الطلب فقط.

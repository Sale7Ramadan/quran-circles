# معمارية النظام — System Architecture

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

**الإصدار 1.1 | 2026-12-14 | خط أساس معماري**

## 1. القرارات المعتمدة

| القرار | الاختيار والمبرر |
|---|---|
| Backend | ASP.NET Core Web API؛ واجهة REST مركزية للويب والموبايل |
| Web | Angular، لوحة إدارة عربية متجاوبة |
| Mobile | Flutter، Android أولاً، واجهات حسب الدور |
| Database | PostgreSQL مشتركة بعزل منطقي لكل جامع |
| ORM/Auth | EF Core وASP.NET Core Identity؛ JWT وجلسات تجديد |
| Architecture | Modular Monolith؛ نشر موحد ووحدات حسب الميزة، لا خدمات مستقلة الآن |
| Layers | API / BS / Data فقط؛ الاختبارات ليست طبقة إنتاج |
| Access | Specific Repositories + Unit of Work؛ لا Generic Repository أو IQueryable خارج Data |
| Notifications | FCM + Background Worker + Transactional Outbox |
| Storage | تخزين ملفات محلي قابل للاستبدال مستقبلاً |
| Hosting | Linux + Nginx + Docker + HTTPS |

لا Redis أو RabbitMQ أو SignalR أو Kubernetes أو Microservices أو Permission Caching حالياً. لا يفرض MediatR أو CQRS أو طبقات Clean Architecture إضافية. تثبت إصدارات الأدوات المدعومة وقت بدء التنفيذ، لا تفترض أرقام إصدار غير متفق عليها.

## 2. مخطط السياق

```mermaid
flowchart TD
  W[Angular Web] -->|HTTPS REST| N[Nginx]
  M[Flutter Android] -->|HTTPS REST| N
  N --> A[ASP.NET Core API]
  A --> B[Business Services]
  B --> D[Data: Repositories + UoW + EF Core]
  D --> P[(PostgreSQL)]
  D --> S[File Storage abstraction + implementation]
  S --> F[(Local Storage)]
  H[Background Worker] --> B
  H -->|Push outside transaction| G[Firebase FCM]
  G --> M
```

الملف `diagrams/Architecture.svg` نسخة مرئية محلية. العامل يمكن أن يعمل داخل مضيف التطبيق في MVP؛ ليس طبقة رابعة ولا خدمة مستقلة مفروضة.

## 3. مسؤوليات الطبقات

| الطبقة | مسؤولياتها | ما لا تفعله |
|---|---|---|
| API | Controllers، مصادقة، Middleware، ترجمة الأخطاء، ربط الطلبات، DI، تشغيل العامل | لا استعلامات DbContext من Controllers ولا منطق أعمال |
| BS | Use cases، قواعد العمل، DTOs، التحقق من النطاق، تنسيق المعاملة، قرارات الإشعار والتدقيق | لا IQueryable أو DbContext، ولا إرسال FCM داخل المعاملة |
| Data | Entities، EF mappings، migrations، Specific Repositories، queries، UoW، تنفيذ المعاملات | لا قرارات صلاحيات مستقلة عن نطاق موثوق قادم من BS |

اتجاه الاعتماد API → BS → Data؛ يجوز لـ API الرجوع إلى Data عند تركيب DI فقط. يمنع الاعتماد العكسي والدائري. عقود المستودعات/وحدة العمل وIFileStorage ضمن Data وفق تقسيمنا الثلاثي، وDTOs الاستخدام في BS؛ التسمية والتفاصيل التنفيذية مقترحة وقابلة للتثبيت دون تغيير الطبقات.

## 4. هيكل المستودع المقترح

```text
backend/
  src/
    QuranCircles.Api/
      Features/  Middleware/  Authentication/  Workers/
    QuranCircles.BS/
      Features/  Authorization/  Contracts/
    QuranCircles.Data/
      Features/  Persistence/  Migrations/  Identity/
  tests/
    QuranCircles.UnitTests/
    QuranCircles.IntegrationTests/
web/
mobile/
deployment/
docs/
```

ينظم الباك إند ملفات كل طبقة حسب الميزة. في تنفيذ M-01، يختص `Data/Identity` بتكامل ASP.NET Core Identity والتحقق من اسم المستخدم وكلمة المرور. تعيش مستودعات الحسابات والجلسات والتدقيق تحت `Data/Features` مع أنواع كل ميزة، وتبقى إعدادات EF ووحدة العمل تحت `Persistence`.

الترتيب المكمل المعتمد أثناء مراجعة M-05.3: تبقى Entities وRepositories وواجهاتها وEnums في جذر ميزة Data، وتجمع نماذج مدخلات المستودع ونتائج الاستعلام ضمن `Data/Features/{Feature}/Models` وnamespace المطابق. تشمل Page وEntry وFilter وScope وإسقاطات الحساب والعلاقات؛ ليست جداول EF أو استجابات HTTP. يحافظ API على عقود HTTP، وتتحقق BS من المدخلات وتطبق قواعد العمل وتجهز الاستجابة. طبق التنظيم على 41 نموذجاً في عشر ميزات موجودة دون طبقة أو مشروع جديد. يوضح اسم RecitationContextData أنه بيانات علاقات مجمعة؛ تعيد Data تواريخ الانتهاء الخام، وتحسب BS وحدها IsClosed في قاعدة مشتركة للكتابة والتفاصيل والقائمة، دون تغيير معناه أو شكل API.

يقع الدخول والتجديد والتحقق الحي تحت `BS/Features/Auth`، وتعيش إدارة الجلسات تحت `BS/Features/Sessions` وإدارة الحسابات تحت `BS/Features/Accounts`. في API تتوزع Controllers وعقود HTTP بين `Features/Auth` و`Features/Accounts`، وتُضبط مصادقة JWT في `Authentication`.

توسعة M-05.4: انتقل المشترك بين التسميع والمراجعة والواجبات إلى Features/Education: EducationQueries داخل Data للاستعلامات المقيدة بالنطاق، وEducationContextRepository لقراءة وقفل العلاقات، وEducationAccess داخل BS للتحقق والصلاحيات والإغلاق والمعاملة والتدقيق. صارت بيانات العلاقات EducationContextData والقارئ EducationReader والفلتر EducationFilter ضمن Data/Features/Education/Models. عقود query/version ومحوّل الوقت مشتركة داخل API/Features/Education. لكل سجل Entity وRepository وService وMapping وDTO مستقلة. ملخص الطالب يجمع SQL واحداً دون نصوص أو جدول تجميع. لا Generic Repository أو إطار صلاحيات أو مشروع أو طبقة جديدة.

## 5. الوصول للبيانات والمعاملات

- DbContext واحد Scoped تشترك به المستودعات ووحدة العمل. لا SaveChanges داخل المستودعات الاعتيادية؛ نقطة الحفظ في UoW.
- المستودعات محددة للميزة والاستعلامات المطلوبة، لا CRUD عام. تعيد نتائج مسقطة أو كيانات حسب الحاجة، لا IQueryable مكشوفاً.
- الاستعلامات المقروءة AsNoTracking؛ ترتيب ثابت وفلترة وترقيم داخل DB (30/100)، Async/CancellationToken، لا Lazy Loading ولا N+1.
- المعاملات للعمليات المركبة. عند استخدام UserManager الذي قد يحفظ داخلياً، يجب أن يعمل في DbContext والمعاملة نفسها؛ اختبر rollback الفعلي.
- Read Committed افتراضياً. قيود DB تمنع ازدواج العضوية؛ قفل مشترك على سجل الطالب/التسجيل في النقل وتحرير سجلاته، وعلى الحلقة عند تغيير المعلم، مع إعادة التحقق داخل المعاملة. ترتيب الأقفال يحدد عند التنفيذ لتجنب deadlocks.
- Optimistic Concurrency عبر xmin للسجلات القابلة للتعديل؛ يرسل العميل الإصدار الذي قرأه، ويقارن به التحديث، لا مجرد الإصدار المقروء وقت الطلب الجديد. عند تعارض ارجع 409. تحديث أسئلة الاختبار يجب أن يغير إصدار جذر الاختبار كذلك.

## 6. عزل الجوامع والمصادقة

JWT يثبت هوية الجلسة؛ عند كل طلب محمي يتحقق الخادم من نشاط المستخدم والجلسة والدور والعضويات من DB. لا يعتمد على دور/جامع قديم داخل الرمز. BS يستنتج النطاق من العضوية الموثوقة ويقيد كل استعلام. المفاتيح المركبة تمنع العلاقات العابرة للنطاق لكنها ليست بديلاً عن Authorization. ملفات وتقارير وإشعارات وعمليات البحث تطبق نفس النطاق. لا RLS مقرر حالياً؛ يمكن تقييمه لاحقاً عند الحاجة.

دور واحد لكل حساب. SuperAdmin نطاق عام؛ MosqueAdmin نطاق الجوامع النشطة؛ Teacher نطاق التعيينات الحالية والتاريخ المسموح؛ Guardian نطاق الأبناء؛ Student الذات؛ Guest المنشور فقط. المعلم الجديد يقرأ تاريخ حلقته؛ السابق يقرأ فترة مسؤوليته فقط. السجلات المغلقة قراءة فقط للجميع. مدير الجامع وSuperAdmin يمكنهما إضافة وتعديل السجل المفتوح ضمن نطاقهما نيابة عن المعلم، مع حفظ المعلم الأصلي والمنفذ الفعلي.

جلسات مستقلة دون حد أجهزة حالياً؛ RefreshToken مجزأ ودوران عند التجديد، إلغاء جلسة أو الجميع، إلغاء عند تعطيل الحساب أو إعادة كلمة المرور. الحساب متعدد الجوامع لا تتغير بيانات دخوله إلا من SuperAdmin. لا تخزن أسرار في السجلات. تفاصيل token reuse، مدة الرموز، تخزين Angular/Flutter، CSRF وCORS وحدود الطلبات معتمدة في 06_Authentication_AR.md؛ تفاصيل المفاتيح والتنفيذ تبقى قبل البرمجة.

## 7. تدفق الإشعارات

1. API يستقبل عملية تعليمية؛ BS يتحقق من الهوية والنطاق والتزامن.
2. في معاملة DB واحدة تحفظ العملية والتدقيق والإشعار ومهام Outbox لكل جهاز فعال للمستلم.
3. بعد commit يحجز العامل مهمة مستحقة Pending أو Processing انتهى حجزها، عبر FOR UPDATE SKIP LOCKED ومعاملة قصيرة؛ ClaimToken جديد وLeaseUntil، ثم commit قبل FCM. التحديث النهائي مشروط بالحجز الحالي الساري (NOT-03.B).
4. يتحقق من نشاط الحساب والجهاز واستمرار أهلية المستلم، ويرسل FCM خارج المعاملة.
5. يسجل القبول أو الفشل، يعيد محاولة الأخطاء المؤقتة فقط، ويوقف الرموز غير الصالحة؛ الإشعار في التطبيق مستقل عن الإرسال.

مهمة واحدة لكل إشعار وجهاز. التوصيل الخارجي at-least-once وليس exactly-once؛ استخدم NotificationId لإزالة التكرار عند العرض قدر الإمكان. لا تفاصيل طفل حساسة على شاشة القفل. إعادة قراءة الإشعار مشتركة بين الأجهزة. القراءة والإرسال مرتبطان باستمرار الأهلية؛ مدة الاحتفاظ 3 أشهر مع تنظيف يومي. تفاصيل سحب الارتباط والمهام في Notification Design.

## 8. الملفات والنشر والتشغيل

- تخزين محلي بمسارات منضبطة ومجلدات/volumes دائمة؛ DB تخزن المرجع والبيانات الوصفية لا الملف نفسه.
- المكتبة العامة تعرض الملفات المنشورة فقط؛ ملفات المعلمين والطلاب والتقارير الخاصة تمر بالتحقق من الصلاحية. لا static serving عام للملفات الخاصة.
- تحقق من الحجم والامتداد ونوع الملف الحقيقي واسم آمن يولده الخادم؛ افصل الحفظ في DB عن العمليات الخارجية مع تنظيف الملفات اليتيمة عند الفشل.
- Docker، Linux، Nginx TLS، قاعدة DB غير مكشوفة للإنترنت، أسرار من إعدادات تشغيل آمنة لا Git، Health checks وstructured logs دون أسرار. مخطط النسخ الاحتياطي والاستعادة واختبار الاستعادة شرط إنتاج، ومواعيد الاحتفاظ غير محسومة.
- لا وعود أداء دون قياس. ابدأ بفهرسة وقياس EXPLAIN ANALYZE وتحسين الاستعلامات؛ ثم زيادة الموارد أو فصل DB/worker وObject Storage عند ظهور حاجة. لا تقسيم استباقي.

## 9. اختبارات المعمارية المطلوبة

اختبار وحدات BS، واختبارات تكامل على PostgreSQL فعلي (وليس EF InMemory للقيود)، واختبارات HTTP للصلاحيات والنطاق، ومعاملات rollback وتزامن، وFCM mock مع فشل جزئي، واختبار واجهات RTL والنشر والنسخ الاحتياطي. لا اعتماد إنتاج قبل مرور حالات قبول SRS.

## 10. حالة التصميم

انتهى تصميم AUTH/Authorization/REST حتى API-14. راجع 06 و07 و08. التالي Notification Design. لا تنفيذ بعد.


## تحديث NOT-01 (معتمد)

سياسة NOT-01 معتمدة: الإشعار التعليمي لولي الأمر فقط، إلغاء المهام المعلقة وحجب الإشعارات عند انتهاء الارتباط، وعدم إحيائها عند إعادة الربط. تحقق بسيط ضمن الخدمات الحالية؛ تفاصيل المعاملة في NOT-03.A المعتمد؛ claim/lease معتمدان في NOT-03.B، وتفاصيل فترة الارتباط والتزامن معتمدة في NOT-03.C.

## تحديث NOT-02 (معتمد)
Notification Templates مركزية في BS بلا جدول إضافي؛ تخزين Title وBody عند الإنشاء، FCM عام بأربعة حقول كما في 10.

## تحديث NOT-03.A (معتمد)
الخدمة التعليمية تدير وحدة العمل كاملة؛ خدمة الإشعارات تشارك UoW وScoped DbContext دون commit مستقل. العملية وAudit وNotification وOutbox في معاملة واحدة؛ FCM خارج HTTP Request والمعاملة بعد commit، ولا rollback للعملية بسبب فشل FCM. استعلامات جماعية لجلب أولياء الأمور والأجهزة المؤهلة في الحضور وغيره من العمليات الجماعية. العامل ضمن ASP.NET Core API الحالي، يستدعي BS، وData ينفذ الاستعلامات والمعاملات. لا مشروع عامل مستقل أو Message Broker خارجي. التفاصيل في 10؛ تصميم الحجز والاستعادة معتمد لاحقاً في NOT-03.B.

## تحديث NOT-03.B (معتمد)
BackgroundService Singleton داخل API، وDI scope لكل وحدة معالجة لخدمات BS وData وDbContext scoped؛ عامل واحد ومهمة واحدة بالتوازي لكل نسخة. Database Polling 10s عند الخلو فقط، Lease 60s، FCM Timeout 15s؛ إعدادات Configuration قابلة للتعديل. الحجز والاستعادة ومعاملات قصيرة، ولا اتصال FCM أثناء المعاملة، ولا كتابة لنتيجة حجز قديم. CancellationToken ووقف منظم، وتأخير عند خطأ DB دون busy loop. حالات Outbox الخمس والـ Partial Indexes في 03 و10. قبول FCM ليس وصولاً، وقد يتكرر Push في الحالات الاستثنائية. لا ضمان Exactly-Once؛ تفاصيل retry والدلالة الدقيقة لـ AttemptCount معتمدة في NOT-04، وDeduplication معتمدة في NOT-06.

## تحديث NOT-03.C (معتمد)
خدمة الربط وفكه وإنشاء الإشعار تنسق بمعاملة وقفل صف الطالب بترتيب ثابت في الجماعي؛ تعيد التحقق من الارتباط بعد القفل. فك الارتباط يحدّث EndedAt ويلغي Pending/Processing جماعياً ويمسح الحجز ويكتب Audit ذرياً. استعلامات الإشعارات تتحقق من ملكية وأهلية الارتباط الأصلي عبر JOIN/EXISTS؛ BS يضمن تطابق الطالب والمستلم وData ينفذ القفل والاستعلام والتحديث. إعادة الربط بسجل جديد. لا خدمات أو جداول إضافية؛ لا قفل خلال FCM، ولا ضمان لسحب الطلب الجاري؛ راجع 10.

## تحديث NOT-04 (معتمد)
BS يصنف أخطاء FCM ويحدد إعادة المحاولة وNextAttemptAt، والـ Worker ينسق الانتظار العام فقط، وData ينفذ تحديثات ذرية مشروطة بالحجز. 5 محاولات إجمالية، backoff 60/120/240/480s مع jitter 0–20% واحترام Retry-After، عمر المحاولة 60min من CreatedAt. لا انتظار للعامل لمهمة مؤجلة، ولا اتصال خارجي في معاملة. تعطيل تسجيل جهاز غير صالح مشروط بتطابقه وعدم إلغاء التسجيل الجديد نتيجة طلب قديم. أخطاء quota العامة وcredentials وDB لها التأخيرات المعتمدة في 10؛ ILogger آمن دون Audit لكل محاولة. لا طبقات أو خدمات أو حقول جديدة. FCM TTL معتمد في NOT-06.

## تحديث NOT-05 (معتمد)
FCM فردي عبر FID، لا Topics ولا دعم token قديم. تسجيل الجهاز ضمن خدمات BS وData الحالية، معاملة قصيرة لتغيير التسجيل وإلغاء المهام والقيود الفريدة؛ لا تغيير للمعمارية أو العامل. النتيجة المتأخرة مشروطة بمعرف التسجيل والجلسة وFID والحجز. Flutter يزامن التسجيل وفق callbacks واستعادة الجلسة دون polling مستمر. راجع 10.

## تحديث NOT-06 (معتمد)
NotificationId ثابت في push وAndroid Tag، API مصدر الحقيقة للعداد والتفاصيل؛ لا نظام dedup مستقل ولا Delivery Acknowledgment. TTL المتبقي من MaxDispatchAge=60min. Notification Cleanup Service ضمن BS يستدعيها BackgroundService داخل API يومياً وعند بدء التشغيل؛ Data يحجز المنتهي بأقفال صفوف وSKIP LOCKED ويزيل Outbox ثم Notifications في معاملة قصيرة لكل دفعة حتى 500 إشعار، مع تجاوز الحجز الساري. استبعاد المنتهي من API حتى قبل الحذف. لا جدول إضافي أو cron خارجي. تفاصيل 10 واختبارات التزامن لاحقاً.

## تحديث NOT-07 (معتمد)
تصميم الإشعارات مكتمل. خمس محاولات منطقية في Outbox، والتحقق من SDK retries وضبط المهلة الكلية 15s واحترام الحجز والعمر قبل الإنتاج. تنسيق إنشاء مهام الجهاز مع تعطيله تحت أقفال صفوف قصيرة وترتيب ثابت، دون قفل أثناء الشبكة. انتهاء الإشعار CreatedAt + ثلاثة أشهر تقويمية UTC؛ نفس الدلالة في API والتنظيف. مؤشرات الأداء والاختبارات في 10؛ لا خدمات إضافية أو تعديل للطبقات. File Storage Design التالي.

## تحديث FS-01 (معتمد)
Local Storage خارج wwwroot والتطبيق ضمن Docker Volume دائم بلا صلاحية تنفيذ؛ تقسيم حسب المورد وملفات مؤقتة غير متاحة. StorageRoot في Configuration، DB تحفظ relative keys وmetadata الحالية، UUID من الخادم لكل ملف جديد/بديل. IFileStorage عقد في Data بجانب عقود المستودعات، وLocalFileStorage تنفيذ في Data؛ BS تستهلك العقد دون اعتماد عكسي، مع مسؤولية قواعد العمل والصلاحيات في BS وAPI لاستقبال الطلبات. لا طبقة إضافية ولا خدمة مستقلة. endpoints مرتبطة بالموارد، لا تقديم مباشر لمجلد التخزين. تقارير عند الطلب دون حفظ دائم. نسخ احتياطي DB+files متناسق؛ عند تعدد الخوادم تخزين مشترك أو Object Storage. راجع 11؛ التالي FS-02.

## تحديث FS-02 (معتمد)
API تتحقق من المصادقة وحدود multipart والـ authorization قبل معالجة المحتوى؛ BS تنسق validation والفحص المحلي ومعالجة الصور والتحقق من الصوت وقواعد المورد؛ Data مسؤولة عن I/O عبر LocalFileStorage. فحص malware قبل تحليل المحتوى، fail closed في الإنتاج؛ اختيار أداة الفحص ضمن Deployment. صور WebP محسنة مرة واحدة، MP3 دون transcoding؛ لا Worker تحويل أو طبقة إضافية. ملف واحد لكل طلب، رفعان متزامنان لكل Backend، حدود الطلب 11/31 MiB مع حد الملف الخاص بالمورد، streaming للصوت، وضبط موارد المؤقت وNginx/ASP.NET Core. التفاصيل والاختبارات في 11؛ التالي FS-03.

## نطاق النشر وFS-03 المبسطة (معتمد)
تشغيل صغير إلى متوسط يستهدف جامعاً واحداً لكل استضافة مستقلة؛ نسخة Backend واحدة وPostgreSQL واحدة وLocal Storage مستقل لكل استضافة. عند تشغيل جامع آخر تُستخدم استضافة مستقلة وحسابات وبيانات منفصلة. يبقى دعم تعدد الجوامع والعزل المنطقي الموجود في نموذج البيانات والصلاحيات دون تغيير، لكن لا يُبنى النشر على افتراض تعدد النسخ أو التوسع الأفقي. زيادة موارد السيرفر عند الحاجة المقاسة.
تطبيق KISS/YAGNI وSOLID دون تجريد زائد، حماية الأمان والاتساق، تحسين الأداء بالقياس. الإبقاء على NOT-01..07 المعتمدة دون تعديل. لا Redis أو brokers أو Distributed Locks أو تعدد Backend Instances كهدف MVP. إعدادات البنية وحجم الاستضافة في Deployment.
FS-03: تجهيز الملف خارج معاملة DB، حفظه باسم جديد قبل تحديث المرجع؛ معاملة قصيرة للمرجع وAudit وVersion عند انطباقه، ثم محاولة حذف الملف القديم بعد commit المؤكد والتحقق من عدم استخدامه. لا overwrite ولا حذف متسرع عند commit مجهول. تنظيف المؤقت عند انتهاء استخدامه وعند startup قبل قبول الطلبات. تسجيل فشل الحذف وتنظيف الأيتام بأداة صيانة عند الحاجة، مع فحص جميع المراجع ومنع التزامن مع الرفع أثناء الصيانة. لا Advisory Locks أو File Cleanup Worker أو جداول جديدة. راجع 11؛ التالي FS-04.

## تحديث FS-04 (معتمد)
Nginx يمرر الطلبات إلى ASP.NET Core؛ BS تتحقق من المورد وصلاحيته وحالة نشره، Data تفتح stream من Local Storage عبر IFileStorage، API تقدم الاستجابة بواسطة FileStreamResult وRange Processing للصوت. لا تعرض StorageRoot مباشرة أو تخزن الملف كاملاً في الذاكرة بلا حاجة. Cache-Control: no-store مبدئياً للملفات والتقارير. لا CDN أو Signed URLs أو خدمة ملفات أو تحويل صوت أو HLS أو Redis Cache. الاختبارات في 11؛ التالي FS-05.

## تحديث FS-05 (معتمد)
تصميم التخزين مكتمل؛ لا خدمة أو عامل تنظيف ملفات مستقل أو جدول جديد. حماية طلبات الملفات الخاصة في واجهتي Angular وFlutter دون tokens في URL؛ تفاصيل عرض Blob/headers في مرحلتيهما. مكتبات المعالجة والفحص المحلي والنسخ الاحتياطي المتناسق واختبار الاستعادة والقياسات في التنفيذ/Deployment. التالي Angular Architecture.

## تحديث ANG-01 (معتمد)
Angular SPA عربية RTL متجاوبة، للمسؤولين SuperAdmin وMosqueAdmin؛ Flutter لبقية الأدوار والزائر. Standalone وStrict TypeScript، feature-based (core/shared/layout/features)، Lazy Loading، Router/HttpClient/Reactive Forms/Signals/RxJS. قواعد العمل والصلاحيات في Backend؛ لا طبقات Domain/Repository في Angular ولا SSR أو NgRx أو Micro Frontends أو PWA أو WebSocket أو Nx. التفاصيل في 12؛ لا تغيير API/BS/Data أو Schema.

## تحديث ANG-02 (معتمد)
Angular وAPI نفس Origin؛ AuthService/Interceptor/Guard، Access في الذاكرة وRefresh Cookie وفق 06. استعادة الجلسة وتجديد عند الحاجة مع Single-flight وWeb Locks عبر التبويبات وBroadcastChannel للإبلاغ دون نقل الرموز. Backend يبقى مرجع الصلاحيات، تغيير الجامع والخروج يمسح الحالة المحلية؛ حماية الصور الخاصة بـ HttpClient/Blob URL. لا مكتبات أو طبقات إضافية، لا تغيير AUTH أو DB/ERD. راجع 12؛ التالي ANG-03.

## تحديث ANG-03 (معتمد)
Angular: Signals للحالة المحلية قدر الإمكان وRxJS للطلبات؛ AuthService والجامع المختار فقط ضمن الحالة المشتركة حسب الحاجة. Feature API Services + HttpClient وDTOs مطابقة للعقود، pagination/filter/sort في Backend (30/100)، debounce 300ms وswitchMap للبحث، Typed Reactive Forms والتحقق النهائي في Backend. منع تكرار الحفظ وauto-retry للإنشاء ذي النتيجة المجهولة، 409 وProblemDetails وفق API-14، تنظيف طلبات وحالة الحساب/الجامع السابق. لا طبقات أو مكتبات جديدة. التفاصيل في 12؛ التالي ANG-04.

## تحديث ANG-04 (معتمد)
اعتماد PrimeNG للمكونات، Bootstrap للـ Grid/Layout والتجاوب، Tailwind CSS للـ utility styling، وCSS/SCSS عند الحاجة؛ لا Angular Material. لا تكرار مكونات أو أنظمة تنسيق لنفس الغرض. تضبط إصدارات المكتبات وتوافقها وترتيب CSS/Cascade Layers وتداخل الـ reset، مع تعطيل Tailwind Preflight أو استخدام prefix عند الحاجة، واختبار RTL والتجاوب وحجم الحزمة في التنفيذ.
AdminLayout واحد حسب الدور، Shared Components عند الحاجة، العربية RTL وتصميم متجاوب. Angular Architecture مكتمل 4/4 في 12؛ Flutter Architecture التالية. لا تغيير للمعمارية الخلفية أو DB/API.

## Flutter Architecture (FLT-01..04 — مكتمل بتفويض)
تطبيق Flutter واحد Android أولاً، Material 3 عربي RTL؛ Teacher/Guardian/Student/Guest وفق النطاق المعتمد، الإدارة Angular. Feature-based وMVVM مبسطة: Screen/Widget -> ViewModel (Provider/ChangeNotifier) -> Feature API Service -> Dio client -> REST API؛ لا طبقات Domain/Repository إضافية أو offline sync. go_router، secure refresh storage، FID notifications، just_audio؛ تفاصيل 13. لا تغيير Backend أو DB أو API؛ التالي Testing Strategy.


## تحديث DEP-01 — 2026-12-16
اعتمد صاحب المشروع القرارات التسعة لـ DEP-01؛ المرجع 14_Deployment_Architecture_AR.md. نقطة الاستئناف DEP-02 (مقترح غير معتمد)، ثم التوثيق النهائي. لا تنفيذ أو اختبارات فعلية؛ لا تغيير DB/schema/ERD أو API.


## تحديث DEP-02 — 2026-12-16
اعتمد صاحب المشروع القرارات الثمانية لـ DEP-02 كما في 14_Deployment_Architecture_AR.md. اكتمل Deployment & Infrastructure؛ التالي Final Documentation ثم التنفيذ بعد الاعتماد. تفاصيل الاختبارات مؤجلة للتنفيذ. لا تغيير DB/schema/ERD/API ولا تنفيذ أو اختبارات فعلية. تسليم الملفات عند الطلب فقط.

## تصحيح المراجعة النهائية — معتمد 2026-12-16
تم اعتماد نقل تعريف IFileStorage إلى Data بجانب عقود المستودعات، مع بقاء LocalFileStorage في Data وقواعد العمل والصلاحيات في BS؛ يمنع ذلك اعتماد Data على BS أو مرجع مشاريع دائري. لا طبقة جديدة أو تعديل في API أو DB أو سياسة الملفات.

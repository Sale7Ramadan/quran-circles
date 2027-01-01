# REST API Design — API-01..14 (معتمد 2026-12-14)

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

وثيقة العقود المنطقية، ليست OpenAPI تنفيذياً كاملاً. كل المسارات أدناه تبدأ `/api/v1` ما لم يذكر غير ذلك. معرفات UUID إلا EducationLevels integer وAuditLogs bigint. أمثلة `uuid` رمزية. راجع 06 و07 للمصادقة والنطاق. أسماء DTO التفصيلية والحدود غير المعتمدة تستكمل قبل التنفيذ، ولا تُفترض كوداً موجوداً.

### مرجع التنفيذ في M-10

يصف [فهرس v1](../backend/verification/api-v1.md) الطلبات والردود الناجحة المنفذة. وثيقة `/openapi/v1.json` متاحة في بيئة التطوير فقط وتعرض حقول الطلب والاستجابة والترويسات. راجع [دليل الهاتف](../M10_REVIEW.md) لمسار الجلسة والحضور. يصف OpenAPI الأدوار الأولية وتظل الصلاحية الفعلية مرتبطة بنطاق المورد وحالة الحساب والعضوية. تعريفات الردود توثّق السلوك الحالي. تعتمد حقول الصفحات على DTO المورد الفعلي.

## API-01 — المعايير

- REST: GET قراءة، POST إنشاء/أمر، PUT استبدال، PATCH تعديل جزئي، DELETE إزالة/إنهاء حسب الكيان. نجاح 200، إنشاء 201، حذف/عملية بلا body 204؛ 400 validation، 401 authentication، 403 authorization، 404 not found/خارج النطاق، 409 conflict، 413 size، 415 media type، 429 rate limit، 500 unexpected. لا كشف stack trace.
- نجاح DTO مباشرة بلا wrapper عام. قوائم كبيرة `items,page,pageSize,totalCount,totalPages,hasNextPage,hasPreviousPage`؛ pageSize افتراضياً 30 وأقصاه 100؛ قوائم lookup الصغيرة بلا paging؛ ترتيب ثابت مع Id tie breaker. فلترة `page,pageSize,search,sortBy,sortDirection,fromDate,toDate,isActive` حسب whitelist لكل مورد، وفلترة تخصصية عند الحاجة. لا dynamic SQL غير آمن.
- ProblemDetails بأخطاء عربية مفهومة و`code` ثابت و`traceId` و`errors` للحقول. camelCase، UTC ISO8601 للتاريخ المطلق؛ التاريخ المحلي للجلسة ISO yyyy-MM-dd مع timezone الجامع المعتمدة. لا قبول entity مباشرة أو mass assignment. OpenAPI/Swagger في dev، DTOs صريحة.
- Version (xmin) للسجلات القابلة للتعديل، يرسل العميل النسخة التي قرأها عند التعديل. 409 عند تعارض؛ لا overwrite صامت. التزامن للجذر مع أسئلة الاختبار، ولكل سجل حضور معدّل. لا permission caching. حدود النطاق قبل قراءة أو كتابة.

### تطبيق المعايير في M-00 — 2026-12-17

تحمل استجابات الأخطاء `application/problem+json` مع `status` و`title` بالعربية و`code` و`traceId`. يضاف `errors` عند فشل التحقق، بمصفوفة رسائل لكل حقل أو بالمفتاح `body` عند تعذر قراءة الجسم. يعتمد العميل على الرمز الثابت، ويُستخدم معرّف التتبع لمتابعة الخطأ دون عرض تفاصيل الاستثناء.

| HTTP | code | الحالة |
|---|---|---|
| 400 | `VALIDATION_ERROR` | فشل التحقق من المدخلات |
| 400 | `BAD_REQUEST` | طلب غير صالح |
| 401 | `UNAUTHORIZED` | يلزم تسجيل الدخول |
| 403 | `FORBIDDEN` | الصلاحية غير كافية |
| 404 | `NOT_FOUND` | المورد غير متاح ضمن النطاق |
| 409 | `CONFLICT` | تعارض مع الحالة الحالية |
| 413 | `PAYLOAD_TOO_LARGE` | تجاوز الحجم المسموح |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | نوع محتوى غير مدعوم |
| 429 | `TOO_MANY_REQUESTS` | تجاوز معدل الطلبات |
| 500 | `INTERNAL_SERVER_ERROR` | خطأ غير متوقع |
| 503 | `SERVICE_UNAVAILABLE` | الخدمة غير متاحة مؤقتاً |

للحالات الأخرى التي يعيدها إطار العمل دون جسم، يُستخدم رقم الحالة مع السابقة `HTTP_` مثل `HTTP_405`. توحيد الصيغة لا يعني تنفيذ المصادقة أو محددات الطلبات بعد. يتاح `/swagger` و`/openapi/v1.json` خارج بادئة مسارات الأعمال في Development فقط.

## API-02 — الجوامع والمديرون

| Method | Route | المعنى |
|---|---|---|
| GET/POST | /mosques | قائمة ضمن النطاق / إنشاء SuperAdmin |
| GET/PATCH | /mosques/{mosqueId} | تفاصيل / تعديل ضمن النطاق |
| POST | /mosques/{mosqueId}/activate, /mosques/{mosqueId}/deactivate | SuperAdmin |
| PUT/DELETE | /mosques/{mosqueId}/logo | شعار ضمن صلاحية الإدارة |
| GET/POST | /mosque-admins | قائمة / إنشاء مدير، SuperAdmin |
| GET/PATCH | /mosque-admins/{adminId} | إدارة حساب المدير، SuperAdmin |
| GET/POST | /mosques/{mosqueId}/admins | المدراء / تعيين مدير موجود body: userId |
| DELETE | /mosques/{mosqueId}/admins/{assignmentId} | إنهاء تعيين، SuperAdmin |

عدة مديرين بنفس الصلاحية ومدير عدة جوامع؛ يجوز جامع بلا مدير في البداية. إيقاف الجامع يمنع العمل الاعتيادي فيه ولا يوقف الحسابات عالمياً. لا صلاحية لمدير الجامع لتعيين مدير آخر أو إيقاف الجامع. ملفات الشعار وفق File Storage لاحقاً.

### تطبيق إدارة الجوامع في M-02.2

يقرأ SuperAdmin جميع الجوامع ويديرها. يقرأ MosqueAdmin الجوامع الفعالة ذات التعيين الفعال لحسابه ويعدّل بياناتها. تعاد 404 للمعرف الواقع خارج نطاقه أو الجامع الموقوف، و403 عند محاولة عملية تتطلب دوراً آخر.

| الطلب | الجسم أو الفلاتر | النجاح |
|---|---|---|
| GET `/mosques` | `page=1,pageSize=30,search,isActive,sortBy=createdAt,sortDirection=desc` | قائمة مرقّمة |
| POST `/mosques` | `name,description?,address?,phoneNumber?,isActive=true` | 201 مع التفاصيل وLocation |
| GET `/mosques/{mosqueId}` | — | 200 مع التفاصيل وVersion |
| PATCH `/mosques/{mosqueId}` | `version` والحقول المراد تعديلها | 200 مع النسخة الجديدة |
| POST `/mosques/{mosqueId}/activate` أو `deactivate` | `version` | 204 |

حقول التعديل هي `name,description,address,phoneNumber`. يُحفظ الحقل الغائب وتُمسح القيمة الاختيارية عند إرسال `null` أو نص فارغ. الاسم مطلوب عند تغييره وحدّه 200 محرف، والعنوان 500 والهاتف 20. تُزال المسافات الطرفية. ترفض الطلبات الحقول غير المعرفة، ومنها محاولة ضبط المنفذ أو مسار ملف. تبقى إدارة الشعار وفق دفعة التخزين.

القائمة تدعم `pageSize` من 1 إلى 100. يقبل `sortBy` القيمتين `name` و`createdAt` و`sortDirection` القيمتين `asc` و`desc`، مع Id لترتيب ثابت عند التعادل. يعيد الرد `items,page,pageSize,totalCount,totalPages,hasNextPage,hasPreviousPage`. تحتوي العناصر `id,name,address,phoneNumber,isActive,createdAt,version`. تضيف التفاصيل `description,updatedAt`.

تمثل `version` رقماً موجباً من نوع uint مرتبطاً بـ `xmin`. عند اختلافه عن النسخة الحالية يعاد 409. يسجل التدقيق التغييرات الفعلية فقط. عند فشل حفظه تتراجع العملية، وتحافظ الطلبات التي تعيد نفس الحالة أو القيم على النسخة الحالية.

تقفل العمليات المغيّرة الحساب ثم الجامع، وتعيد فحص تعيين المدير باستعلام مستقل بعد اكتساب قفل الجامع. عند تنفيذ إنهاء التعيين في M-02.3 يُستخدم قفل الجامع ذاته لتنسيق سحب الصلاحية مع تعديل بياناته.

### تطبيق حسابات مديري الجوامع وتعييناتهم في M-02.3

| الطلب | البيانات | النجاح |
|---|---|---|
| GET `/mosque-admins` | `page=1,pageSize=30,search,isActive,sortBy=createdAt,sortDirection=desc` | حسابات بدور MosqueAdmin فقط |
| POST `/mosque-admins` | `userName,password,phoneNumber?` | 201 مع بيانات الحساب وLocation |
| GET `/mosque-admins/{adminId}` | معرّف الحساب | تفاصيل الحساب |
| PATCH `/mosque-admins/{adminId}` | `version` والحقول المتغيرة من `userName,phoneNumber` | التفاصيل والنسخة الجديدة |
| GET `/mosques/{mosqueId}/admins` | `page=1,pageSize=30` | التعيينات الفعالة |
| POST `/mosques/{mosqueId}/admins` | `userId` | 201 مع بيانات التعيين |
| DELETE `/mosques/{mosqueId}/admins/{assignmentId}` | معرّف التعيين | 204 |

إدارة الحسابات العامة وجميع الكتابات تتطلب SuperAdmin. يستطيع MosqueAdmin قراءة التعيينات الفعالة داخل جامع فعال يملك تعييناً فعالاً فيه. يُطبّق النطاق داخل استعلام القائمة، وتعاد 404 للمورد خارج النطاق. تُعرض بيانات الحساب `id,userName,phoneNumber,isActive,createdAt,updatedAt,version`. يُنشأ الحساب فعالاً بدور ثابت، وتُطبق سياسات الهوية وكلمة المرور المعتمدة. يمكن إيقافه وإعادة تفعيله أو إعادة كلمة مروره من مسارات `/users` القائمة.

يستخدم تعديل الحساب `version` النصية من `ConcurrencyStamp` بدلاً من رقم نسخة الجامع. المفتاح مطلوب ويُرسل كما أُعيد من الخادم، بما فيه `null` للحساب القديم ذي النسخة الفارغة. تعاد 409 عند اختلافها. يحتفظ الحقل الغائب بقيمته ويُمسح الهاتف عند `null` أو النص الفارغ. يُمنع تغيير الدور أو كلمة المرور أو حقول Identity الداخلية عبر PATCH. يرفض اسم الدخول المخالف 400 والمكرر 409. يلغى كل جلسات الحساب عند تغيير اسم الدخول، ويحتفظ تعديل الهاتف بجلساته.

القائمة العامة تدعم `pageSize` حتى 100، والبحث باسم المستخدم المطبّع دون حساسية لحالة الأحرف، و`sortBy=userName|createdAt` و`sortDirection=asc|desc`، مع Id لترتيب ثابت. تستخدم القائمتان شكل الترقيم المعتمد في API-01.

تحتوي عناصر قائمة التعيينات على `id,userId,userName,isAccountActive,assignedAt`. تمثّل `id` معرّف التعيين، وتمثل `userId` الحساب. يستهدف DELETE التعيين المحدد ويحفظ `EndedAt` وتدقيقه. تكرار إنهاء التعيين نفسه يعيد 204، وتبقى التعيينات اللاحقة مستقلة عنه. يجوز تعيين مدير فعال لجامع موقوف لتجهيزه إدارياً، وتظل صلاحيات العمل فيه مرتبطة بتفعيله.

تُقفل العمليات الإدارية بترتيب موحد يبدأ بقفل تعيينات الأدوار ثم حساب المنفذ والحساب المستهدف ثم الجامع عند الحاجة. ينسق قفل الجامع إنهاء التعيين مع تعديل بيانات الجامع. عند فشل الدور أو التدقيق تتراجع العملية كاملة.

## API-03 — المعلمون

Base `/mosques/{mosqueId}/teachers`.

| Method | Suffix | المعنى |
|---|---|---|
| GET/POST | (base) | قائمة / حساب معلم وعضوية ضمن معاملة |
| GET/PATCH/DELETE | /{teacherId} | تفاصيل / تعديل / إنهاء عضوية محلية |
| POST | /link | ربط معلم موجود بعد تحقق exact username |
| GET | /{teacherId}/circles, /{teacherId}/history | التعيينات الحالية والتاريخ |
| PUT/DELETE | /{teacherId}/photo | رفع/حذف صورة المعلم الذكر (API-14) |

إنهاء TeacherMosques ينهي CircleTeachers الخاصة بالجامع ويوقف الحلقات المتأثرة مؤقتاً، يبقى الطلاب والتاريخ؛ تعيين معلم بديل وإعادة التفعيل، لا تأثير على بقية الجوامع؛ transaction. الصورة اختيارية للذكر، المعلمة بلا صورة، حماية الوصول والحساب المشترك. الفلاتر وفق النطاق والاسم والحالة والحلقة والجنس عند الحاجة.

Personal GET: `/teacher/profile`, `/teacher/mosques`, `/teacher/circles`, `/teacher/schedules`, `/teacher/circles/{id}/students`, `/teacher/circle-history`. التاريخ حسب 07.

### تطبيق المعلمين في M-03.2

تبدأ المسارات الإدارية من `/mosques/{mosqueId}/teachers`، وتتطلب SuperAdmin أو MosqueAdmin مخولاً في جامع فعال. يستطيع SuperAdmin تجهيز عضوية في جامع موقوف، وتبقى صلاحيات العمل مرتبطة بحالة الجامع.

| الطلب | البيانات | النجاح |
|---|---|---|
| GET base | `page,pageSize,search,isActive,gender,sortBy,sortDirection` | قائمة العضويات الفعالة مع حالة الحساب |
| POST base | `userName,password,fullName,gender,phoneNumber?` | 201 مع الحساب والملف والعضوية ضمن معاملة |
| GET `/{teacherId}` | معرّف ملف المعلم | التفاصيل ضمن النطاق |
| PATCH `/{teacherId}` | `version` والحقول المتغيرة من `fullName,userName,phoneNumber` | التفاصيل والنسخة الحالية |
| POST `/link` | `userName,relationshipConfirmed=true` | 201 مع عضوية جديدة لحساب Teacher موجود |
| DELETE `/{teacherId}` | الجسم `{"membershipId":"معرف العضوية"}` | 204 مع حفظ فترة العضوية |
| GET `/teacher/profile` | Teacher الحالي | الملف الشخصي |
| GET `/teacher/mosques` | Teacher الحالي | قائمة عضوياته الحالية والسابقة |
| PATCH `/users/me/phone` | `version,phoneNumber` من Teacher الحالي | الهاتف والنسخة الجديدة |

حقول التفاصيل `id,userId,userName,fullName,gender,phoneNumber,isActive,createdAt,updatedAt,version,membershipId,joinedAt`. `id` هو ملف المعلم، و`userId` حسابه، و`membershipId` فترة عضويته المحددة. يعيد الملف الذاتي حقول الحساب والملف دون بيانات عضوية واحدة. تعكس UpdatedAt آخر تعديل للحساب، أو الملف عند غياب تاريخ للحساب. لا تُعرض كلمة المرور أو حقول Identity الداخلية أو مسار الصورة.

الاسم مطلوب حتى 200 محرف بعد التنظيف، وGender قيمته 1 ذكر أو 2 أنثى عند الإنشاء والفلترة؛ لا يغيره PATCH الحالي. الهاتف اختياري حتى 20 محرفاً ويُمسح عند null أو الفراغ. تطبق سياسة اسم المستخدم وكلمة المرور القائمة. يحتفظ الحقل الغائب بقيمته، وتُرفض null للاسم واسم الدخول، وتمنع الحقول غير المسموحة.

Version نص ConcurrencyStamp من الحساب، ومفتاح الطلب مطلوب حتى عندما تكون القيمة القديمة null. يجدد التعديل الفعلي للاسم أو الهاتف أو اسم الدخول الختم، فيتعارض التعديل الذاتي والإداري القديم بـ 409. يحفظ تعديل الهاتف الجلسات، وتغيير اسم الدخول يلغيها. التعديل الذي لا يغير قيمة فعلية لا ينشئ تدقيقاً أو نسخة جديدة.

القائمة بترقيم 30 افتراضياً و100 كحد أقصى، وSearch يبحث في الاسم ضمن الجامع. `isActive` حالة الحساب، والعضويات المنتهية مستبعدة. يقبل الفرز `fullName|createdAt` والاتجاه `asc|desc`، والافتراضي createdAt تنازلي ثم Id لترتيب ثابت. لا قائمة عالمية للمعلمين لمدير الجامع. الربط بكتابة الاسم الكامل للحساب كما في Identity، دون بحث جزئي أو عرض حسابات أخرى، وبعد تحقق المدير من العلاقة. الحد الأولي 10 محاولات ربط في الدقيقة لكل منفذ، مع 429 وRetry-After.

يملك مدير الجامع تعديل الاسم وبيانات الحساب وإعادة كلمة المرور والتفعيل عبر مسارات `/users/{userId}` القائمة فقط عند وجود عضوية فعالة واحدة في جامعه الفعال. تُحسب العضويات غير المنتهية في الجوامع الموقوفة أيضاً، ويحصر الحساب المشترك أو غير المرتبط بإدارة SuperAdmin. لا تعيد إعادة التفعيل الجلسات السابقة.

إنهاء العضوية لا يوقف الحساب ولا يلغي جلساته. يحمل DELETE معرّف الفترة المقصودة؛ تكرار إنهائها يعيد 204، ولا يؤثر في فترة أحدث. إعادة الربط تنشئ سجلاً جديداً، وتعيد القراءة الإدارية للمعلم المنتهي 404. تبقى قائمة العضويات الذاتية والملف متاحين بعد آخر عضوية؛ لا تمنح القائمة إذن بيانات الجوامع أو التاريخ التعليمي. نُفّذ إنهاء تعيينات الحلقات وإيقافها عند إنهاء العضوية في M-04.2؛ تستكمل القراءات الذاتية والتاريخ في M-04.3/M-05، والصور عند تجهيز التخزين.

يقفل التغيير الإداري تعيينات الأدوار ثم حساب المنفذ ثم المستهدف ثم الجامع، ويعاد فحص النطاق بعد القفل. تنسق العضويات وإدارة الحساب بقفل المستخدم المستهدف نفسه. إنشاء الحساب والدور والملف والعضوية والتدقيق معاملة واحدة؛ أي فشل يتراجع بالكامل. لا يدعم المسار حذف الملف والحساب نهائياً.

## API-04 — الطلاب والأولياء

Base `/mosques/{mosqueId}/students`.

| Method | Suffix | المعنى |
|---|---|---|
| GET/POST | (base) | قائمة / إنشاء الطالب وحسابه وعضويته وتسجيله الاختياري transaction |
| GET/PATCH/DELETE | /{studentId} | تفاصيل / تعديل / إنهاء عضوية الجامع (لا محو التاريخ) |
| GET | /{studentId}/history, /{studentId}/guardian, /{studentId}/summary | تاريخ / ولي / ملخص |
| POST/DELETE | /{studentId}/guardian | ربط / إنهاء ربط الولي |

Create body: fullName, fatherName, motherName, birthYear, gender, educationLevelId, username, password, phoneNumber nullable, circleId nullable. يمكن دون حلقة وولي وهاتف. list filters search/circle/gender/level/status/education، pagination. لا تسجيل بأكثر من حلقة.

Base `/mosques/{mosqueId}/guardians`: GET/POST قائمة المخولين / إنشاء حساب؛ GET/PATCH `/{guardianId}`؛ GET `/{guardianId}/children` ضمن الجامع. إنشاء ولي وربطه أو ربط موجود بعد تحقق exact username، لا كشف حسابات أخرى، لا self-link. حسمت M-03.4 إنشاء الحساب وأول ربط ذرياً دون حساب جديد يتيم؛ التفاصيل الفعلية أدناه.

Personal GET `/student/profile`, `/student/circle`, `/student/summary`, `/student/enrollments`, `/guardian/profile`, `/guardian/children`, `/guardian/children/{id}`, `/guardian/children/{id}/summary`. PATCH `/users/me/phone`.

EducationLevels مركزي؛ API-14: GET/POST `/education-levels`، PATCH/DELETE `/education-levels/{id}`، POST `/education-levels/{id}/activate`, `/education-levels/{id}/deactivate`. يقرأ القاموس مدير النظام ومدير الجامع. مدير الجامع المعيّن على الجامع الوحيد الفعال في القاعدة يستطيع إضافة القيم وتعديلها. تبقى أوامر الحذف والتفعيل والإيقاف لمدير النظام، والحذف لقيمة غير مستخدمة فقط. CircleLevels مستقل لكل جامع.

### تطبيق الأولياء في M-03.4

بادئة المسارات `/api/v1`. يلزم للعمليات الإدارية SuperAdmin أو MosqueAdmin ضمن نطاقه الحي. كل استضافة مستقلة بقاعدة وحسابات، ولا يوحد الربط حسابات التطبيقات المستقلة. لا بحث عام عن الأولياء باسم الدخول.

| Method | المسار | النتيجة |
|---|---|---|
| GET | `/mosques/{mosqueId}/guardians` | قائمة paginated ضمن الجامع |
| POST | `/mosques/{mosqueId}/guardians` | إنشاء الحساب والملف وأول ربط، 201 |
| GET | `/mosques/{mosqueId}/guardians/{guardianId}` | ملف الولي، 200 |
| PATCH | `/mosques/{mosqueId}/guardians/{guardianId}` | تعديل ونسخة جديدة عند تغير فعلي، 200 |
| GET | `/mosques/{mosqueId}/guardians/{guardianId}/children` | أبناء الولي ذوو العضوية الفعالة ضمن الجامع المطلوب فقط |
| GET | `/mosques/{mosqueId}/students/{studentId}/guardian` | فترة الربط الحالية مع ملف الولي، 200 |
| POST | `/mosques/{mosqueId}/students/{studentId}/guardian` | ربط حساب موجود بعد التحقق، 201 |
| DELETE | `/mosques/{mosqueId}/students/{studentId}/guardian` | إنهاء الفترة المحددة، 204 |
| GET | `/guardian/profile` | ملف الولي الحالي فقط |
| GET | `/guardian/children` | أبناء الولي الحالي فقط، paginated |
| GET | `/guardian/children/{studentId}` | بيانات تعريف الابن المرتبط حالياً فقط |

تقبل القوائم page افتراضه 1 وpageSize افتراضه 30 وحده 100. تقبل قائمة الأولياء search على الاسم الكامل حتى 200 محرف، وisActive، وsortBy=fullName|createdAt افتراضه createdAt وsortDirection=asc|desc افتراضه desc. ترتيب ثابت بـId عند التعادل؛ قوائم الأبناء بالاسم ثم Id. الاستجابة `{items,page,pageSize,totalCount,totalPages,hasNextPage,hasPreviousPage}`. لا تعيد قائمة الأولياء حسابات بلا أبناء مؤهلين حتى لـSuperAdmin، ويستطيع SuperAdmin قراءة ملف معروف المعرف بعد فك آخر ربط؛ يحتاج معرف جامع موجود كسياق للمسار. لا يستطيع المدير السابق الوصول لحساب خرج من نطاقه.

إنشاء الولي: `{userName,password,fullName,phoneNumber,studentId,relationshipConfirmed:true}`. اسم الدخول 3..50 محرفاً وفق قواعد Identity القائمة، والاسم الكامل مطلوب بعد Trim حتى 200، والهاتف مطلوب بعد Trim حتى 20 محرفاً. تخضع كلمة المرور لقواعد وثيقة المصادقة عند الإنشاء. يمكن أن تشير خريطة `errors` في ProblemDetails إلى حقل اسم المستخدم أو كلمة المرور بقيمة آمنة للعرض. يلزم طالب ذو عضوية فعالة في نطاق الطلب وغير مرتبط بولي حالياً؛ حساب الطالب الموقوف لا يمنع إدارة علاقته الأسرية. الحساب والدور Guardian والملف والربط والتدقيق معاملة واحدة. لا يقبل الطلب أدواراً أو تواريخ أو حقولاً داخلية.

تفاصيل الولي `{id,userId,userName,fullName,phoneNumber,isActive,createdAt,updatedAt,version}`. تعيد عمليتا الإنشاء والربط، وكذلك GET الحالي للطالب، `{id,studentId,linkedAt,guardian}`؛ `id` هنا معرف **فترة الربط**، و`guardian.id` معرف ملف الولي. ترويسة Location في إنشاء الحساب تشير إلى تفاصيل الملف، وفي ربط الموجود إلى ولي الطالب الحالي.

يحمل PATCH مفتاح version النصي المقروء، ويجوز null فقط إذا كانت النسخة المخزنة للحساب القديم null. الحقول الاختيارية في الطلب fullName/userName/phoneNumber فقط؛ غياب الحقل يبقيه، وnull أو الفراغ يرفض للحقول المطلوبة. النسخة هي ConcurrencyStamp للحساب وتغطي التعديل الذاتي للهاتف والتعديل الإداري للملف معاً. لا تغيير ولا تدقيق جديد لطلب لا يغير قيمة فعلية. يستطيع الولي تعديل هاتفه عبر `PATCH /users/me/phone` مع version، دون إلغاء جلساته. تغيير اسم الدخول أو إعادة كلمة المرور أو إيقاف الحساب يلغي جلساته وفق العقود القائمة. يعاد فحص نطاق إدارة الحساب تحت الأقفال؛ قاعدة الحساب المشترك داخل القاعدة الواحدة في 07 باقية.

ربط الموجود: `{userName:"اسم الدخول الكامل",relationshipConfirmed:true}`. يتطلب حساب Guardian فعالاً وملفاً صحيحاً، وعضوية طالب فعالة بلا ربط حالي. لا بحث جزئي ولا كشف لحساب غير مؤهل. الحد 10 طلبات ربط في الدقيقة لكل منفذ، ثم 429 مع Retry-After. يحمل DELETE `{linkId:"معرف الفترة"}`؛ تكرار إنهاء الفترة يعيد 204، ولا يؤثر في ربط أحدث. يمكن إنهاء الفترة بعد انتهاء عضوية الطالب إذا بقي ضمن نطاق الطلب؛ وجود عضوية حالية خارج النطاق يمنع ذلك. لا حذف فعلي، وإعادة الربط سجل جديد، وبعد آخر فك يبقى الملف الذاتي وحساب الولي فعالين وقائمة أبنائه فارغة.

تفاصيل الابن `{id,linkId,linkedAt,fullName,gender,birthYear,country,educationLevelName,mosqueId,mosqueName,membershipId,status}`؛ لا UserId/UserName أو هاتف أو اسمي الأب والأم. تقيد استعلامات الولي بالهوية الحالية والربط غير المنتهي والجامع الفعال. تبقى بيانات تعريف العضوية المنتهية متاحة للولي ما دام الربط فعالاً؛ لا تشمل سجلات تعليمية. يمنع فك الربط الوصول بالمعرف المباشر فوراً، وتمنع حالة الجامع الموقوف قراءة الولي لأبنائه فيه، مع بقاء بيانات الإدارة لـSuperAdmin.

400 للمدخل غير الصالح أو غياب إقرار العلاقة، و404 لغياب المورد أو نطاقه أو الحساب غير المؤهل، و403 للدور أو إدارة الحساب المشترك المرفوضة، و409 للنسخة القديمة أو اسم دخول مكرر أو وجود ولي حالي. تحفظ الكتابات والتدقيق ذرياً وتعيد التحقق من الدور والجلسة والنطاق تحت القفل. لا ملخصات أو تاريخ تعليمي أو إشعارات ضمن M-03.4؛ يلزم تنسيق الإلغاء الذري للإشعارات قبل M-05 كما في 10.

### تطبيق الطلاب في M-03.3

تبدأ المسارات الإدارية من `/mosques/{mosqueId}/students`، وتتطلب SuperAdmin أو MosqueAdmin مخولاً ضمن جامع فعال. يستطيع SuperAdmin تجهيز طالب في جامع موقوف. الحساب والملف والعضوية الأولى والتدقيق معاملة واحدة.

| الطلب | البيانات | النجاح |
|---|---|---|
| GET base | `page,pageSize,search,isActive,gender,educationLevelId,status,country,sortBy,sortDirection` | قائمة آخر فترة لكل طالب في الجامع |
| POST base | `userName,password,fullName,fatherName,motherName,gender,birthYear,educationLevelId,country?,phoneNumber?` | 201 مع التفاصيل وLocation |
| GET `/{studentId}` | معرّف ملف الطالب | تفاصيل آخر عضوية في الجامع |
| PATCH `/{studentId}` | `version` والحقول المتغيرة المسموحة | التفاصيل والنسخة الحالية |
| DELETE `/{studentId}` | `{"membershipId":"معرف الفترة"}` | 204 وإنهاء الفترة المحددة |
| POST `/{studentId}/reactivate` | `{"membershipId":"آخر فترة منتهية"}` | 201 وفترة جديدة لنفس الجامع |
| GET `/student/profile` | Student الحالي | بياناته وآخر عضوية له |

تحتوي التفاصيل على `id,userId,userName,fullName,fatherName,motherName,gender,birthYear,country,educationLevelId,educationLevelName,isEducationLevelActive,phoneNumber,isActive,createdAt,updatedAt,version,membershipId,mosqueId,status,joinedAt,endedAt`. لا تعرض أسرار الحساب أو entities مباشرة. ينجز StudentMapping التحويل إلى DTO. لا تختار ترويسة أو query معرّف صاحب الملف الذاتي.

الاسم حتى 200 محرف، واسما الأب والأم حتى 100، وكلها مطلوبة وتنظف أطرافها. سنة الميلاد من 1900 حتى السنة الحالية في UTC دون حد عمر أدنى. Country نص اختياري حتى 100 محرف، وGovernorate اختياري حتى 50 محرفاً ويقبل إحدى محافظات سوريا إذا كان البلد سوريا. تغيير البلد إلى بلد آخر يمسح المحافظة. في الموقع يبدأ نموذج الطالب الجديد بسوريا والمحافظة الرقة أو آخر محافظة سورية حفظها المدير لهالجامع في نفس المتصفح. الهاتف اختياري حتى 20؛ الفراغ أو null يمسح الحقل الاختياري. Gender قيمته 1 ذكر أو 2 أنثى عند الإنشاء والفلترة، ولا يغيره PATCH الحالي.

يسمح PATCH بتغيير `fullName,fatherName,motherName,birthYear,country,educationLevelId,userName,phoneNumber`. المفتاح Version مطلوب، نص ConcurrencyStamp من الحساب كما قُرئ، ويقبل null للحساب القديم ذي الختم الفارغ. يتجدد الختم عند أي تعديل فعلي للملف أو الحساب، ويرفض التعديل القديم 409. يحتفظ الحقل الغائب بقيمته، ولا يُمسح الحقل المطلوب بـ null. لا يسمح بتعيين الدور أو الحالة أو الجامع أو المعرفات أو كلمة المرور عبر PATCH.

يختار الإنشاء وتغيير EducationLevelId مستوى فعالاً؛ تعاد 404 للمعرّف غير الموجود و409 للموقوف. يحافظ تعديل الحقول الأخرى على المرجع الحالي حتى لو أوقف المستوى لاحقاً، وتعرض DTO اسمه وحالته الحالية. FK يمنع حذف المستوى المستخدم. تغيير اسم الدخول يلغي الجلسات، وتغيير الهاتف يحتفظ بها. يدعم `PATCH /users/me/phone` الآن Teacher وStudent مع النسخة المقروءة.

تعرض القائمة آخر فترة لكل طالب دون تكراره بعد العودة. Status للعضوية 1 فعال و2 منتهٍ، وIsActive للحساب مستقل عنه؛ غياب فلتر Status يعرض الحالتين. PageSize افتراضياً 30 وأقصاه 100، والفرز `fullName|createdAt` و`asc|desc`، والافتراضي createdAt تنازلي ثم Id. Search ضمن الاسم، وCountry مطابقة نصية بعد Trim. يستخدم زر إضافة طالب للحلقة فلتر unenrolledOnly للحسابات الفعالة من الجنس المطابق وذات العضوية المستمرة. إنشاء طالب من الحلقة يرسل circleId في الطلب نفسه.

يحمل الإنهاء membershipId محدداً، وتكرار إنهاء الفترة نفسها 204 دون التأثير في فترة أحدث. العودة تتطلب آخر فترة منتهية في الجامع نفسه وحساباً فعالاً وعدم وجود عضوية فعالة أخرى، وتنشئ صفاً جديداً؛ تعاد 409 للطلب القديم أو العودة المتزامنة المتعارضة. لا نقل بين الجوامع. يبقى الحساب والملف الذاتي عند انتهاء العضوية.

يعدل مدير الجامع الملف ويدير حساب الطالب عبر مسارات /users القائمة أثناء العضوية الفعالة في جامعه الفعال. لا تمنح العضوية المنتهية إدارة الحساب، ويبقى SuperAdmin مخولاً مركزياً. تعرض القراءة الإدارية آخر فترة منتهية ضمن الجامع، وتمنع الاستعلامات مدير الجامع السابق من بيانات الطالب الحالية إذا وجدت عضوية فعالة في جامع آخر. تقفل الكتابات حساب المنفذ والمستهدف والجامع وتعيد فحص النطاق والحالة بعد القفل. تختار تغييرات التحصيل تحت قفل المستوى نفسه لتنسيقها مع الإيقاف والحذف.

أضيف الأولياء في M-03.4 عبر مساراتهم المستقلة أعلاه؛ الحلقات والتسجيلات والتاريخ التعليمي في M-04 وما بعدها. لا يقبل POST الطالب الحالي حقول CircleId أو الربط بولي، ولا يوفّر حذفاً نهائياً للملف والحساب.

### تطبيق EducationLevels في M-03.1

تحدّث ارتباط الطلاب الفعلي بالقاموس في M-03.3، ويمنع FK حذف المستوى المستخدم.

القاموس مركزي. تسمح القراءة لـ SuperAdmin وMosqueAdmin مع حساب وجلسة فعالين. جميع الكتابات SuperAdmin فقط، مع إعادة التحقق الحي تحت قفل حساب المنفذ داخل المعاملة.

| الطلب | البيانات | النجاح |
|---|---|---|
| GET `/education-levels` | `isActive` اختياري | 200 مصفوفة مباشرة، دون paging |
| GET `/education-levels/permissions` | دون جسم | 200 مع `canWrite` لإضافة القيم وتعديلها |
| POST `/education-levels` | `name,displayOrder`، الترتيب الافتراضي 0 | 201 مع DTO وLocation للقائمة |
| PATCH `/education-levels/{id}` | `version` والحقول المتغيرة من `name,displayOrder` | 200 مع DTO والنسخة الحالية |
| POST `/education-levels/{id}/activate` | `{"version":123}` | 204 |
| POST `/education-levels/{id}/deactivate` | `{"version":123}` | 204 |
| DELETE `/education-levels/{id}` | الجسم `{"version":123}` | 204 |

حقول DTO هي `id,name,displayOrder,isActive,createdAt,updatedAt,version`. المعرف integer موجب، والنسخة عدد uint من xmin. يرتب GET حسب DisplayOrder ثم Id ويعيد القائمة كاملة عند غياب الفلتر. بعد أمر التفعيل أو الإيقاف يقرأ العميل القائمة للحصول على النسخة الجديدة.

يكون المستوى الجديد فعالاً. الاسم مطلوب حتى 100 محرف، تنظف أطرافه بـ Trim فقط، ويمنع تكراره بعد التنظيف. الترتيب من 0 إلى int.MaxValue. يحتفظ الحقل الغائب بقيمته في PATCH، وترفض `null` للاسم والترتيب. لا يسمح الطلب بتعيين Id أو IsActive أو التواريخ أو حقول داخلية. لا يُنشئ التعديل الذي لا يغيّر قيمة فعلية نسخة أو تدقيقاً جديداً.

تعاد 400 للمدخل غير الصالح، و404 للمستوى غير الموجود، و409 للنسخة القديمة أو الاسم المكرر أو مرجع يمنع الحذف. الحذف لغير المستخدم فقط. يُضاف FK الطلاب المانع للحذف في M-03.3. تعود كل الكتابات وتدقيقها عند فشل المعاملة. القيم الأولية الست مثبتة في 03.

## API-05 — الحلقات والمستويات والمواعيد

Base `/mosques/{mosqueId}`.

| Method | Suffix |
|---|---|
| GET/POST | /circle-levels |
| GET/PATCH/DELETE | /circle-levels/{id} |
| POST | /circle-levels/{id}/activate, /circle-levels/{id}/deactivate |
| GET/POST | /circles |
| GET/PATCH/DELETE | /circles/{id} |
| POST | /circles/{id}/activate, /circles/{id}/deactivate |
| GET | /circles/{id}/students, /circles/{id}/summary |
| GET/PUT/DELETE | /circles/{id}/teacher |
| GET | /circles/{id}/teacher-history |
| GET/PUT | /circles/{id}/schedules |

Create circle example: `{name,description,gender,levelId,teacherId,schedules:[{dayOfWeek,startTime,endTime}]}`؛ المستوى والمعلم والجدول يمكن تأجيلها. الحلقة غير المكتملة غير نشطة، التفعيل يتطلب تعيين معلم واحد نشط وموعد أسبوعي واحد على الأقل. تعيين/استبدال المعلم يسجل تعيين جديد ولا يعدل التاريخ، الجنس والجامع متوافقان. اسم فريد ضمن الجامع. إيقاف المستوى يمنع اختياره مستقبلاً ولا يغير الحلقات الحالية. حذف غير مستخدم فقط. PUT schedules يستبدل الجدول كاملاً بطلب واحد؛ السبت 0 حتى الجمعة 6 (ليس C# DayOfWeek)، موعد واحد لكل يوم، نهاية بعد بداية، لا تغير الجلسات التاريخية. إنشاء حلقة مع المعلم والجدول transaction. لا تبق حلقة نشطة دون معلم أو موعد. تغيير المستوى مدقق ولا يغلق تسجيل الطلاب.

### تطبيق مستويات الحلقات في M-04.1

تبدأ المسارات من `/api/v1/mosques/{mosqueId}/circle-levels` وتتيح GET/POST، وGET/PATCH/DELETE على `/{levelId}`، وPOST على `/{levelId}/activate` و`/{levelId}/deactivate`. المعرف UUID. الإدارة والقراءة لـSuperAdmin أو MosqueAdmin بتعيين فعال في جامع فعال؛ يبقى SuperAdmin مخولاً تجهيز مستويات جامع موقوف. يعاد 404 للمورد أو الجامع خارج النطاق، و403 لبقية الأدوار. يفحص النطاق في SQL، ويعاد التحقق من الدور والجلسة والتعيين تحت الأقفال قبل الكتابة.

الإنشاء `{name,description?,displayOrder=0}`، ويحدد الخادم `isActive=true` والتواريخ والمعرف ونطاق الجامع. الاسم مطلوب بعد Trim حتى 100 محرف، والترتيب 0..int.MaxValue. الوصف نص اختياري تنظف أطرافه ويحوّل الفراغ إلى null. فرادة الاسم ضمن الجامع بعد Trim فقط، وفق المقارنة النصية المعتادة في PostgreSQL؛ يجوز الاسم نفسه في جامع آخر. لا قيم أولية مفروضة.

تفاصيل الاستجابة `{id,mosqueId,name,description,displayOrder,isActive,createdAt,updatedAt,version}`. تعيد القائمة مصفوفة مباشرة مرتبة بـdisplayOrder ثم id دون paging، مع فلتر isActive اختياري. يعيد الإنشاء 201 وLocation لمسار التفاصيل. PATCH يحمل version والحقول المراد تغييرها من name/description/displayOrder؛ الغائب يحتفظ بقيمته، وnull يمسح الوصف فقط ويرفض للاسم والترتيب. ترفض الحقول غير المعرفة. يحمل التفعيل والإيقاف وDELETE `{version}`، ويعيد النجاح 204. version رقم uint موجب مرتبط بـxmin؛ القديم يعيد 409، والمفقود أو الصفر يعيد 400. بعد التفعيل أو الإيقاف اقرأ التفاصيل للنسخة الحالية.

لا تدقيق أو نسخة جديدة لطلب لا يغير قيمة فعلية. الحذف لغير المستخدم، وتستكمل حماية المرجع الفعلي للحلقات في M-04.2؛ ليست الحلقات منفذة في M-04.1. إيقاف المستوى يمنع اختياره مستقبلاً عند تنفيذ الحلقات، دون تعديل مراجعها الحالية. الاسم المكرر أو المرجع المانع للحذف يعيدان 409، وتتراجع الكتابة مع تدقيقها عند أي فشل. لا تغييرات على EducationLevels المركزي.

### تطبيق الحلقات والمعلم والمواعيد في M-04.2

الإدارة والقراءة هنا لـSuperAdmin أو MosqueAdmin المخول في الجامع الفعال؛ التجهيز الإداري في الجامع الموقوف متاح لـSuperAdmin. تبدأ المسارات من /api/v1/mosques/{mosqueId}/circles.

| Method | المسار النسبي | النتيجة |
|---|---|---|
| GET/POST | (base) | قائمة مرقمة / إنشاء ذري 201 مع Location للتفاصيل |
| GET/PATCH/DELETE | /{circleId} | تفاصيل / تعديل / حذف مسودة غير مستخدمة |
| POST | /{circleId}/activate أو /deactivate | تفعيل أو إيقاف، 204 |
| GET/PUT/DELETE | /{circleId}/teacher | المعلم الحالي / تعيين أو استبدال / إنهاء التعيين |
| GET | /{circleId}/teacher-history | تاريخ فترات التعيين، paginated |
| GET/PUT | /{circleId}/schedules | قراءة / استبدال الجدول الأسبوعي |

إنشاء الحلقة يقبل {name,description?,gender,levelId?,teacherId?,schedules:[]}؛ يمكن تأجيل المستوى والمعلم والمواعيد. الاسم مطلوب بعد Trim حتى 150 محرفاً وفريد ضمن الجامع، والوصف نص اختياري يصفّر عند null أو الفراغ، والجنس 1 ذكر أو 2 أنثى. يثبت الخادم الجامع والمنفذ والتواريخ والحالة الأولية الموقوفة، حتى إذا اكتملت البيانات. السجلات الثلاثة وتدقيق الإنشاء معاملة واحدة. ترفض الحقول غير المعرفة، ومنها isActive والتواريخ والمنفذ. يجب أن يكون المستوى المختار فعالاً في الجامع نفسه والمعلم بحساب وعضوية فعالين وجنس متوافق.

تفاصيل الحلقة {id,mosqueId,name,description,gender,levelId,isActive,createdAt,updatedAt,version}. تعيد القائمة الغلاف المعتمد page/pageSize/totalCount، بافتراض 1 و30 وحد 100، مع search على الاسم حتى 150 محرفاً وisActive/gender/levelId/teacherId. فلتر المعلم للتعيين الحالي ولو كان حسابه موقوفاً. sortBy=name|createdAt وافتراضه createdAt، وsortDirection=asc|desc وافتراضه desc، ثم id للتعادل. لا أسماء أو بيانات اتصال للطلاب ضمن هذه الدفعة.

يحمل PATCH version والحقول المراد تغييرها من name/description/gender/levelId؛ الغائب يبقى، وnull يمسح الوصف أو المستوى فقط. يرفض تغيير الجنس بعد أول تعيين بـ409، حتى إذا انتهى التعيين. يجوز تغيير المستوى النشط في الجامع دون إغلاق أي تسجيلات مستقبلية، والاحتفاظ بالمستوى الحالي إذا أوقف لاحقاً. يحمل التفعيل والإيقاف وDELETE الجسم {version}. التفعيل يتطلب تعييناً صحيحاً بحساب وعضوية فعالين وموعداً فعالاً واحداً على الأقل، ويعيد غير المكتمل 409. حذف حلقة ذات تاريخ تعيينات مرفوض؛ حذف المسودة غير المستخدمة يزيل مواعيدها الحالية وتدقيقه معها ذرياً، وتمنع FK حذف أي موارد مستخدمة.

GET teacher يعيد {version,teacher:null} للحلقة بلا تعيين، أو teacher={id,teacherId,teacherMosqueId,fullName,isAccountActive,assignedAt,endedAt}. PUT teacher يحمل {version,teacherId} ويعيد 200 بالشكل نفسه؛ نفس المعلم ونفس الفترة والنسخة طلب بلا تغيير. الاستبدال ينهي الفترة الحالية وينشئ فترة جديدة باللحظة نفسها UTC، والعودة لمعلم سابق لا تعيد فتح فترة. DELETE يحمل {version} ويعيد 204، ويوقف الحلقة عند وجود تعيين ينهيه. تاريخ التعيينات يعيد الغلاف المعتمد مع pageSize=30 وحد 100، مرتّباً بـassignedAt تنازلياً ثم id. الأسماء المعادة أسماء الملفات الحالية، وليست snapshot تاريخياً غير موجود في المخطط.

GET schedules يعيد {version,items:[{dayOfWeek,startTime,endTime}]}. PUT يحمل {version,schedules:[...]} ويستبدل الجدول كاملاً؛ صفر حتى سبعة مواعيد، موعد لكل يوم، السبت 0 والجمعة 6، والنهاية بعد البداية ضمن اليوم نفسه. تكتب الأوقات المحلية بصيغة مثل 08:00:00، وتسوّى دقتها إلى microseconds قبل التحقق والمقارنة والتخزين. null للقائمة أو عناصرها غير صالح؛ القائمة الفارغة تمسح المواعيد وتوقف الحلقة. لا تغيّر إعادة الترتيب وحدها أو تكرار البيانات النسخة، ولا تعيد إضافة المواعيد أو المعلم تفعيل الحلقة تلقائياً.

version رقم uint موجب مرتبط بـxmin للحلقة ويغطي بياناتها والتعيينات والمواعيد معاً، بما فيها الإيقاف التلقائي من حساب المعلم أو عضويته. المفقود أو الصفر 400، والقديم 409؛ لا أثر جزئي عند تعارض أو فشل الحفظ أو التدقيق. يعاد فحص الدور والجلسة والتعيين وعضوية المعلم بعد انتظار الأقفال. ينهي إنهاء عضوية المعلم تعييناتها ويوقف حلقاتها في معاملة واحدة؛ يوقف تعطيل حسابه الحلقات مع حفظ التعيينات، وتفعيل الحساب لا يفعلها.

403 للدور المرفوض، و404 للمورد أو المعلم أو المستوى خارج النطاق، و409 للاسم المكرر أو المعلم/المستوى الموقوف أو الجنس غير المتوافق أو الحالة غير المكتملة أو تاريخ يمنع التعديل والحذف. M-04.2 لا توفر /students أو /summary أو قراءات المعلم الذاتية؛ تستكمل في M-04.3 وفق بيانات التسجيل الفعلية. لا جلسات أو سجلات تعليمية أو إشعارات منفذة هنا.

## API-06 — التسجيل والنقل

Base `/mosques/{mosqueId}/students/{studentId}`.

| Method | Suffix |
|---|---|
| GET/POST | /enrollments |
| GET/DELETE | /enrollments/current |
| POST | /transfer |

### تطبيق M-04.3

POST enrollment body `{circleId}`؛ تحقق من عضوية جامع وحساب نشطين، حلقة نشطة بنفس الجامع والجنس، لا تسجيل مفتوح آخر للطالب. يعيد 201 وLocation إلى `/enrollments/current`. Transfer body `{expectedEnrollmentId,targetCircleId,reason?}`؛ المعرفان مطلوبان وغير فارغين والسبب حتى 500 محرف بعد قبول الطول الأصلي. يعيد النقل 200 وفترة جديدة؛ رفض التسجيل المتوقع القديم بـ409. قفل/معاملة: تحقق، إنهاء القديم، حفظه، إنشاء جديد، Audit، commit. للبداية الجديدة والانتهاء القديم الوقت UTC نفسه؛ أي فشل يعيد التغييرين. يمنع النقل لنفس الحلقة الحالية، ولا نقل بين الجوامع. الحقول الزائدة في أجسام الكتابة مرفوضة بـ400.

DELETE current body `{enrollmentId}`، ويعيد 204؛ ينهي فترة الحلقة المحددة فقط، حتى لو توقف الحساب أو الحلقة. تكرار إنهاء القديمة لا يؤثر في فترة أحدث ولا يكتب Audit إضافياً. المورد أو الفترة خارج نطاق الطالب والجامع 404. العودة لحلقة قديمة **دائماً تسجيل جديد**؛ لا إعادة فتح سجل مغلق. لا تقبل الطوابع الزمنية أو المنفذ من العميل. إيقاف الحساب أو الحلقة يحفظ التسجيل، وإنهاء عضوية الجامع يغلقه في المعاملة نفسها. إعادة العضوية لا تعيد تسجيل الحلقة.

GET current يعيد `{enrollment:null}` إذا كان الطالب ذا عضوية معروفة في الجامع دون تسجيل حالي. GET enrollments يعيد `{items,page,pageSize,totalCount,totalPages,hasNextPage,hasPreviousPage}`؛ الافتراضي page=1 وpageSize=30 والحد 100، والأحدث EnrolledAt ثم Id. يتضمن تاريخ الفترات الحالية والمنتهية عبر عضويات الطالب في الجامع المطلوب، ولا يمنح الوصول لبيانات حسابه خارج النطاق. EnrollmentDetails: `id,studentId,membershipId,mosqueId,mosqueName,circleId,circleName,isCircleActive,isMosqueActive,enrolledAt,endedAt` دون بيانات حساب أو منفذين داخليين.

قراءات الإدارة التالية تحت `/api/v1/mosques/{mosqueId}` لـSuperAdmin والمدير المخول، مع no-store:

| GET | الاستجابة |
|---|---|
| `/circles/{circleId}/students` | roster paginated، search حتى 150 محرفاً، الاسم ثم StudentId |
| `/circles/{circleId}/summary` | `{circleId,currentEnrollmentCount,endedEnrollmentCount}` |
| `/teachers/{teacherId}/circles` | فترات التعيين الحالية بعضوية غير منتهية |
| `/teachers/{teacherId}/history` | بيانات جميع فترات تعيين المعلم في الجامع، دون سجلات طلاب |

حقول roster فقط: `studentId,membershipId,enrollmentId,fullName,gender,birthYear,educationLevelName,isAccountActive,enrolledAt`. تعرض التسجيلات المفتوحة لعضويات فعالة، بما فيها الحسابات الموقوفة مع العلم false. الملخص يعد EndedAt فقط، ولا يستبعد الحساب الموقوف. لا إحصاءات تعليمية في هذه الاستجابة.

| الدور | GET تحت `/api/v1` | القراءة |
|---|---|---|
| Teacher | `/teacher/circles` | تعييناته الحالية في جامع فعال وعضوية غير منتهية، بما فيها الحلقة الموقوفة |
| Teacher | `/teacher/circle-history` | بيانات فترات تعيينه وحده الحالية والمنتهية، حتى بعد انتهاء آخر عضوية |
| Teacher | `/teacher/schedules` | المواعيد الفعالة لتعييناته الحالية؛ paginated بترتيب الجامع والحلقة واليوم |
| Teacher | `/teacher/circles/{circleId}/students` | roster محدود للحلقة التي يديرها حالياً فقط؛ 404 للمعلم السابق أو الأجنبي |
| Student | `/student/circle` | `{enrollment,teacherId,teacherName,schedules}` لتسجيله الحالي في جامع فعال |
| Student | `/student/enrollments` | بيانات فترات تسجيله وحده، paginated |

عند عدم وجود تسجيل ذاتي حالي تعاد قيم enrollment وteacherId وteacherName بـnull ومصفوفة schedules فارغة. كل schedule هو `dayOfWeek,startTime,endTime`. تظهر الحلقة الموقوفة مع حالتها. بيانات TeacherCircleDetails: `assignmentId,membershipId,circleId,circleName,gender,levelId,isCircleActive,mosqueId,mosqueName,isMosqueActive,assignedAt,endedAt`. TeacherScheduleDetails: `circleId,circleName,mosqueId,mosqueName,isCircleActive,dayOfWeek,startTime,endTime`. تستعمل قوائم المعلم والأرشيف ترقيم الصفحات نفسه، وترتب التعيينات بالأحدث ثم AssignmentId. الحساب والجلسة فعالان دائماً؛ انتهاء آخر عضوية لا يوقف الحساب. metadata التاريخ لا تمنح قائمة الطلاب أو سجلاتهم التعليمية، وتثبت صلاحيات الأخيرة في M-05.

تضيف قراءات أبناء الولي القائمة `circleId,circleName,isCircleActive` nullable إلى DTO الطفل، من التسجيل المفتوح للعضوية الحالية فقط. يتغير الظهور بعد النقل دون تغيير ربط الولي أو بيانات الدخول. فك الربط يحجب الطفل فوراً. لا مسار إداري جديد ولا إحصاءات أبناء وهمية.

تُكمل M-04.3 عقد إنشاء الطالب في API-04: يقبل POST `/mosques/{mosqueId}/students` الحقل الاختياري `circleId`. غيابه أو null ينشئ الطالب دون حلقة. وجوده يطبق قواعد التسجيل نفسها بعد إنشاء الحساب والملف والعضوية ضمن **المعاملة نفسها** ودون UoW متداخلة؛ أي فشل يرجع الحساب والدور والملف والعضوية والتسجيل والتدقيق معاً. يبقى الرد StudentDetails مع 201 وLocation إلى ملف الطالب، ويُقرأ التسجيل عبر `/enrollments/current`. GUID فارغ أو غير صالح 400، حلقة غير موجودة أو أجنبية 404، وحلقة موقوفة أو جنس غير متوافق 409.

تقبل GET قائمة الطلاب `circleId` للحلقة الحالية و`levelId` لمستواها الحالي، مع search/isActive/gender/educationLevelId/status/country والفرز والترقيم الموجودين. تطبق الفلاتر في SQL قبل العد والترقيم وتستهدف التسجيل المفتوح للعضوية المعروضة فقط؛ لا مطابقة لفترة تسجيل قديمة. تبقى الحلقة أو حساب الطالب الموقوفان ضمن الفلتر ما دام التسجيل مفتوحاً. معرّف حلقة أو مستوى خارج الجامع ينتج قائمة فارغة دون كشف البيانات، وGUID الفارغ أو غير الصالح 400. لا تغييرات على شكل StudentDetails القائم.

## API-07 — التسميع والمراجعة والواجبات

Base `/mosques/{mosqueId}/students/{studentId}`.

| Method | Suffix |
|---|---|
| GET/POST | /recitations, /revisions, /homeworks |
| GET/PATCH/DELETE | /recitations/{id}, /revisions/{id}, /homeworks/{id} |

Recitation body مثال:
```json
{"juzNumber":2,"fromPage":22,"toPage":25,"rating":3,"notes":"تسميع جيد"}
```
`recitationAt` اختياري للتاريخ الفعلي؛ الافتراضي تلقائي (الواجهة تعرض الوقت الحالي، الخادم يثبت الوقت عند غياب القيمة)، يمكن تعديله لتسجيل سابق ضمن التسجيل المفتوح وفترة التعيين المسموح بها؛ لا مستقبل. `createdAt` مستقل من الخادم. نفس الآلية للمراجعة/الاختبار (revisionAt/examinationAt). حفظ التعديلات بالتدقيق. الباك إند يحدد enrollment/assignment/actor، لا يثق بقيم العميل. المدير ينشئ أو يعدل نيابة عن المعلم المخول مع حفظ النسبة للمعلم الأصلي. المراجعة `revisionText,notes,rating`، والتقييم اختياري من 1 إلى 4 مثل أسماء تقييم التسميع. يمكن مسحه بتمرير null، وتظل الصفحات ضمن إحصاء المراجعة حسب القاعدة القائمة. الواجب `description,dueDate` اختياريان؛ لا حالة إكمال. نطاق واحد متصل ضمن جزء واحد، العدد ToPage-FromPage+1، عدة سجلات يومياً حتى للنطاق نفسه (لا unique على الصفحات). اعتمد مصحف المدينة برواية حفص في M-05.1، 604 صفحات و30 جزءاً وفق [خريطة الحدود](03_Database_Design_AR.md#مرجع-المصحف-المعتمد-في-m-051). DELETE soft، السجل المغلق قراءة فقط. filters date/enrollment/pagination ضمن النطاق. Audit + notification/outbox في نفس transaction.

M-05.1 تنفذ مرجع الحدود والتحقق المشترك داخل BS فقط؛ لا تضيف endpoints ولا تفعل عمليات السجلات التعليمية. يقبل التحقق جزءاً 1..30 ونطاقاً مرتباً ضمن حدوده. الصفحة المشتركة بين جزأين تقبل لأي منهما حسب القرار المعتمد؛ مثلاً 121 وحدها صحيحة للجزأين 6 و7، بينما 121..122 مرفوضة للجزء 6. تعاد النطاقات غير الصحيحة كأخطاء مدخلات عند دمج الخدمة مع endpoints التعليمية في دفعاتها. لا حقل تقييم رقمي جديد ولا اعتماد لتواريخ أو صلاحيات غير محسومة من هذه الدفعة.

Personal GET `/student/recitations`, `/student/revisions`, `/student/homeworks`, `/guardian/children/{id}/recitations`, `/guardian/children/{id}/revisions`, `/guardian/children/{id}/homeworks`.

### عقد التسميع المنفذ في M-05.3

تنفّذ مسارات recitations المذكورة أعلاه فقط للمسؤولين والمعلم، وGET القائمة والتفاصيل الذاتية `/student/recitations/{id}` و`/guardian/children/{studentId}/recitations/{id}`. تضيف الدفعة ستة مسارات وتسع عمليات HTTP، ليصبح مجموع مسارات OpenAPI المنفذة 72. المراجعة والواجبات وملخصاتهما لدفعتها التالية، وصندوق الإشعارات والإرسال في M-07.

إنشاء التسميع يقبل juzNumber/fromPage/toPage/rating الإلزامية وrecitationAt/notes الاختيارية فقط، ويرفض الحقول غير المعرفة. التقييم 1 ممتاز و2 جيد جداً و3 جيد و4 بحاجة لإعادة. الملاحظات حتى 10,000 محرف قبل Trim، والفراغ يتحول إلى null. recitationAt غائب أو null في الإنشاء يعني وقت الخادم. عند إرساله يلزم ISO 8601 كامل مع Z أو offset صريح؛ لا تاريخ منفرد أو وقت بلا منطقة. يحول إلى UTC بدقة ميكروثانية ولا يقبل المستقبل أو وقتاً قبل بداية التسجيل أو التعيين أو العضويتين. يطبّق مرجع الصفحات المعتمد. إنشاء ناجح 201 وLocation إلى التفاصيل.

Details: `id,studentId,studentName,mosqueId,circleId,circleName,enrollmentId,assignmentId,teacherId,teacherName,recitationAt,juzNumber,fromPage,toPage,pageCount,rating,memorizationText,recitationText,notes,createdAt,updatedAt,isClosed,version`. معرّفات التسجيل والتعيين والمعلم من الخادم وتبقى ثابتة، والمنفذ الإداري محفوظ في Audit. version رقم uint موجب من xmin؛ ليست ConcurrencyStamp النصية لحساب الطالب. لا تكشف DTO معرّفات المستخدمين أو جهات الاتصال. isClosed تعني انتهاء التسجيل أو التعيين أو إحدى العضويتين، والإيقاف المؤقت يمنع الكتابة دون إغلاق الفترة.

PATCH يحمل version والحقول المراد تغييرها من حقول الإنشاء فقط. يجب تحديد rating عند تعديل سجل قديم دون تقييم، ويرفض null. يبقى memorizationText وrecitationText للقراءة التاريخية فقط. الغائب يحتفظ بقيمته، وnull يمسح النص الاختياري ويرفض للجزء والصفحات والوقت. المفقود أو الصفر للنسخة 400، والقديم 409؛ يعاد 200 بالتفاصيل الحالية. لا تغيّر PATCH بلا تغيير فعلي النسخة أو UpdatedAt ولا يولد Audit أو إشعاراً. DELETE يحمل `{version}` ويعيد 204، ويضع DeletedAt والمنفذ دون حذف الصف. تكراره على السجل المحذوف المخوّل يعيد 204 دون حدث جديد حتى بالنسخة السابقة؛ تظل النسخة الموجبة مطلوبة. GET وPATCH للمحذوف 404. السجل المغلق 409 عند محاولة إدارته؛ معلم غير صاحب السجل 403 إن كان يملك قراءته، وخارج النطاق 404.

GET القائمة يقبل page=1 وpageSize=30 حتى 100 وenrollmentId وfromDate/toDate. التواريخ بنفس صيغة ISO الصريحة، والمدة من البداية شاملة إلى النهاية غير شاملة؛ البداية يجب أن تسبق النهاية عند إرسالهما. GUID فارغ أو ترقيم غير صالح أو overflow يعيد 400. تطبق الفلاتر داخل SQL قبل العد والترقيم؛ الترتيب recitationAt تنازلياً ثم createdAt تنازلياً عند تساوي التوقيت ثم id تصاعدياً. الرد `{items,totalCount,page,pageSize,totalPages,hasNextPage,hasPreviousPage}`، وعناصره حقول المصدر والأسماء والنطاق والعدد وrating وisClosed وversion فقط دون النصوص الثلاثة أو حقول التعديل؛ لا تحميل النصوص في استعلام القائمة. كل القراءات no-store وتستبعد المحذوف منطقياً.

النطاق والقراءة التاريخية وشروط الكتابة وفق اعتماد M-05.3 في 07. لا يختار العميل الطالب الذاتي أو الولي أو المستلم عبر query. تحفظ العملية مع Audit (48/49/50) وNotification (1/2/3) وOutbox ضمن معاملة واحدة؛ لا أثر جزئي عند الفشل. الإشعار لا ينسخ نصوص السجل، ولا إرسال FCM داخل الطلب.

### عقد المراجعة والواجبات والملخص المنفذ في M-05.4

تنفذ المراجعة والواجبات GET/POST للقائمة وGET/PATCH/DELETE للتفاصيل ضمن بادئة الطالب الإدارية في API-07، وGET القائمة والتفاصيل `/{id}` ضمن `/student/revisions` و`/student/homeworks` و`/guardian/children/{studentId}/revisions` و`/guardian/children/{studentId}/homeworks`. نفس أدوار التعليم وقواعد المصدر والكتابة والإغلاق والقراءة التاريخية في 07. أضيفت 12 مساراً للميزتين وثلاثة للملخص، ليصبح OpenAPI المنفذ **87 مساراً**. الكتابة 201 وLocation أو 200 للتعديل أو 204 للحذف؛ الأخطاء 400/401/403/404/409 وفق القواعد السابقة.

إنشاء المراجعة: `juzNumber,fromPage,toPage` إلزامية، و`revisionAt,revisionText,notes` اختيارية. غياب وقت المراجعة أو null في الإنشاء يعني وقت الخادم، والإرسال ISO 8601 كامل مع Z أو offset صريح، ثم UTC بدقة ميكروثانية، ضمن التسجيل والتعيين والعضويتين ودون مستقبل. إنشاء الواجب: `juzNumber,fromPage,toPage` إلزامية، و`description,dueDate` اختيارية. DueDate تاريخ فقط YYYY-MM-DD يقبل الماضي والحاضر والمستقبل دون منطقة زمنية، ووقت إنشاء الواجب CreatedAt من الخادم؛ لا homeworkAt أو حالة إنجاز أو إشعار تأخير. النصوص حتى 10,000 وحدة UTF-16 قبل Trim، والفراغ يصير null. ترفض الحقول غير المعرفة ومعرّفات المصدر والمنفذ من العميل.

PATCH يحمل version الرقمية الموجبة من xmin والحقول المراد تغييرها من حقول الإنشاء فقط. الغائب يحتفظ بالقيمة، وnull يمسح النصوص وDueDate ويرفض للجزء والصفحات وRevisionAt. غياب النسخة أو الصفر 400 والقديمة 409. تعديل بلا أثر لا يغيّر UpdatedAt أو النسخة أو الأحداث. DELETE يحمل `{version}` ويحذف منطقياً؛ التكرار المخوّل 204 دون حدث إضافي، وGET/PATCH للمحذوف 404. تحفظ النسبة الأصلية ويحفظ المنفذ الإداري الفعلي في Audit، ولا تعديل أو حذف لسجل مغلق.

RevisionDetails تحمل بيانات المصدر والأسماء نفسها في تفاصيل التسميع، مع `revisionAt,juzNumber,fromPage,toPage,pageCount,revisionText,notes,createdAt,updatedAt,isClosed,version`، دون memorizationText. HomeworkDetails تحمل بيانات المصدر والأسماء و`juzNumber,fromPage,toPage,pageCount,description,dueDate,createdAt,updatedAt,isClosed,version`، دون وقت وقوع قابل للتعديل. القائمة تستخدم ملخصاً دون النصوص، وتضيف DueDate للواجب؛ الترتيب RevisionAt أو CreatedAt للواجب تنازلياً ثم Id تصاعدياً. ترقيم الصفحة 1 وحجمها 30 حتى 100، وفلاتر enrollmentId/fromDate/toDate بنفس قواعد التسميع: من شامل إلى غير شامل. تاريخ فلترة الواجب هو CreatedAt، لا DueDate. تقيد SQL قبل العد والترقيم ولا تحمل نصوص السجل في استعلام القائمة. كل القراءات no-store.

ملخص الطالب: GET `/mosques/{mosqueId}/students/{studentId}/summary` للمسؤولين والمعلم المخوّل، و`/student/summary` للطالب الذاتي، و`/guardian/children/{studentId}/summary` للولي المرتبط حالياً. يقبل enrollmentId/fromDate/toDate دون paging، ويرفض GUID الفارغ أو التواريخ غير الصريحة أو الفترة غير الصالحة. لا يغير query هوية الطالب الذاتي. الشكل `{studentId,mosqueId,recitations:{recordCount,totalPages,uniquePages},revisions:{recordCount,totalPages,uniquePages},homeworks:{recordCount,totalPages}}`. MosqueId قابل لـnull في المسارات الذاتية. العد على غير المحذوف فقط ضمن صلاحية القارئ؛ الأصفار عند غياب البيانات المسموحة، و404 عند غياب نطاق المورد الإداري أو ارتباط الابن. إجمالي الصفحات يشمل التكرار، والمختلفة distinct رقم الصفحة حتى لو كانت مشتركة بين جزأين، ولكل نوع حساب مستقل. في التسميع وحده يحسب recordCount جميع المحاولات، ويشترط totalPages وuniquePages أن يكون rating بين 1 و3. لا تسقط محاولة فاشلة نجاحاً سابقاً، وتُحتسب صفحات الإعادة الناجحة وحدها. نفس القاعدة للتقارير والتصدير. يتم التجميع في SQL دون تحميل النصوص ودون استعلام لكل سجل.

تستخدم الميزات الثلاث الآن EducationAccess وEducationQueries وEducationContextRepository المشتركة دون اعتماد ميزة على التسميع. نُقلت عقود query/version ومحوّل الوقت المشتركة إلى API/Features/Education، ونماذج القارئ والفلاتر وبيانات العلاقات إلى Data/Features/Education/Models؛ تبقى السجلات وDTO وعمليات المستودع الخاصة بكل ميزة منفصلة. المراجعة Audit 51..53 وإشعارات 4..6، والواجب Audit 54..56 وإشعارات 7..9، كلها ضمن معاملة العملية، والإرسال النهائي في M-07.

## API-08 — الحضور

Base `/mosques/{mosqueId}/circles/{circleId}`.

| Method | Suffix |
|---|---|
| GET | /sessions |
| GET | /attendance?date=YYYY-MM-DD |
| PATCH | /attendance?date=YYYY-MM-DD |
| GET | /attendance/summary |

API-14 صحح PUT إلى PATCH لأن الحفظ جزئي؛ مثال body `{students:[{studentId,status,notes,version}]}`، version للسجل الموجود، آلية إدراج concurrent absent row تُختبر. ينشأ CircleSession تلقائياً عند أول حفظ (جلسة واحدة في اليوم). تحقق من التسجيل في تاريخ الجلسة والمعلم والصلاحية؛ لا حضور خارج الحلقة ولا تعديل سجل مغلق. الحالات 1 حاضر،2 غائب،3 بعذر؛ غير مسجل غياب حالة وليس enum رابعاً. يمكن إرسال بعض الطلاب فقط، لا حذف أو تعديل غير المرسلين. transaction واحدة. لا إشعار للحضور الاعتيادي، إشعار للغياب بنوعيه، عدم إعادة إرسال إذا لم تتغير الحالة. تصحيح غياب إلى حضور أو تبديل نوع الغياب يولد إشعاراً تصحيحياً؛ تعديل الملاحظات فقط لا يولد إشعاراً، وفق NOT-01. لا غياب تلقائي لغير المسجل.

GET `/student/attendance`, `/student/attendance/summary`, `/guardian/children/{id}/attendance`, `/guardian/children/{id}/attendance/summary`، filter date/status.

## API-09 — الاختبارات

Base `/mosques/{mosqueId}/students/{studentId}`.

GET/POST `/examinations`، GET/PUT/DELETE `/examinations/{id}`. اختبار مستقل لكل طالب لا bulk ولا templates. أسئلة مع الاختبار في نفس الطلب والمعاملة؛ مثال:
```json
{"title":"اختبار الجزء الثاني","examinationAt":"2026-12-13T14:00:00Z","result":1,"notes":"جيد","questions":[{"questionNumber":1,"questionText":null,"maxScore":30,"obtainedScore":25,"notes":null},{"questionNumber":2,"questionText":null,"maxScore":70,"obtainedScore":60,"notes":null}]}
```
سؤال واحد على الأقل، ترتيب فريد، عند الحفظ الدرجة العظمى والمحصلة إلزاميتان وصحيحتان. العظمى من 1 إلى 999999 والمحصلة من صفر إلى العظمى. النسبة من مجموع المحصّلات والدرجات العظمى. تُقرأ الاختبارات القديمة بعلاماتها الأصلية. النتيجة 1 ناجح / 2 راسب يحددها المعلم يدوياً. وقت تلقائي قابل للتعديل حسب القواعد. عدة اختبارات يومياً. PUT يستبدل تفاصيل الاختبار والأسئلة مع version لجذر الاختبار يتغير حتى لو تغير سؤال فقط. soft delete وحماية التاريخ. GET `/student/examinations`, `/student/examinations/{id}`, `/guardian/children/{id}/examinations`, `/guardian/children/{id}/examinations/{examId}`. filters date/result.

### عقد الاختبارات المنفذ في M-06.2

تنفذ المسارات أعلاه للمسؤولين والمعلم، والقراءات الذاتية للطالب والولي. أضيفت ستة مسارات وتسع عمليات HTTP. الكتابة 201 وLocation أو 200 للتعديل أو 204 للحذف؛ الأخطاء 400/401/403/404/409 وفق قواعد التعليم السابقة.

الإنشاء يقبل `title,result,questions` الإلزامية و`examinationAt,notes` الاختيارية فقط، ويرفض الحقول غير المعرفة. العنوان مطلوب حتى 200 محرف بعد Trim. النصوص الاختيارية حتى 10,000. سؤال واحد على الأقل وحتى 100، و`questionNumber >= 1` فريد داخل الاختبار. غياب وقت الاختبار أو null في الإنشاء يعني وقت الخادم. عند إرساله يلزم ISO 8601 كامل مع Z أو offset صريح، ثم UTC بدقة ميكروثانية، ضمن التسجيل والتعيين والعضويتين ودون مستقبل.

PUT يحمل `version` والحقول الكاملة `title,examinationAt,result,notes,questions` ويستبدل الأسئلة بحذفها الفعلي ثم إدراج المجموعة الجديدة. أي تغيير فعلي بما فيه الأسئلة وحدها يحدّث جذر الاختبار ويرفع xmin. التعديل بلا أثر لا يغيّر النسخة أو الأحداث. DELETE يحمل `{version}` ويحذف منطقياً؛ التكرار المخوّل 204 دون حدث إضافي. GET للمحذوف 404. النسبة `percentage` محسوبة من الأسئلة المعلّمة فقط وnull إن لم توجد علامات. القائمة لا تحمل نصوص الأسئلة. الفلاتر `enrollmentId/fromDate/toDate/result` مع ترقيم 30/100. Audit 61/62/63 وإشعارات 10/11/12 ضمن معاملة العملية، دون FCM. ملخص الطالب لا يشمل الاختبارات.

## API-10 — الإشعارات والأجهزة

تطبيق M-05.2 يجهز Notifications/UserDevices/NotificationOutbox وخدمة الحفظ الداخلية وإلغاء المهام مع فك الربط والجلسات فقط. لا يضيف أياً من endpoints هذا القسم، ولا تسجيل أجهزة عبر HTTP أو صندوق إشعارات أو عامل أو FCM أو تنظيف؛ تبقى لمقترح M-07. لم تضف M-05.2 مسارات؛ أصبح المجموع 72 مع التسميع في M-05.3. أنواع DB المعتمدة 1..14 في 03، وحالات Outbox من 1 إلى 5؛ تثبت صيغة DTO type النهائية مع endpoint قبل الواجهة دون تغيير هذه الأرقام. لا يوجد endpoint لقبول أحداث أو مستلمين أو محتوى إشعار من العميل.

GET `/notifications`, `/notifications/{id}`, `/notifications/unread-count`; PATCH `/notifications/{id}/read`, `/notifications/read-all`. Filters type/student/read/date/page. DTO `{id,type,title,body,studentId,mosqueId,entityId,createdAt,readAt}`؛ type مثال recitation_created، وأرقام DB مثبتة في M-05.2 كما في 03. قراءة مشتركة بين الأجهزة، تحقق المستلم واستمرار فترة الارتباط الأصلية في كل عمليات القراءة والعداد وread-all وحتى عند فتح الرابط؛ لا إحياء عند إعادة الربط (NOT-01). لا حذف يدوي؛ retention 3 أشهر تقويمية UTC من الإنشاء بغض النظر عن القراءة؛ استبعاد المنتهي من جميع عمليات الإشعارات قبل الحذف، cleanup يومياً وعند بدء التطبيق على دفعات حتى 500 إشعار ومهامه المرتبطة دون حذف السجل التعليمي.

PUT `/devices/current` `{fid}`، DELETE `/devices/current`. userId/sessionId/platform موثوقة من المصادقة/الجلسة لا من body. FCM push عام على شاشة القفل، التفاصيل من API بعد التحقق. worker + outbox لكل جهاز؛ لا SignalR أو polling زائد. claim/lease معتمدان في NOT-03.B؛ retry/backoff معتمدة في NOT-04 (5 محاولات، عمر أقصى 60 دقيقة لمحاولات push، لا تأثير على الإشعار الداخلي)؛ ملكية وجهة التسجيل معتمدة في NOT-05 (Guardian فقط، تسجيل فعال واحد لكل جلسة، PUT idempotent عند تطابق FID والجلسة، DELETE يعطل التسجيل ويلغي مهامه غير المكتملة، لا FID في response)؛ تصحيح الغياب معتمد في NOT-01.

### عقد صندوق الإشعارات المنفذ في M-07.1

تنفذ مسارات القراءة والقراءة فقط للولي: GET `/notifications` و`/notifications/unread-count` و`/notifications/{id}`، وPATCH `/notifications/{id}/read` و`/notifications/read-all`. لا تسجيل أجهزة ولا عامل ولا FCM ولا تنظيف في هذه الدفعة. القائمة مرقمة 30/100، والفلاتر `type,studentId,read,fromDate,toDate`، والترتيب CreatedAt تنازلياً ثم Id. `type` نص ثابت مثل `recitation_created` ويقابل أرقام DB 1..14. GET التفاصيل لا يغيّر ReadAt. PATCH read يعيد التفاصيل ويحفظ أول ReadAt، والتكرار لا يغيّره. read-all يعيد 204. الإشعار ظاهر فقط للمستلم الحالي وارتباطه الأصلي غير المنتهي وقبل مرور ثلاثة أشهر تقويمية UTC من CreatedAt. فك الربط يحجب فوراً، وإعادة الربط لا تحيي الفترة السابقة. الأدوار الأخرى 403، والمفقود أو غير المخول أو المنتهي 404. كل القراءات no-store.

### عقد العامل والتنظيف المنفذ في M-07.3

لا مسارات HTTP جديدة. العامل يحجز مهمة Outbox، يتحقق من الأهلية، ويرسل Push عاماً عبر Firebase Admin. غياب الإعداد لا يوقف API. التنظيف اليومي وعند بدء التشغيل يحذف الإشعارات التي بلغت CreatedAt UTC + ثلاثة أشهر مع مهامها، دون حذف السجل التعليمي.

### عقد تسجيل الأجهزة المنفذ في M-07.2

PUT وDELETE `/devices/current` لـ Guardian فقط. PUT يحمل `{fid}` ويرفض الحقول غير المعروفة. النجاح 204 بلا جسم وبلا FID. نفس FID والتسجيل الفعال يحدّث `LastSeenAt` فقط. تغير FID أو انتقاله يعطّل التسجيل السابق ويمسح FID ويلغي Pending/Processing ثم ينشئ تسجيلاً جديداً. DELETE يعطّل تسجيل الجلسة الحالية ويلغي مهامها غير المكتملة، والتكرار المخوّل 204. FID فارغ 400، والجلسة غير الصالحة 401، وغير Guardian 403. لا عامل ولا FCM ولا تنظيف في هذه الدفعة.

## API-11 — المكتبة

Public GET `/library/categories`, `/library/categories/{id}/contents`, `/library/contents`, `/library/contents/{id}`, `/library/contents/{id}/sections`, `/library/sections/{id}`, `/library/attachments/{id}`؛ منشور فقط (category active)، search/filter، بدون تسجيل دخول.

Admin base `/admin/library` حصراً SuperAdmin:

| Method | Suffix |
|---|---|
| GET/POST | /categories |
| PATCH/DELETE | /categories/{id} |
| GET/POST | /contents |
| GET/PATCH/DELETE | /contents/{id} |
| POST | /contents/{id}/publish, /contents/{id}/unpublish |
| GET/POST | /contents/{id}/sections |
| PATCH/DELETE | /sections/{id} |
| PUT | /contents/{id}/sections/order |
| POST | /sections/{id}/attachments |
| DELETE | /attachments/{id} |
| PUT | /sections/{id}/attachments/order |

إعادة ترتيب جماعية. التصنيف غير المستخدم فقط يحذف. نص/صوت/صورة، no video. Streaming/Range للصوت، لا تخزين bytes في DB، حماية unpublished، تشغيل داخل التطبيق دون تنزيل رسمي أو offline (ليس منعاً تقنياً لحفظ ملف عام). عقود رفع الصور وأحجامها في File Storage.

## API-12 — التقارير

Base `/mosques/{mosqueId}/reports`: GET `/overview`, `/students`, `/teachers`, `/circles`, `/attendance`, `/recitations`, `/revisions`, `/examinations`. GET `/{reportType}/export?format=pdf|xlsx` للتقارير المدعومة. Filters date/circle/teacher/student/level حسب التقرير؛ تقارير الطالب الفردية تشمل التاريخ والواجب والاختبارات. عقود القراءة الفردية/المعلم التفصيلية تستكمل دون تغيير الصلاحيات. SuperAdmin والمدير والمعلم تصدير ضمن النطاق، الطالب والولي عرض فقط، الزائر لا. تجميع DB SUM/COUNT/GROUP BY، exclude soft deleted، لا جداول aggregation/Redis/async export في MVP دون قياس. حدود الحجم تحدد قبل الإنتاج. يُعرض عدد الحضور والغياب والغياب بعذر كل على حدة. لا يُحتسب غير المسجّل غائباً. الصفحات المسمعة مجموع النطاقات، الفريدة distinct؛ لا استنتاج إتقان. تظهر أعداد الاختبارات الناجحة والراسبة. المستوى الحالي للحلقة في التقارير لا snapshot تاريخي. افصل عد الطلاب أعضاء الجامع عن المسجلين بحلقات (تعريف المؤشر النهائي في 09).

## API-13 — Audit

ضمن `/api/v1`، يقرأ مدير النظام `GET /audit-logs` و`GET /audit-logs/{id}`. يعمل المساران أيضاً تحت `/mosques/{mosqueId}` لمدير النظام ومدير الجامع بتعيين سارٍ وجامع فعّال. طلب سجل خارج نطاق الجامع يعيد 404. النطاق العام يتطلب مدير النظام.

تقبل القائمة `userId` و`actorName` و`studentId` و`studentName` و`action` و`entityType` و`entityId` و`fromDate` و`toDate` و`page` و`pageSize` (1–100). تقبل القائمة العامة أيضاً `mosqueId`. التاريخان شاملان بتوقيت دمشق. البحث بجزء من الاسم المحفوظ، وللطالب أيضاً باسمه الحالي عند السماح به. يرتب الخادم حسب CreatedAt ثم Id تنازلياً.

النتيجة `items, totalCount, page, pageSize`. معرّف السجل نص عشري لحفظ دقة bigint. التفاصيل `entry, oldValues, newValues` حسب قائمة الحقول المسموحة. لا IP أو أسرار في الرد ولا تخزين مؤقت. لا توجد مسارات كتابة أو حذف للسجل. تُحفظ كل عملية وتدقيقها في معاملة واحدة ولا تنشئ القراءة حدثاً جديداً. سياسة الأرشفة والاحتفاظ قبل الإنتاج.

## API-14 — المراجعة المعتمدة

1. PATCH الحضور بدلاً من PUT للحفظ الجزئي.
2. إضافة EducationLevels endpoints وإدارة مركزية.
3. تعطيل زر الحفظ أثناء الطلب، عدم auto-retry لإنشاء غامض، قيود DB حيث ممكن، expected enrollment للنقل، دراسة Idempotency Keys عند التنفيذ عند الحاجة. لا منع تكرار تسميع حقيقي.
4. PUT/DELETE teacher photo مع حماية الحساب المشترك.
5. version للتعديل، 409 للتعارض، اختبار concurrency للأسئلة والحضور. 

هذه التصحيحات اعتمدها صاحب المشروع. باقي التفاصيل في 09 وليست نقصاً يجب ملؤه بافتراضات صامتة. لا يُعد هذا الملف OpenAPI schema كاملاً أو API عاملاً. الخطوة التالية Notification Design.

## تحديث NOT-02 (معتمد)
فتح تفاصيل الإشعار المخول أولاً، ثم PATCH read عند نجاح عرض التفاصيل؛ GET والقائمة ووصول push لا تغير ReadAt. الانتقال للسجل متاح فقط إن كان موجوداً وغير محذوف ومخولاً. FCM Payload وفق 10.

## تحديث NOT-03.A (معتمد)
العمليات التعليمية تحفظ التغييرات الفعلية وAudit والإشعارات والمهام المطلوبة ذرياً. لا ينتظر HTTP Request قبول FCM؛ الاستجابة بعد نجاح commit، وفشل حفظ سجل مطلوب يفشل المعاملة. لا تغيير في مسارات API أو DTOs أو صلاحياتها. Batch Queries للعمليات الجماعية، ومعالجة الإرسال في العامل المستضاف ضمن التطبيق.

## تحديث NOT-03.B (معتمد)
لا endpoints أو DTO جديدة؛ Polling 10s هو استطلاع العامل الداخلي لـ PostgreSQL عند خلو الطابور، وليس polling من Flutter أو Angular. الحالة Accepted داخل Outbox لا تعني الوصول أو القراءة. التفاصيل في 10.

## تحديث NOT-03.C (معتمد)
لا مسارات أو DTO جديدة؛ StudentGuardianId حقل داخلي لا يحتاج العميل لإرساله. يطبق شرط الارتباط الأصلي الفعال وتطابق الطالب والمستلم على GET list/detail/unread-count وPATCH read/read-all في الاستعلام نفسه. عملية unlink تلغي Pending/Processing جماعياً وتكتب Audit مع إنهاء الارتباط ذرياً؛ إعادة الربط بسجل جديد. فتح السجل التعليمي يخضع لصلاحياته الخاصة. FCM الجاري قد يصل عاماً بلا تفاصيل بعد السحب؛ API يمنع الوصول الجديد غير المخول.

## تحديث NOT-05
FID بدلاً من FCM Token؛ لا تغيير في المسارات أو مصدر الهوية. رفض تسجيل جهاز من غير Guardian؛ فشل تسجيل Push لا يفشل الدخول. تغيير الحساب أو الجلسة أو FID ينشئ تسجيل جهاز جديد دون نقل مهام قديمة. تفاصيل 10؛ حالات اختبار API للتزامن وlogout والتسجيل المتكرر والأهلية مؤجلة.

## تحديث NOT-06 (معتمد)
API مصدر قائمة الإشعارات والعداد، لا Delivery Acknowledgment أو زيادة العداد لكل Push. NotificationId ثابت للعرض، TTL المتبقي من ساعة الإرسال. عند الضغط على إشعار منتهٍ أو محذوف أو خارج النطاق، عدم العثور وفق العقد الحالي والعودة للصندوق برسالة مناسبة؛ لا تغيير للـ endpoints أو DTO. قواعد API-14 لعدم إعادة POST تلقائياً بعد نتيجة غامضة والـ version/409 باقية؛ اختبار التكرار لعمليات الإنشاء وإعادة الطلب، وIdempotency للعملية الأصلية عند الحاجة. التفاصيل في 10.

## تحديث NOT-07 (معتمد)
لا تغيير endpoints أو DTOs؛ انتهاء الإشعار عند CreatedAt UTC + ثلاثة أشهر تقويمية مع توحيد دلالة جميع endpoints والتنظيف. اختبار إعادة POST بعد commit الغامض وفق API-14 (لا auto-retry تلقائي)، وتقييم Idempotency للعملية التعليمية الأصلية عند الحاجة فقط. اختبارات إلغاء الأجهزة والجلسات وFID وscope في 10.

## تحديث FS-01 (معتمد)
حافظ على عقود شعار الجامع وصورة المعلم ومرفقات المكتبة والتقارير؛ الوصول للملف من خلال مورد مخول لا Storage Key يرسله العميل. لا كشف المسار الفيزيائي ولا static serving عام للمجلد. توليد التقارير عند الطلب للمخول دون تخزين دائم. عقود رفع الصور والملفات وحدودها في FS-02، وعقود القراءة وRange في FS-04. لا تغيير مسارات API الحالية في FS-01. راجع 11.

## تحديث FS-02 (معتمد)
رفع multipart لملف واحد، الصور JPG/JPEG/PNG/WebP (5 MiB للصور الاعتيادية و10 MiB للصورة التعليمية) والصوت MP3 (30 MiB و30 دقيقة). حد طلب 11 MiB للصورة و31 MiB للصوت، رفعان متزامنان لكل Backend مبدئياً؛ حدود الملف مستقلة عن الطلب، streaming للصوت. السيرفر يحدد النوع وstorage key ويعالج الصور إلى WebP؛ لا ثقة في MIME أو الاسم. 400 تالف/فارغ/أبعاد أو مدة غير صالحة، 413 حجم، 415 نوع غير مدعوم، 429 تجاوز حد التزامن، 503 عند تعذر الفحص مؤقتاً، 401/403/404/409 حسب العقود السابقة؛ ProblemDetails دون مسارات أو تفاصيل حساسة. تفاصيل 11؛ لا تعديل مسارات API الحالية، دورة الاتساق في FS-03، القراءة في FS-04.

## تحديث FS-03 المبسطة (معتمد)
لا تعديل endpoints. يجهز الملف ويفحص قبل معاملة حفظ مرجعه وAudit؛ Version/xmin و409 حسب العقود المعتمدة. نجاح commit شرط لحذف الملف القديم؛ فشل التنظيف لا يلغي نجاح العملية، ولا retry أعمى أو حذف للملف الجديد عند commit غير مؤكد. التخزين والصيانة وفق 11؛ التالي عقود القراءة FS-04.

## تحديث FS-04 (معتمد)
مسارات GET جديدة للقراءة (prefix /api/v1):

| Route | المورد |
|---|---|
| /mosques/{mosqueId}/logo | الشعار |
| /mosques/{mosqueId}/teachers/{teacherId}/photo | صورة المعلم |
| /library/categories/{id}/image | صورة التصنيف |
| /library/contents/{id}/cover | الغلاف |
| /library/attachments/{id}/file | المرفق صورة/صوت |

معاينة ملفات المسودات عبر /admin/library حصراً للمخول SuperAdmin، تفاصيل المسارات الإدارية تستكمل عند التنفيذ. تحقق من الصلاحيات ونطاق المورد وحالة النشر والتصنيف لكل طلب وفق 07. لا توسعة نطاق الجمهور أو كشف المسارات أو قبول Storage Key من العميل. تقديم مباشر بواسطة ASP.NET Core مع stream، Range Processing للصوت و206 للجزء المطلوب، Cache-Control: no-store للملفات والتقارير مبدئياً. لا تعديل لعقود الرفع والتقارير المعتمدة. راجع 11؛ التالي FS-05.

## تحديث FS-05 (معتمد)
لا تغيير لعقود API المعتمدة. الملفات الخاصة وملفات المعاينة تتطلب المصادقة والنطاق الموافق للمورد في كل طلب جديد، ولا ترسل رموز الوصول في روابطها. التوافق مع Angular/Flutter وRange وno-store يختبر عند التنفيذ؛ راجع 11.

## تحديث ANG-02 (معتمد)
لا تغيير لمسارات المصادقة أو DTOs أو صلاحيات API. Angular تستعمل login/refresh/me/logout وCSRF وفق 06، وتجدد عند الحاجة مرة واحدة عند 401 القابل للتجديد؛ تكرار الطلب الأصلي بعد نجاح التجديد فقط إذا كان آمناً، ولا إعادة طلب إنشاء بنتيجة مجهولة (API-14). 403 لا refresh و429 احترام Retry-After. طلبات الصور الخاصة مصادق عليها ولا tokens في URL. راجع 12؛ التالي ANG-03 للحالة والنماذج واستخدام عقود API الحالية.

## تحديث ANG-03 (معتمد)
لا تعديل endpoints أو DTOs أو العقود. Angular تستعمل ترقيم 30/100 والفلترة والترتيب في Backend، debounce 300ms وإلغاء طلبات البحث القديمة، Typed Reactive Forms دون استبدال التحقق النهائي. تعطيل الحفظ حتى انتهاء الطلب وعدم auto-retry للإنشاء بنتيجة مجهولة؛ Version/xmin و409 دون overwrite أو retry أعمى، ProblemDetails وأخطاء الحقول وفق العقد. راجع 12.

## Flutter integration (FLT-01..04)
لا endpoints أو DTOs جديدة. Dio + feature API services وtyped Dart models، pagination/filter/sort 30/100 حسب العقد وdebounce 300ms، ProblemDetails وVersion/409 وعدم إعادة إنشاء بنتيجة مجهولة، تسجيل FID وفق API-10 وقراءة التفاصيل والعداد من API. تقارير المعلم ضمن نطاقه، الصور والصوت حسب صلاحية المورد؛ راجع 13. لا تنفيذ فعلي.


### تطبيق الحضور M-06.1 — عقد التنفيذ المعتمد

اعتمد صاحب المشروع جلسة ثابتة عند أول حفظ، وتوقيت Asia/Damascus للاستضافة، وربط الطلاب والمعلم بفتراتهم عند بداية الموعد. القراءة الإدارية من دائرة الحلقة، والقراءة الذاتية للطالب والولي وفق API-08. لا تنفيذ للاختبارات ضمن هذه الدفعة.

GET /mosques/{mosqueId}/circles/{circleId}/attendance?date=YYYY-MM-DD&page=1&pageSize=30 يعيد AttendanceBoard: circleId,circleName,date,timeZoneId,session?,teacherName?,assignmentId?,startTime?,endTime?,canWrite,writeBlockedReason?,students. الأخيرة page envelope، وصف الطالب studentId,studentName,enrollmentId,recordId?,status?,notes?,version?,isClosed,canWrite. null في status يعني لا سجل، وليس حالة رابعة. لا يرجع حسابات أو هواتف أو أسماء أولياء. قراءة اللوحة لا تنشئ جلسة. إن لم تحفظ جلسة، تستعمل لوحة الحضور موعد اليوم من الجدول الأسبوعي الحالي. تاريخ M-09.1 مخصص لحساب المواعيد المطلوبة في التقارير ولا يغيّر عقد اللوحة. موعد بلا جدول أو تعيين مناسب يعرض لوحة غير قابلة للكتابة، ولا تُختلق جلسة. يمنع تاريخ مستقبلي.

PATCH /attendance?date=YYYY-MM-DD يحمل {students:[{studentId,status,notes?,version?}]}. من 1 إلى 100 عنصر دون تكرار studentId؛ status إلزامية 1/2/3، والنص حتى 10,000 UTF-16 قبل Trim والفراغ null. غياب notes يحتفظ بقيمة السجل الموجود، وnull يمسحها. version الرقمية الموجبة مطلوبة للسجل الموجود، وغائبة/null للإدراج؛ نسخة مفقودة/قديمة أو توقع غياب سجل أصبح موجوداً تعيد 409. لا كتابة لغير المرسلين. النجاح 204، ثم قراءة صريحة للنسخ الجديدة. لا auto-retry للنتيجة المجهولة.

عند أول حفظ تنشأ CircleSession بتاريخ ووقت محليين ومعرف التعيين الأصلي، تحت قفل الحلقة والمعاملة والحارس الحالي لتغييرات العلاقات. تعاد قراءة السياق الحي بعد القفل. بداية الموعد UTC، بعد تحويل Asia/Damascus، هي مرجع التسجيل والتعيين؛ الفترات من البداية المشمولة حتى النهاية غير المشمولة. لا كتابة قبل بداية الموعد، ولا على تسجيل أو تعيين منتهٍ ولو كان سارياً تاريخياً. تغير معلم اليوم لا ينقل الجلسة أو ينشئ ثانية؛ قراءة القديم محفوظة وفق الصلاحية. الإيقاف المؤقت للحساب أو الحلقة يمنع الكتابة دون إنهاء الفترة. لا أمر مستقل لتعديل تاريخ/معلم الجلسة أو إلغائها في هذا النطاق.

DELETE /mosques/{mosqueId}/circles/{circleId}/attendance/{recordId} بالجسم {version} يحذف سجل حضور مفتوحاً منطقياً، فيرجع غير مسجل ويحفظ الجلسة والتاريخ. النجاح 204، والتكرار المخوّل لا يحدث تدقيقاً أو إشعاراً جديداً. لا يتجاوز المدير إغلاق الفترة. حذف غياب/بعذر يولد AttendanceCorrected، وحذف حاضر لا يولد إشعاراً.

GET /sessions يعيد جلسات الحلقة بترقيم وفرز date تنازلياً ثم id. فلتر fromDate شامل وtoDate غير شامل بتواريخ YYYY-MM-DD، و30 افتراضياً وحجم أقصى 100. GET /attendance/summary بالفترة نفسها يعيد {present,absent,excused,recorded,attendanceRate}؛ recorded مجموع الحالات الثلاث فقط، والنسبة حاضر/المسجل *100 إلى منزلتين أو null عند عدم وجود مسجل. يستبعد المحذوف ولا يستنتج الغياب من عدم التسجيل.

GET /student/attendance و/summary يعيدان السجل والملخص للطالب الذاتي؛ GET /guardian/children/{studentId}/attendance و/summary للولي المرتبط فعلياً. قائمة التاريخ مرقمة، وفلاتر fromDate/toDate/status؛ summary يستعمل نفس نطاق السجلات. العناصر: id,studentId,mosqueId,circleId,circleName,enrollmentId,assignmentId,teacherName,date,startTime,endTime,status,notes,isClosed,version. يسحب فك الربط الوصول فوراً. المعلم السابق يقرأ فترة تعيينه، والحالي يقرأ التاريخ المسموح وفق صلاحيات التعليم، دون تعديل السابق. القوائم والعدادات مقيدة في SQL.

## تنفيذ M-08.1 — الصور الإدارية

تستخدم المسارات المعتمدة تحت `/api/v1`، وهي `/mosques/{mosqueId}/logo` و`/mosques/{mosqueId}/teachers/{teacherId}/photo`. يتحقق الخادم من نطاق المورد. يقرأ التطبيق شعار جامع فعال بعد تسجيل الدخول عند وجود عضوية معلم أو طالب سارية، أو ارتباط ولي أمر بطالب ذي عضوية سارية. إدارة الشعار وصورة المعلم تبقى لأدوار الإدارة. ترتبط صورة المعلم الذكر بحسابه المشترك، ولا يغيّرها مدير جامع عند تعدد العضويات غير المنتهية.

- GET يعيد image/webp مع no-store أو 404 عند غياب الصورة أو خروج المورد من النطاق. يستخدم العميل طلباً مصادقاً ويحرر رابط العرض المؤقت. لا يضع رمز الوصول في العنوان.
- PUT يستقبل `multipart/form-data` بحقل ملف واحد اسمه `file`. يحمل PUT وDELETE ترويسة `X-Record-Version` من آخر تفاصيل مقروءة، بقيمة رقمية للجامع ونصية للمعلم. كلاهما يعيد 200 مع التفاصيل والنسخة الحالية. يضاف `hasLogo` أو `hasPhoto` دون كشف مسار الملف.
- 400 للملف غير السليم أو تجاوز الأبعاد، 413 للحجم، 415 للنوع، 409 لتعارض النسخة، 429 لتجاوز حد الرفعات و503 لتعذّر الفحص الأمني. تبقى قواعد المصادقة والنطاق سارية.
- إذا اختيرت صورة أثناء الإنشاء يرسل العميل طلب الرفع بعد نجاح POST باستخدام معرّف السجل ونسخته. عند التعديل يسبق PATCH الرفع عند تغير حقول أخرى. عند فشل الطلب الثاني يبقى نجاح حفظ البيانات سارياً ولا يتكرر الإنشاء.

## M-08.3 — عقد وسائط المكتبة

تبدأ مسارات الإدارة بـ `/api/v1/admin/library` وتتطلب SuperAdmin. القراءة العامة تحت `/api/v1/library`، وتُفحص الإتاحة عند كل طلب بما فيه Range. التصنيف فعال، والدرس منشور لقراءة غلافه أو مرفقاته. يرجع المورد غير المتاح 404.

| الطلب النسبي | البيانات والنتيجة |
|---|---|
| GET أو PUT أو DELETE على `/categories/{id}/image` و`/contents/{id}/cover` | الكتابة إدارية مع `X-Record-Version` للتصنيف أو الدرس. PUT بملف واحد اسمه `file` ضمن multipart. ترجع الكتابة 204 ثم تُحدّث البيانات. |
| POST على `/sections/{id}/attachments` | ملف واحد `file` ضمن multipart، و`X-Record-Version` للقسم و`X-Upload-Id` من نوع UUID غير صفري. يرجع `attachment` و`created` و`sectionVersion`. |
| PUT على `/sections/{id}/attachments/order` | `sectionVersion` و`attachmentIds`، جميع مرفقات القسم مرة واحدة. 204. |
| DELETE على `/attachments/{id}` | جسم JSON يحوي `version` للقسم. 204. |
| GET على `/attachments/{id}/file` | WebP أو MP3. الصوت يدعم طلب نطاق بايتات واحد و206، والنطاق خارج الملف يرجع 416. |

يرجع الرفع الأول 201. إذا كان المرفق موجوداً بالمعرّف نفسه والقسم نفسه وبصمة البايتات الأصلية نفسها يرجع 200 حتى مع نسخة قديمة للقسم. اختلاف الملف أو القسم الموجود يرجع 409. رفع جديد بنسخة قديمة يرجع 409 أيضاً. نطاق ضمان عدم التكرار هو مدة وجود سجل المرفق. لا يُستخدم معرّف العملية لاسترجاع مرفق محذوف.

تحتوي التفاصيل على `hasImage` و`hasCover` بحسب المورد، وعلى قائمة `attachments` مرتبة ضمن القسم. لا تخرج البصمة أو مفتاح التخزين أو معرّف الرفع. ترجع أخطاء التحقق 400 أو 415، وتجاوز الحجم 413 وتعذّر الفحص 503. لا تُخزّن استجابات الملفات في HTTP cache.

### تطبيق API-12 في M-09.2

تحت `/api/v1/mosques/{mosqueId}/reports` تُقبل الأنواع الثمانية المذكورة أعلاه. تستخدم الإدارة `GET /options` لجلب الأسماء والمعرّفات ضمن الجامع في `circles, teachers, students, levels`.

- مثال قراءة `GET /students?circleId={id}&from=2026-12-01&to=2026-12-20&page=1&pageSize=30`. الفلاتر الاختيارية الأخرى `teacherId, studentId, levelId`. الفترة شاملة ويبدأ الافتراضي بأول الشهر حتى اليوم في دمشق. الحد 366 يوماً وحجم الصفحة 1 إلى 100. المستوى هو المستوى الحالي.
- مثال سجل `GET /students?studentId={id}&history=true`. يجمع التسميع والمراجعة والواجب بتاريخ إنشائه والاختبار والحضور بحسب يوم الجلسة. ترتيب تنازلي لليوم المحلي ثم النوع والمعرّف. لا تُرسل الملاحظات أو نصوص الأسئلة.
- النتيجة تحمل `mosque, title, from, to, columns, metrics, note` وحقول الصفحات المعتادة. لكل عنصر `id, cells` بترتيب الأعمدة. القيم نصوص أو أعداد، و`null` لقيمة غائبة مثل المعلم الحالي. العدد صفر عند غياب السجلات. تتبع الواجهة وPDF وExcel ترتيب `columns` نفسه دون نسب مئوية. يظهر عدد المواعيد المسجّلة من المستحقة في مقارنة الحلقات للإدارة ما لم يحدَّد طالب أو معلم.
- `metrics` قائمة من `label` و`value` صحيح. تحمل أعداد الجامع الحالية في `overview` للإدارة عند عدم اختيار حلقة أو مستوى أو معلم أو طالب. تغيير التاريخ وحده لا يؤثر عليها. تعود قائمة فارغة في سائر الحالات. صف الطالب يجمع الحضور والغياب وبعذر وصفحات التسميع والمراجعة المختلفة وعدد الاختبارات الناجحة والراسبة. تبقى الواجبات في سجل الطالب.
- المعلم ضمن تعييناته المتقاطعة مع الفترة وسجلاته المنسوبة له. للطالب والولي `students` مع معرّف صريح فقط، للذات أو لابن مرتبط حالياً. خيارات الإدارة والتصدير محجوبة عنهما. يتحقق الخادم من الدور والجامع والعلاقات في كل طلب.
- مثال تصدير `GET /students/export?format=xlsx&studentId={id}&history=true`. الأنواع الثمانية والسجل يدعمان `pdf` و`xlsx`. نفس الفلاتر مع إعادة القراءة عند الطلب وتجاهل تقسيم الصفحات. لا تخزين دائم. `400` لقيم غير صالحة، `403` للدور الممنوع، `404` لمورد غير متاح، `409` لتصدير يتجاوز 2000 صف. لا يقيّد هذا الحد تصفح السجل.

## إضافة التواصل في F-02 وF-03

`GET /api/v1/mosques/{mosqueId}/students/{studentId}/contacts` للمعلم وولي الأمر. الرد 200 قائمة عناصر `role` و`phoneNumber` فقط دون تخزين مؤقت. حساب الطالب غير مخوّل. لا تمنح القراءة التاريخية حق الاطلاع على الأرقام. المعلم الحالي في حلقة فعّالة يستطيع الاطلاع على رقم ولي الطالب المرتبط حالياً. ولي الأمر المرتبط حالياً يستطيع الاطلاع على أرقام إدارة جامع العضوية الحالية والمعلم الحالي المؤهل. يتطلب ذلك حسابات فعالة. القائمة فارغة عند غياب العلاقة أو الرقم، منعاً لكشف وجود طالب خارج النطاق. لا تغيير على الجداول.

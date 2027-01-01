# تصميم قاعدة البيانات — Database Design

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

**الإصدار 1.1 | 2026-12-14 | PostgreSQL / EF Core**

39 جدولاً منطقياً (7 Identity + 32 خاصاً بالمشروع) بعد إضافة فترات إيقاف الحلقات في M-09.1. حقول ومفاتيح الجداول القياسية لـ Identity تبقى خاضعة للإصدار والإعدادات المعتمدة عند التنفيذ. جميع المعرفات UUID إلا EducationLevels (integer)، AuditLogs (bigint)، وبعض مفاتيح Identity القياسية. `?` يعني يقبل NULL، والبقية إلزامية ما لم يذكر خلاف ذلك. `PK` مفتاح أساسي، `UQ` فريد. مفاتيح FK في القسم التالي. الأعمدة الزمنية المطلقة UTC وتخزن timestamptz؛ date/time للجلسة المحلية. `xmin` عمود PostgreSQL نظامي يستخدم كرمز تزامن، وليس عموداً تجارياً جديداً.

حقول MosqueId وCircleId وRecipientUserId المكررة عمداً في المفاتيح المركبة تفصيل تنفيذي لقرار REV-02. لا تضيف جداول جديدة. أطوال الحقول غير المحسومة في Identity تعتمد أثناء mapping. اعتمد مرجع المصحف في M-05.1 كما في قسم التعليم أدناه؛ تفاصيل الاحتفاظ في الوثائق المتخصصة.

## 1. قاموس الجداول والحقول


### Identity


#### `AspNetUsers`

حقول Identity القياسية + حالة الحساب والتواريخ؛ الأنواع النهائية القياسية وفق mapping الإصدار المثبت. اسم المستخدم المطبّع فريد.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserName` | `varchar(256)` | required |
| `NormalizedUserName` | `varchar(256)` | required UQ |
| `Email` | `varchar(256)` | اختياري |
| `NormalizedEmail` | `varchar(256)` | اختياري |
| `EmailConfirmed` | `boolean` | required |
| `PasswordHash` | `text` | required for local accounts |
| `SecurityStamp` | `text` | اختياري |
| `ConcurrencyStamp` | `text` | اختياري |
| `PhoneNumber` | `text` | اختياري |
| `PhoneNumberConfirmed` | `boolean` | required |
| `TwoFactorEnabled` | `boolean` | required |
| `LockoutEnd` | `timestamptz` | اختياري |
| `LockoutEnabled` | `boolean` | required |
| `AccessFailedCount` | `integer` | required |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `AspNetRoles`

Seed: SuperAdmin, MosqueAdmin, Teacher, Guardian, Student.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `Name` | `varchar(256)` | required |
| `NormalizedName` | `varchar(256)` | required UQ |
| `ConcurrencyStamp` | `text` | اختياري |


#### `AspNetUserRoles`

PK مركب؛ UNIQUE(UserId) لدور واحد كحد أقصى، الخدمة تضمن وجود دور واحد.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `UserId` | `uuid` | PK جزء UQ |
| `RoleId` | `uuid` | PK جزء |


#### `AspNetUserClaims`

جدول Identity القياسي؛ لا صلاحيات مخصصة حالياً.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `integer` | PK |
| `UserId` | `uuid` | required |
| `ClaimType` | `text` | اختياري |
| `ClaimValue` | `text` | اختياري |


#### `AspNetRoleClaims`

جدول Identity القياسي.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `integer` | PK |
| `RoleId` | `uuid` | required |
| `ClaimType` | `text` | اختياري |
| `ClaimValue` | `text` | اختياري |


#### `AspNetUserLogins`

لا دخول خارجي في MVP؛ أطوال مفاتيح Identity حسب الإعدادات.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `LoginProvider` | `text` | PK جزء |
| `ProviderKey` | `text` | PK جزء |
| `ProviderDisplayName` | `text` | اختياري |
| `UserId` | `uuid` | required |


#### `AspNetUserTokens`

ليس مخزن Refresh Tokens الخاص بالمنصة.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `UserId` | `uuid` | PK جزء |
| `LoginProvider` | `text` | PK جزء |
| `Name` | `text` | PK جزء |
| `Value` | `text` | اختياري |


#### `UserSessions`

جلسة لكل دخول/جهاز. ExpiresAt حد مطلق 90 يوماً؛ LastUsedAt لخمول الجلسة. Platform: Web=1، Android=2، iOS=3 (مؤجل). تحقق حي لكل طلب.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | required |
| `DeviceName` | `varchar(200)` | اختياري |
| `Platform` | `smallint` | required |
| `IpAddress` | `inet` | اختياري |
| `UserAgent` | `varchar(500)` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `ExpiresAt` | `timestamptz` | required |
| `LastUsedAt` | `timestamptz` | required |
| `RevokedAt` | `timestamptz` | اختياري |
| `RevocationReason` | `varchar(200)` | اختياري |


#### `RefreshTokens`

جدول مستقل لتدوير refresh وكشف إعادة الاستخدام. TokenHash SHA-256 hex، خمول 30 يوماً ضمن حد الجلسة المطلق، UsedAt وReplacedByTokenId يحفظان تاريخ الدوران. إعادة الاستخدام تلغي الجلسة. تحقق من انتماء الرمز البديل لنفس الجلسة داخل المعاملة.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `SessionId` | `uuid` | required |
| `TokenHash` | `varchar(64)` | required UQ |
| `CreatedAt` | `timestamptz` | required |
| `ExpiresAt` | `timestamptz` | required |
| `UsedAt` | `timestamptz` | اختياري |
| `RevokedAt` | `timestamptz` | اختياري |
| `ReplacedByTokenId` | `uuid` | اختياري |


### Organization


#### `Mosques`

يُطبّق نموذج `Mosque` إعدادات هذا الجدول في M-02.1. الخاصية `Version` مرتبطة بعمود PostgreSQL النظامي `xmin` لتتبع تعارض التعديلات، وفق [توثيق Npgsql](https://www.npgsql.org/efcore/modeling/concurrency.html).

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `Name` | `varchar(200)` | required |
| `Description` | `text` | اختياري |
| `Address` | `varchar(500)` | اختياري |
| `PhoneNumber` | `varchar(20)` | اختياري |
| `LogoPath` | `varchar(500)` | اختياري |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |


#### `MosqueAdmins`

يمثّل `MosqueAdminAssignment` التعيين. يحفظ الجدول التعيينات المنتهية، ويمنع فهرس جزئي فريد تكرار التعيين الفعال لنفس المستخدم والجامع. يتحقق قيد `CK_MosqueAdmins_EndedAt` من أن الانتهاء لا يسبق التعيين. توثّق خدمة الأعمال إنهاء التعيين في AuditLogs عند تنفيذها.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `MosqueId` | `uuid` | required |
| `UserId` | `uuid` | required |
| `AssignedAt` | `timestamptz` | required |
| `AssignedByUserId` | `uuid` | required |
| `EndedAt` | `timestamptz` | اختياري |


#### `Teachers`

صورة الذكر اختيارية؛ الأنثى بلا صورة. ينفّذ `AddTeachers` النموذج في M-03.2، ويربط الملف بحساب UserId فريد مع منع الحذف المرجعي. تحمي القيود الاسم غير الفارغ والجنس 1 أو 2 وعدم وجود صورة للأنثى. رفع الصور في دفعة التخزين.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | required UQ |
| `FullName` | `varchar(200)` | required |
| `Gender` | `smallint` | required |
| `ProfileImagePath` | `varchar(500)` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `TeacherMosques`

يمثّل `TeacherMosqueMembership` كل فترة عضوية مستقلة. يمنع فهرس جزئي فريد تكرار العضوية الفعالة لنفس TeacherId وMosqueId. يتلازم EndedAt وEndedByUserId، ولا يسبق الانتهاء الانضمام. يحضّر المفتاح البديل `(Id,MosqueId)` مرجع تعيينات الحلقات في M-04. تمنع علاقات FK حذف الحساب أو الجامع أو المعلم المرتبط بتاريخ عضوية. لا يمنح حساب التطبيق صلاحية حذف Teachers أو TeacherMosques.

تستخدم الجداول xmin داخلياً للتزامن. تحمل DTO المعلم `version` النصية من ConcurrencyStamp للحساب، ويجدد كل تعديل فعلي للاسم أو بيانات الحساب هذا الختم في المعاملة نفسها. ينسق ذلك تعديل الهاتف الشخصي مع التعديل الإداري دون الكتابة فوق نسخة قديمة. التاريخ الكامل للعضويات مستقل عن تفعيل الحساب.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `TeacherId` | `uuid` | required |
| `MosqueId` | `uuid` | required |
| `JoinedAt` | `timestamptz` | required |
| `JoinedByUserId` | `uuid` | required |
| `EndedAt` | `timestamptz` | اختياري |
| `EndedByUserId` | `uuid` | اختياري |


#### `EducationLevels`

قاموس تحصيل دراسي عام؛ Seed دون تعليم، محو أمية، ابتدائي، إعدادي، ثانوي، جامعي. نُفّذ في M-03.1 بترحيل `AddEducationLevels`، بمعرّفات وترتيب من 1 إلى 6 وقيم فعالة. يبدأ تسلسل المعرّفات المولدة من 7، دون تعارض مع البيانات الأولية.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `integer` | PK |
| `Name` | `varchar(100)` | required UQ بعد Trim؛ لا يقبل اسماً فارغاً |
| `DisplayOrder` | `integer` | required >= 0 |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


تحمل `Version` قيمة العمود النظامي `xmin`، ولا تضيف عموداً تجارياً. تُطبّق BS تنظيف طرفَي الاسم بـ Trim فقط؛ يبقى التفرّد وفق المقارنة النصية المعتادة في PostgreSQL. تحمي قيود DB الاسم غير الفارغ والترتيب غير السالب والتفرّد. يرتبط الطلاب بالقاموس في M-03.3 بعلاقة تمنع حذف المستوى المستخدم.

#### `Students`

ينفّذ AddStudents الحساب والملف في M-03.3. اعتمد صاحب المشروع إضافة Country الاختياري وسنة ميلاد من 1900 حتى السنة الحالية في UTC، دون حد عمر أدنى. تحمي BS وقيود DB حدود الميلاد والأسماء غير الفارغة والجنس. يرتبط EducationLevelId بالمستوى بعلاقة Restrict؛ لا يُحذف مستوى مستخدم. يختار الطالب الجديد أو تغيير المستوى مستوى فعالاً، ويبقى المرجع الحالي صالحاً للقراءة عند إيقافه.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | required UQ |
| `FullName` | `varchar(200)` | required |
| `FatherName` | `varchar(100)` | required |
| `MotherName` | `varchar(100)` | required |
| `Gender` | `smallint` | required |
| `BirthYear` | `smallint` | required |
| `Country` | `varchar(100)` | اختياري؛ Trim والفراغ يصبح NULL |
| `Governorate` | `varchar(50)` | اختياري؛ يقبل إحدى المحافظات السورية عند اختيار سوريا. تبدأ البيانات القديمة بلا محافظة. |
| `EducationLevelId` | `integer` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `StudentMosques`

حالة العضوية منفصلة عن الحساب. اعتمدت M-03.3 القيم Active=1 مع EndedAt=NULL، وEnded=2 مع EndedAt لا يسبق JoinedAt. يمنع قيد DB أي تناقض، ويمنع فهرس فريد جزئي على StudentId وجود عضويتين غير منتهيتين في أي جامعين. يحضّر المفتاح البديل (Id,MosqueId) مرجع التسجيلات في M-04.

يحدّد طلب الإنهاء معرّف الفترة، وتحفظ العودة لنفس الجامع الفترة المنتهية وتنشئ فترة جديدة. لا يعاد فتح صف منتهٍ ولا تنقل هذه العملية الطالب بين الجوامع. الحساب يبقى فعالاً لملفه الذاتي، وإدارة حسابه محلياً تتطلب عضوية فعالة في جامع المنفذ الفعال. يستخدم النموذجان xmin داخلياً، وتعرض DTO نسخة ConcurrencyStamp النصية للحساب للتنسيق بين تعديل الملف والهاتف.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentId` | `uuid` | required |
| `MosqueId` | `uuid` | required |
| `Status` | `smallint` | required |
| `JoinedAt` | `timestamptz` | required |
| `EndedAt` | `timestamptz` | اختياري |
| `CreatedByUserId` | `uuid` | required |


#### `Guardians`

ينفّذ `AddGuardians` الملف والروابط في M-03.4. حساب Guardian وملفه وأول ربط ينشؤون ذرياً. الهاتف مطلوب في BS لهذا الدور، ويبقى عمود Identity قابلاً لـNULL للأدوار الأخرى. يطبّق Trim على الاسم ويمنع فراغه قيد DB. النسخة الخارجية للملف هي ConcurrencyStamp للحساب، وxmin الداخلي يحمي صف الملف دون إضافة حقل تجاري.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | required UQ |
| `FullName` | `varchar(200)` | required؛ غير فارغ بعد Trim |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `StudentGuardians`

الربط المباشر بعد تحقق المدير؛ ولي نشط واحد لكل طالب؛ لا كود تفعيل.

في M-03.4 يمنع الفهرس الفريد الجزئي على StudentId تكرار الربط غير المنتهي، ويفرض القيد EndedAt>=LinkedAt عند الانتهاء. تحمي FK من الحذف، ويحفظ إنهاء الربط الفترة الأصلية. إعادة الربط تنشئ Id جديداً. يحمل الصف xmin داخلياً، ويقفل الطالب مع الحساب والنطاق عند الكتابة ويعاد التحقق تحت القفل. يملك حساب التطبيق SELECT/INSERT/UPDATE فقط على الجدولين. لا جداول Notifications أو Outbox منفذة بعد؛ يلزم إدخال إلغاء مهام الفترة في معاملة فك الربط قبل إتاحة التعليم في M-05 وفق 10.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentId` | `uuid` | required |
| `GuardianId` | `uuid` | required |
| `LinkedAt` | `timestamptz` | required |
| `LinkedByUserId` | `uuid` | required |
| `EndedAt` | `timestamptz` | اختياري؛ لا يسبق LinkedAt |


### Circles


#### `CircleLevels`

ينفّذ `AddCircleLevels` هذا القاموس في M-04.1، دون قيم أولية. الاسم مطلوب حتى 100 محرف بعد Trim وفريد ضمن الجامع، والترتيب غير سالب. المستوى الجديد فعال، ويحمل xmin نسخة تزامن داخلية دون عمود تجاري إضافي. يهيئ المفتاح البديل (Id,MosqueId) مرجع الحلقات المركب في M-04.2. يرتبط الجامع بـFK تمنع حذفه ما دام مرجعاً؛ حساب التطبيق يملك SELECT/INSERT/UPDATE/DELETE لهذا القاموس فقط، دون TRUNCATE. حذف المستوى المستخدم يُحمى بمرجع الحلقات عند تنفيذها في M-04.2.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `MosqueId` | `uuid` | required |
| `Name` | `varchar(100)` | required |
| `Description` | `text` | اختياري |
| `DisplayOrder` | `integer` | required |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `Circles`

LevelId اختياري؛ تغيير المستوى مسموح، لا snapshot.

نُفذت Circles في M-04.2 باسم مطلوب حتى 150 محرفاً بعد Trim وفريد ضمن الجامع، وجنس 1 ذكر أو 2 أنثى. تبدأ الحلقة موقوفة حتى عند اكتمال بياناتها؛ تفعيلها أمر صريح يتطلب تعيين معلم بحساب وعضوية فعالين وجنس متوافق وموعداً فعالاً واحداً على الأقل. يثبت الجنس بعد أول تعيين، حتى لو انتهى. LevelId إن وجد يشير لمستوى فعال في الجامع نفسه عند اختياره، ويحمي FK المركب المستوى المستخدم من الحذف؛ بقاء مستوى موقوف سابقاً لا يوقف الحلقة الحالية. الاسم والوصف والمستوى والتفعيل وتعيين المعلم والمواعيد تشترك في نسخة جذر xmin، ولا تضاف حقول تجارية. لا تحذف حلقة لها أي تاريخ تعيينات؛ حذف مسودة غير مستخدمة يزيل مواعيدها الحالية ضمن المعاملة.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `MosqueId` | `uuid` | required |
| `LevelId` | `uuid` | اختياري |
| `Name` | `varchar(150)` | required |
| `Description` | `text` | اختياري |
| `Gender` | `smallint` | required |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |


#### `CircleTeachers`

يمثل CircleTeacherAssignment كل فترة مستقلة. يفرض FK مركب تطابق جامع الحلقة وعضوية المعلم، ويضمن الفهرس الجزئي تعييناً حالياً واحداً لكل حلقة عندما EndedAt IS NULL. لا يسبق الانتهاء التعيين، ويهيئ المفتاح البديل (Id,CircleId) مراجع السجلات المستقبلية. الاستبدال ينهي القديم وينشئ فترة جديدة في اللحظة نفسها UTC، مع SaveChanges داخل المعاملة بينهما لاحترام الفهرس الجزئي؛ لا commit مستقل. إزالة المعلم توقف الحلقة، وإعادته لا تفعلها تلقائياً. إنهاء عضوية المعلم ينهي جميع تعييناتها ويوقف الحلقات في المعاملة نفسها. إيقاف حساب المعلم يوقف حلقاته الفعالة ويحفظ التعيينات؛ تفعيل الحساب لا يعيد تفعيلها تلقائياً. يملك حساب التطبيق SELECT/INSERT/UPDATE دون DELETE أو TRUNCATE لحماية التاريخ.


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CircleId` | `uuid` | required |
| `TeacherMosqueId` | `uuid` | required |
| `MosqueId` | `uuid` | required |
| `AssignedAt` | `timestamptz` | required |
| `EndedAt` | `timestamptz` | اختياري |
| `AssignedByUserId` | `uuid` | required |


#### `CircleSchedules`

السبت 0 حتى الجمعة 6. استبدال الجدول يغلق النسخ المتغيرة أو المستبعدة عند لحظة واحدة ويفتح النسخ الجديدة في اللحظة نفسها. لا تتغير الأيام المطابقة. يطابق IsActive غياب ValidTo. صلاحية الموعد تبدأ عند ValidFrom وتنتهي قبل ValidTo، والأوقات الأسبوعية محلية بتوقيت Asia/Damascus. تبقى نسخة الحلقة رمز التزامن الخارجي وتبقى الجلسات المسجلة كما هي.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CircleId` | `uuid` | required |
| `DayOfWeek` | `smallint` | required |
| `StartTime` | `time` | required |
| `EndTime` | `time` | required |
| `IsActive` | `boolean` | required |
| `ValidFrom` | `timestamptz` | required |
| `ValidTo` | `timestamptz` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `CircleSuspensionPeriods`

يبدأ أول إيقاف عند إنشاء الحلقة. عند ترقية الحلقات القديمة يبدأ التاريخ الموثوق من الترقية فقط. تُفتح فترة للحلقة الموقوفة، وتحتفظ الحلقة الفعالة بمواعيدها بدءاً من الترقية. أول لحظة بين جميع بدايات الفترات ونسخ المواعيد تحدد بداية التغطية. لا تُختلق بيانات أقدم.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CircleId` | `uuid` | required، فريد عند غياب EndedAt |
| `StartedAt` | `timestamptz` | required |
| `EndedAt` | `timestamptz` | اختياري، لا يسبق StartedAt |

تُحفظ الحالة الحالية في Circles.IsActive وفترة الإيقاف تحت قفل الحلقة في المعاملة نفسها. عند بداية الموعد، الإيقاف يشمل StartedAt ويستثني EndedAt. إيقاف الحلقة لا يغيّر جدولها. حذف المسودة المسموح به يزيل فتراتها تبعياً وكل نسخ جدولها.

#### `StudentEnrollments`

الطالب ضمن جامع نشط واحد وحلقة نشطة واحدة. إنهاء العضوية بالجامع يجب أن يغلق التسجيل النشط في المعاملة نفسها.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentMosqueId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `MosqueId` | `uuid` | required |
| `EnrolledAt` | `timestamptz` | required |
| `EndedAt` | `timestamptz` | اختياري |
| `EnrolledByUserId` | `uuid` | required |
| `EndedByUserId` | `uuid` | اختياري |


ينفّذ `20261219183731_AddStudentEnrollments` الجدول في M-04.3، مع مرجعي العضوية والحلقة المركبين المقيدين بالجامع، ومرجعي المنفذين إلى المستخدمين، وكلها Restrict. يمنع الفهرس الجزئي تكرار التسجيل المفتوح للعضوية، ويهيئ المفتاح البديل `(Id,CircleId)` مراجع التعليم اللاحقة. يشترط CHECK أن يكون الانتهاء والمنفذ معاً فارغين أو أن يكونا موجودين مع `EndedAt >= EnrolledAt`. يحمل xmin نسخة داخلية دون حقل تجاري إضافي. يملك حساب التطبيق SELECT/INSERT/UPDATE دون DELETE أو TRUNCATE؛ التاريخ لا يحذف فعلياً.

تمنع BS وجود تسجيل مفتوح عبر أي فترة للطالب، تحت أقفال الحساب والجامع والطالب. النقل يغلق المصدر ويحفظه قبل إدراج البديل داخل المعاملة نفسها، لتجنب تعارض الفهرس الجزئي؛ فشل الإدراج أو التدقيق يعيد المصدر. يستخدم الانتهاء والبداية اللحظة UTC نفسها. إنهاء العضوية يغلق تسجيلها قبل commit في المعاملة ذاتها. إيقاف الحساب أو الحلقة يحفظ التسجيل المفتوح. لا تغيير في التصميم المنطقي ذي 38 جدولاً و330 حقلاً و85 FK.

### Education

### مرجع المصحف المعتمد في M-05.1

اعتمد صاحب المشروع مصحف المدينة النبوية برواية حفص، بالمعرف الثابت `madinah-hafs-604` و604 صفحات و30 جزءاً. تحفظ الحدود كمرجع ثابت غير قابل للتعديل في BS/Features/Education، دون جدول جديد أو Migration أو طلب شبكة أثناء التحقق. يشترك التسميع والمراجعة والواجبات بهذا المرجع عند تنفيذها؛ لا يتغير لتسجيلات سابقة دون قرار معتمد ومراجعة أثر البيانات.

اشتقت الحدود الرقمية أدناه من بدايات الآيات والصفحات والأجزاء في [Tanzil Quran Metadata v1.0](https://tanzil.net/docs/Quran_Metadata)، التي توثق ترقيم صفحات مصحف المدينة، و[مرجعه برواية حفص](https://tanzil.net/docs/medina_mushaf). المصدر الأصلي: [quran-data.xml](https://tanzil.net/res/text/metadata/quran-data.xml)، © 2008–2009 Tanzil.info؛ يصرح رأسه بترخيص `cc-by`. التحويل هنا إلى حدود صفحات فقط، دون نسخ نص الآيات. بصمة SHA-256 للنسخة التي روجعت: `8867C1D88191472ADEC9DB694B3CD9F135B1A2EF580574D32CF888DCB22C5C7A`.

| الجزء | من الصفحة | إلى الصفحة |
|---|---|---|
| 1 | 1 | 21 |
| 2 | 22 | 41 |
| 3 | 42 | 62 |
| 4 | 62 | 81 |
| 5 | 82 | 101 |
| 6 | 102 | 121 |
| 7 | 121 | 141 |
| 8 | 142 | 161 |
| 9 | 162 | 181 |
| 10 | 182 | 201 |
| 11 | 201 | 221 |
| 12 | 222 | 241 |
| 13 | 242 | 261 |
| 14 | 262 | 281 |
| 15 | 282 | 301 |
| 16 | 302 | 321 |
| 17 | 322 | 341 |
| 18 | 342 | 361 |
| 19 | 362 | 381 |
| 20 | 382 | 401 |
| 21 | 402 | 421 |
| 22 | 422 | 441 |
| 23 | 442 | 461 |
| 24 | 462 | 481 |
| 25 | 482 | 502 |
| 26 | 502 | 521 |
| 27 | 522 | 541 |
| 28 | 542 | 561 |
| 29 | 562 | 581 |
| 30 | 582 | 604 |

الصفحات 62 و121 و201 و502 تحتوي آيات من جزأين؛ اعتمد قبول الصفحة المشتركة مع أي منهما. يقبل النطاق عندما يكون الجزء 1..30 وFromPage وToPage ضمن حدوده شاملةً الطرفين وFromPage <= ToPage. العدد هو ToPage-FromPage+1؛ مثلاً (6،121،121) و(7،121،121) صحيحان، و(6،121،122) مرفوض. قبول الصفحة لا يحدد آياتها ولا يعني تسميع الجزء المجاور كاملاً. لا نفترض أن كل جزء 20 صفحة، ولا نجمع حدود الأجزاء لحساب الصفحات المختلفة؛ المجموع المنزوع التكرار 604. لا تغيير في schema.json أو الجداول أو العلاقات المنطقية أو البيانات المحفوظة.

### سجلات التعليم


#### `RecitationRecords`

عدة سجلات يومياً؛ نطاق متصل ضمن جزء واحد.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentEnrollmentId` | `uuid` | required |
| `CircleTeacherId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `RecitationAt` | `timestamptz` | required |
| `JuzNumber` | `smallint` | required |
| `FromPage` | `smallint` | required |
| `ToPage` | `smallint` | required |
| `Rating` | `smallint` | 1 ممتاز، 2 جيد جداً، 3 جيد، 4 بحاجة لإعادة. NULL للسجلات القديمة فقط |
| `MemorizationText` | `text` | للقراءة التاريخية فقط |
| `RecitationText` | `text` | للقراءة التاريخية فقط |
| `Notes` | `text` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |
| `DeletedAt` | `timestamptz` | اختياري |
| `DeletedByUserId` | `uuid` | اختياري |


ينفّذ `20261220115346_AddRecitationRecords` جدول التسميع في M-05.3 بحقوله الأصلية قبل إضافة Rating بالترحيل `20270101133722_AddRecitationRating`، مع نسخة uint من العمود النظامي xmin دون إضافة حقل تجاري. تبقى علاقاته الخمس Restrict: مرجعا التسجيل والتعيين المركبان مع CircleId، وثلاثة مراجع لمنفذي الإنشاء والتعديل والحذف. يحمي CHECK الجزء 1..30 والصفحات المرتبة 1..604؛ تتحقق BS من حدود الجزء من المرجع الثابت. النصوص اختيارية حتى 10,000 محرف، مع Trim وتحويل الفراغ إلى null. تتطابق حقول وقت التعديل/الحذف مع منفذيهما، ولا تسبق الإنشاء؛ وقت التسميع لا يتجاوز آخر حفظ. الوقت UTC بدقة ميكروثانية، وتتحقق BS من عدم المستقبل ومن حدود التسجيل والتعيين والعضويتين. فهرسان جزئيان للصفوف غير المحذوفة بحسب التسجيل أو التعيين ثم الوقت والمعرف. صلاحيات التطبيق SELECT/INSERT/UPDATE فقط؛ لا DELETE/TRUNCATE. لا تفرّد على اليوم أو نطاق الصفحات. انتهاء مصدر السجل يغلق الكتابة نهائياً؛ لا إحياء عند العودة.

#### `RevisionRecords`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentEnrollmentId` | `uuid` | required |
| `CircleTeacherId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `RevisionAt` | `timestamptz` | required |
| `JuzNumber` | `smallint` | required |
| `FromPage` | `smallint` | required |
| `ToPage` | `smallint` | required |
| `RevisionText` | `text` | اختياري |
| `Rating` | `smallint` | اختياري، 1 ممتاز، 2 جيد جداً، 3 جيد، 4 بحاجة لإعادة |
| `Notes` | `text` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |
| `DeletedAt` | `timestamptz` | اختياري |
| `DeletedByUserId` | `uuid` | اختياري |


#### `HomeworkRecords`

لا حالة إنجاز.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentEnrollmentId` | `uuid` | required |
| `CircleTeacherId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `JuzNumber` | `smallint` | required |
| `FromPage` | `smallint` | required |
| `ToPage` | `smallint` | required |
| `Description` | `text` | اختياري |
| `DueDate` | `date` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |
| `DeletedAt` | `timestamptz` | اختياري |
| `DeletedByUserId` | `uuid` | اختياري |


تنفيذ M-05.4: ولّد EF ترحيل `20261220143345_AddRevisionsAndHomeworks` لجدولي RevisionRecords وHomeworkRecords بالحقول المنطقية المعتمدة (16 و15 على الترتيب)، وxmin داخلي وخمسة FK Restrict لكل جدول. يحمي المرجعان المركبان التسجيل والتعيين ضمن الحلقة نفسها، والمراجع الثلاثة المنفذين. CHECK للجزء 1..30 والصفحات المرتبة 1..604 وحدود النص واتساق أزواج التواريخ والمنفذين، وتتحقق BS من الفترة المفتوحة والمصحف. المراجعة بوقت UTC بدقة ميكروثانية، والواجب بوقت CreatedAt من الخادم وDueDate اختياري مستقل من نوع date. فهارس جزئية لغير المحذوف بحسب التسجيل أو التعيين ثم الوقت والمعرف. صلاحيات التطبيق S/I/U دون DELETE/TRUNCATE. لا فرادة يومية ولا حالة إنجاز أو تاريخ تكليف إضافي أو جداول للملخصات.

#### `CircleSessions`

جلسة واحدة لكل حلقة/تاريخ محلي؛ تحفظ المواعيد الفعلية.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CircleId` | `uuid` | required |
| `CircleTeacherId` | `uuid` | required |
| `SessionDate` | `date` | required |
| `StartTime` | `time` | required |
| `EndTime` | `time` | required |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |


#### `AttendanceRecords`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CircleSessionId` | `uuid` | required |
| `StudentEnrollmentId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `Status` | `smallint` | required |
| `Notes` | `text` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |
| `DeletedAt` | `timestamptz` | اختياري |
| `DeletedByUserId` | `uuid` | اختياري |


#### `Examinations`

ناجح/راسب يدوي، لا حد آلي.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `StudentEnrollmentId` | `uuid` | required |
| `CircleTeacherId` | `uuid` | required |
| `CircleId` | `uuid` | required |
| `Title` | `varchar(200)` | required |
| `ExaminationAt` | `timestamptz` | required |
| `Result` | `smallint` | required |
| `Notes` | `text` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |
| `DeletedAt` | `timestamptz` | اختياري |
| `DeletedByUserId` | `uuid` | اختياري |


#### `ExaminationQuestions`

جزء من aggregate الاختبار؛ حذف الاختبار منطقياً يحجب أسئلته أيضاً.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `ExaminationId` | `uuid` | required |
| `QuestionNumber` | `smallint` | required |
| `QuestionText` | `text` | اختياري |
| `MaxScore` | `numeric(8,2)` | اختياري |
| `ObtainedScore` | `numeric(8,2)` | اختياري |
| `Notes` | `text` | اختياري |


### Operations


#### `Notifications`

EntityId مرجع متعدد الأنواع؛ النوع يحدد الكيان، لا FK عام. StudentGuardianId مرجع لفترة الارتباط الأصلية؛ إلزامي للإشعار التعليمي، وتتحقق BS من تطابق StudentId وRecipientUserId مع StudentGuardians.StudentId وGuardians.UserId. حجب الإشعارات عند انتهاء الارتباط الأصلي معتمد في NOT-03.C.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `RecipientUserId` | `uuid` | required |
| `StudentId` | `uuid` | اختياري؛ مطلوب للإشعار التعليمي |
| `StudentGuardianId` | `uuid` | اختياري في الجدول العام؛ مطلوب للإشعار التعليمي؛ FK |
| `MosqueId` | `uuid` | اختياري |
| `Type` | `smallint` | required |
| `Title` | `varchar(200)` | required |
| `Body` | `text` | required |
| `EntityId` | `uuid` | اختياري |
| `CreatedAt` | `timestamptz` | required |
| `ReadAt` | `timestamptz` | اختياري |


#### `UserDevices`

الجهاز مرتبط بالجلسة؛ logout/revoke يعطل الأجهزة المرتبطة. FK مركب SessionId,UserId يفرض تطابق صاحب الجلسة (تفصيل اتساق مستنبط من قرار AUTH). تسجيل Guardian فقط؛ UserId وSessionId ثابتان للسجل؛ عند انتقال FID أو تغيره يعطل التسجيل القديم ويزال FID وتلغى مهامه غير المكتملة وينشأ تسجيل جديد ضمن المعاملة (NOT-05).

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `UserId` | `uuid` | required |
| `SessionId` | `uuid` | required |
| `FirebaseInstallationId` | `text` | nullable UQ؛ إلزامي عند IsActive=true، NULL عند التعطيل |
| `DeviceName` | `varchar(200)` | اختياري |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `LastSeenAt` | `timestamptz` | required |


#### `NotificationOutbox`

مهمة لكل جهاز؛ RecipientUserId يفرض تطابق المستلم بمرجع مركب. حالات Pending, Processing, Accepted, Failed, Cancelled معتمدة في NOT-03.B؛ أرقام enum مؤجلة. ClaimToken جديد لكل حجز، وLeaseUntil لانتهاء الحجز؛ الحقلان موجودان فقط في Processing. تحديث النتيجة مشروط بالحجز الحالي الساري.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `NotificationId` | `uuid` | required |
| `UserDeviceId` | `uuid` | required |
| `RecipientUserId` | `uuid` | required |
| `Status` | `smallint` | required |
| `AttemptCount` | `integer` | required؛ يبدأ 0، زيادة ذرية قبل الإرسال |
| `NextAttemptAt` | `timestamptz` | مطلوب في Pending فقط؛ يساوي CreatedAt أولاً |
| `LeaseUntil` | `timestamptz` | اختياري؛ مطلوب في Processing فقط |
| `ClaimToken` | `uuid` | اختياري؛ مطلوب في Processing فقط |
| `ProcessedAt` | `timestamptz` | مطلوب في Accepted/Failed/Cancelled فقط |
| `LastError` | `text` | اختياري؛ رمز آمن مختصر؛ NULL عند النجاح |
| `CreatedAt` | `timestamptz` | required |


#### `AuditLogs`

من M-09.3 يضيف `AddAuditSnapshots` ثلاثة حقول اختيارية. لا نملأ السجلات القديمة بأسماء اليوم. يقتصر تخزين القيم الجديدة وقراءة التفاصيل بما فيها القديمة على الحقول المسموحة لكل عملية. يُستبعد الهاتف واسما الوالدين ومسارات الملفات والأسرار. لا يغير الترحيل محتوى JSON القديم.

Append-only للتطبيق؛ لا أسرار؛ حفظ الحقول المتغيرة فقط. EntityId مرجع عام وليس FK. نطاق IP وتقليل البيانات وسياسة الاحتفاظ قبل التشغيل.

**تنفيذ M-01.4–M-02.1.** أُضيف الجدول بترحيل `AddAuditLogs`. يحتفظ `UserId` بمعرّف المنفذ. في حدث التهيئة الأول فقط يشير إلى الحساب المنشأ لعدم وجود منفذ مسجل، مع `source = LocalBootstrap`. يستبدل ترحيل `AddMosquesAndAdminAssignments` القيد المؤقت `CK_AuditLogs_NoMosqueYet` بالمفتاح الخارجي المعتمد إلى `Mosques`. يملك حساب التطبيق القراءة والإضافة فقط على الجدول.

| Action | القيمة | البيانات الإضافية |
|---|---:|---|
| InitialSuperAdminCreated | 1 | الدور والحالة ومصدر التهيئة |
| PasswordChanged | 2 | لا قيم قديمة أو جديدة |
| PasswordReset | 3 | لا قيم قديمة أو جديدة |
| AccountActivated | 4 | حالة النشاط قبل التغيير وبعده |
| AccountDeactivated | 5 | حالة النشاط قبل التغيير وبعده |
| MosqueCreated | 6 | بيانات الجامع المدخلة وحالة النشاط |
| MosqueUpdated | 7 | الحقول المتغيرة فقط قبل التعديل وبعده |
| MosqueActivated | 8 | حالة النشاط قبل التغيير وبعده |
| MosqueDeactivated | 9 | حالة النشاط قبل التغيير وبعده |
| MosqueAdminCreated | 10 | اسم الدخول والحالة والدور الثابت |
| MosqueAdminUpdated | 11 | اسم الدخول إن تغيّر |
| MosqueAdminAssigned | 12 | المستخدم وتاريخ التعيين |
| MosqueAdminAssignmentEnded | 13 | تاريخ انتهاء التعيين |
| EducationLevelCreated | 14 | اسم التحصيل الدراسي وترتيبه وحالته |
| EducationLevelUpdated | 15 | الحقول المتغيرة فقط من الاسم والترتيب |
| EducationLevelActivated | 16 | حالة النشاط قبل التغيير وبعده |
| EducationLevelDeactivated | 17 | حالة النشاط قبل التغيير وبعده |
| EducationLevelDeleted | 18 | لقطة بيانات المستوى المحذوف |
| TeacherCreated | 19 | الحساب والملف والعضوية الأولى دون كلمة المرور |
| TeacherUpdated | 20 | تغيّر الاسم أو اسم الدخول أو الصورة |
| TeacherLinked | 21 | المعلم وتاريخ العضوية الجديدة |
| TeacherMembershipEnded | 22 | تاريخ الانتهاء والمنفذ |
| PhoneNumberChanged | 23 | حدث فقط، دون رقم الهاتف |
| StudentCreated | 24 | الحساب وبيانات الطالب والعضوية الأولى دون كلمة المرور |
| StudentUpdated | 25 | الحقول المتغيرة فقط في الملف وبيانات الحساب |
| StudentMembershipEnded | 26 | الحالة والانتهاء قبل التغيير وبعده |
| StudentRejoined | 27 | العضوية السابقة والفترة الجديدة |
| GuardianCreated | 28 | الحساب والملف وأول ربط دون كلمة المرور |
| GuardianUpdated | 29 | تغيّر الاسم واسم الدخول |
| GuardianLinked | 30 | الولي وتاريخ فترة الربط الجديدة |
| GuardianLinkEnded | 31 | تاريخ انتهاء فترة الربط |
| CircleLevelCreated | 32 | اسم المستوى ووصفه وترتيبه وحالته |
| CircleLevelUpdated | 33 | الحقول المتغيرة فقط من الاسم والوصف والترتيب |
| CircleLevelActivated | 34 | حالة المستوى قبل التغيير وبعده |
| CircleLevelDeactivated | 35 | حالة المستوى قبل التغيير وبعده |
| CircleLevelDeleted | 36 | لقطة المستوى المحذوف |
| CircleCreated | 37 | بيانات الحلقة والمستوى والمعلم والمواعيد الأولية |
| CircleUpdated | 38 | الحقول المتغيرة فقط من الاسم والوصف والجنس والمستوى |
| CircleActivated | 39 | حالة التفعيل قبل التغيير وبعده |
| CircleDeactivated | 40 | الحالة مع سبب الإيقاف التلقائي عند وجوده |
| CircleDeleted | 41 | لقطة المسودة غير المستخدمة ومواعيدها |
| CircleTeacherAssigned | 42 | الحلقة والمعلم وعضويته وتاريخ الفترة الجديدة |
| CircleTeacherAssignmentEnded | 43 | الانتهاء وسببه ومعرف الحلقة |
| CircleSchedulesChanged | 44 | الجدول الأسبوعي السابق والجديد |
| StudentEnrolled | 45 | الطالب والعضوية والحلقة ووقت التسجيل الجديد |
| StudentEnrollmentEnded | 46 | الانتهاء وسببه، بما فيه إنهاء عضوية الجامع |
| StudentTransferred | 47 | فترة المصدر والبديل والحلقتان والوقت المشترك والسبب الاختياري |
| RecitationCreated | 48 | الطالب والتسجيل والتعيين والنطاق والوقت والنصوص الاختيارية |
| RecitationUpdated | 49 | الحقول المتغيرة فقط قبل التعديل وبعده |
| RecitationDeleted | 50 | وقت الحذف المنطقي قبل التغيير وبعده |
| RevisionCreated | 51 | المصدر والوقت والنطاق والنصوص الاختيارية |
| RevisionUpdated | 52 | الحقول المتغيرة فقط قبل التعديل وبعده |
| RevisionDeleted | 53 | وقت الحذف المنطقي |
| HomeworkCreated | 54 | المصدر والنطاق والوصف وتاريخ الاستحقاق |
| HomeworkUpdated | 55 | الحقول المتغيرة فقط قبل التعديل وبعده |
| HomeworkDeleted | 56 | وقت الحذف المنطقي |

يوسع AddRevisionsAndHomeworks قيد التدقيق إلى 56، بنوع RevisionRecord أو HomeworkRecord ومعرّف السجل والجامع والمنفذ الفعلي. تحفظ الكتابة وAudit والإشعار وOutbox ذرياً، دون حدث عند عدم التغيير أو تكرار الحذف المخوّل. تتراجع Down عند وجود أكواد 51..56 التي لا يقبلها القيد السابق، مع حفظ الجدولين والتدقيق.

يوسّع AddRecitationRecords قيد التدقيق إلى 50، بنوع RecitationRecord ومعرّف السجل والمنفذ الفعلي وMosqueId. تحفظ العملية وAudit والإشعار وOutbox ذرياً، دون حدث جديد عند PATCH بلا تغيير أو تكرار DELETE. تتراجع Down في معاملة عند وجود أكواد التدقيق الأحدث التي لا يقبلها القيد السابق؛ لا تمسح Audit لتجاوز ذلك.

يوسع `AddStudentEnrollments` قيد التدقيق إلى 47. نوع الأحداث الثلاثة `StudentEnrollment` بمعرف الفترة، مع المنفذ وMosqueId. يحمل نقل الطالب معرّفي الفترتين ويحفظ في معاملة واحدة مع التغيير؛ لا بيانات دخول أو كلمات مرور في اللقطات.

يوسع AddCircles قيد التدقيق إلى 44. نوع الحلقات والمواعيد Circle بمعرف الحلقة، ونوع عمليات التعيين CircleTeacherAssignment بمعرف الفترة. تحمل الأحداث المنفذ وMosqueId وتحفظ في المعاملة نفسها مع إيقاف الحساب أو إنهاء العضوية حيث ينطبق؛ لا حفظ مستقل لخدمة دورة حياة الحلقات.

يوسّع `AddCircleLevels` قيد التدقيق إلى 36، بنوع CircleLevel ومعرف المستوى وMosqueId للجامع والمنفذ الحالي. يحفظ التغيير والتدقيق في معاملة واحدة، ولا ينتج الطلب بلا تغيير فعلي تدقيقاً أو نسخة جديدة.

يوسّع `AddGuardians` قيد التدقيق إلى 31. نوع الإنشاء والتعديل `Guardian`، ونوع الربط والفك `StudentGuardianLink` بمعرف الفترة، مع MosqueId لنطاق العملية. تحفظ الكتابة والتدقيق ذرياً؛ لا حذف فعلي للفترات.

يوسّع ترحيل `AddMosqueAuditActions` قيد `CK_AuditLogs_Action` لقبول أكواد الجوامع. تكون `EntityType` مساوية لـ `Mosque` ويربط `MosqueId` السجل بنطاق الجامع. تحفظ العملية وتدقيقها ضمن معاملة واحدة.

يوسّع `AddMosqueAdminAuditActions` القيد لقبول القيم 10 إلى 13. تُسجّل عمليات حساب المدير بنوع `User` وعمليات تعيينه بنوع `MosqueAdminAssignment` ومعرّف التعيين ونطاق الجامع. يعتمد تعديل الحساب على `ConcurrencyStamp` القياسي في Identity. يحمل طلب التعديل النسخة التي قرأها العميل، وتبقى النسخة الفارغة `null` مقبولة للحسابات القديمة التي تحملها.

يوسّع `AddEducationLevels` قيد التدقيق لقبول الأكواد 14 إلى 18 دون تغيير القيم السابقة. تحمل عمليات القاموس `EntityType=EducationLevel` ومعرّف المستوى، وتبقى `MosqueId=null` لأنه قاموس مركزي. يُحفظ التغيير والتدقيق في المعاملة نفسها، ويحفظ الحذف لقطة البيانات السابقة.

| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `bigint` | PK |
| `UserId` | `uuid` | required |
| `ActorName` | `varchar(256)` | اسم المنفّذ وقت الحدث، اختياري للسجلات السابقة |
| `StudentId` | `uuid` | اختياري، مرجع تاريخي بلا قيد حذف أو FK |
| `StudentName` | `varchar(200)` | اسم الطالب المعني وقت الحدث إن وُجد |
| `MosqueId` | `uuid` | اختياري |
| `Action` | `smallint` | required |
| `EntityType` | `varchar(100)` | required |
| `EntityId` | `varchar(100)` | required |
| `OldValues` | `jsonb` | اختياري |
| `NewValues` | `jsonb` | اختياري |
| `IpAddress` | `inet` | اختياري |
| `CreatedAt` | `timestamptz` | required |


يوسّع `AddTeachers` قيد التدقيق إلى 23. تحمل أحداث المعلم والعضوية MosqueId للنطاق، وتحمل إدارة الحساب المحلي أحداث الحساب السابقة نفسها 3 و4 و5 مع MosqueId. يظل تعديل الهاتف الذاتي حدث User خاصاً بالحساب ضمن معاملة واحدة، دون إلغاء الجلسات.

### Library


#### `EducationalCategories`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `Name` | `varchar(150)` | required |
| `Description` | `text` | اختياري |
| `ImagePath` | `varchar(500)` | اختياري |
| `DisplayOrder` | `integer` | required |
| `IsActive` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `EducationalContents`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `CategoryId` | `uuid` | required |
| `Title` | `varchar(200)` | required |
| `Description` | `text` | اختياري |
| `CoverImagePath` | `varchar(500)` | اختياري |
| `DisplayOrder` | `integer` | required |
| `IsPublished` | `boolean` | required |
| `CreatedAt` | `timestamptz` | required |
| `CreatedByUserId` | `uuid` | required |
| `UpdatedAt` | `timestamptz` | اختياري |
| `UpdatedByUserId` | `uuid` | اختياري |


#### `EducationalSections`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `ContentId` | `uuid` | required |
| `Title` | `varchar(200)` | required |
| `Body` | `text` | اختياري |
| `DisplayOrder` | `integer` | required |
| `CreatedAt` | `timestamptz` | required |
| `UpdatedAt` | `timestamptz` | اختياري |


#### `EducationalAttachments`


| الحقل | نوع PostgreSQL | القيد/الإلزام |
|---|---|---|
| `Id` | `uuid` | PK |
| `SectionId` | `uuid` | required |
| `UploadId` | `uuid` | required, UNIQUE. معرّف العملية ثابت عند إعادة المحاولة |
| `OriginalSha256` | `bytea` | required, 32 bytes. بصمة الملف الأصلي قبل المعالجة |
| `FileType` | `smallint` | required. صورة 1، صوت 2 |
| `FilePath` | `varchar(500)` | required |
| `FileSizeBytes` | `bigint` | required |
| `DisplayOrder` | `integer` | required |
| `CreatedAt` | `timestamptz` | required |


## 2. المفاتيح الخارجية (FK)

كل سطر يعني مرجعاً من الجدول التابع إلى المفتاح المذكور. العلاقة N:1 ما لم يوجد قيد فريد. مفتاح ذو حقول متعددة مرجع مركب واحد. حقول المراجع الاختيارية تتبع NULL؛ مستوى الحلقة اختياري مع MosqueId غير قابل لـ NULL.

| الجدول التابع | الحقول | المرجع |
|---|---|---|
| `AspNetUserRoles` | `UserId` | `AspNetUsers(Id)` |
| `AspNetUserRoles` | `RoleId` | `AspNetRoles(Id)` |
| `AspNetUserClaims` | `UserId` | `AspNetUsers(Id)` |
| `AspNetRoleClaims` | `RoleId` | `AspNetRoles(Id)` |
| `AspNetUserLogins` | `UserId` | `AspNetUsers(Id)` |
| `AspNetUserTokens` | `UserId` | `AspNetUsers(Id)` |
| `UserSessions` | `UserId` | `AspNetUsers(Id)` |
| `RefreshTokens` | `SessionId` | `UserSessions(Id)` |
| `RefreshTokens` | `ReplacedByTokenId` | `RefreshTokens(Id)` |
| `UserDevices` | `SessionId,UserId` | `UserSessions(Id,UserId)` |
| `MosqueAdmins` | `MosqueId` | `Mosques(Id)` |
| `MosqueAdmins` | `UserId` | `AspNetUsers(Id)` |
| `Teachers` | `UserId` | `AspNetUsers(Id)` |
| `TeacherMosques` | `TeacherId` | `Teachers(Id)` |
| `TeacherMosques` | `MosqueId` | `Mosques(Id)` |
| `Students` | `UserId` | `AspNetUsers(Id)` |
| `Students` | `EducationLevelId` | `EducationLevels(Id)` |
| `StudentMosques` | `StudentId` | `Students(Id)` |
| `StudentMosques` | `MosqueId` | `Mosques(Id)` |
| `Guardians` | `UserId` | `AspNetUsers(Id)` |
| `StudentGuardians` | `StudentId` | `Students(Id)` |
| `StudentGuardians` | `GuardianId` | `Guardians(Id)` |
| `CircleLevels` | `MosqueId` | `Mosques(Id)` |
| `Circles` | `MosqueId` | `Mosques(Id)` |
| `Circles` | `LevelId,MosqueId` | `CircleLevels(Id,MosqueId)` |
| `CircleTeachers` | `CircleId,MosqueId` | `Circles(Id,MosqueId)` |
| `CircleTeachers` | `TeacherMosqueId,MosqueId` | `TeacherMosques(Id,MosqueId)` |
| `CircleSchedules` | `CircleId` | `Circles(Id)` |
| `CircleSuspensionPeriods` | `CircleId` | `Circles(Id)` |
| `StudentEnrollments` | `StudentMosqueId,MosqueId` | `StudentMosques(Id,MosqueId)` |
| `StudentEnrollments` | `CircleId,MosqueId` | `Circles(Id,MosqueId)` |
| `CircleSessions` | `CircleId` | `Circles(Id)` |
| `CircleSessions` | `CircleTeacherId,CircleId` | `CircleTeachers(Id,CircleId)` |
| `AttendanceRecords` | `CircleSessionId,CircleId` | `CircleSessions(Id,CircleId)` |
| `AttendanceRecords` | `StudentEnrollmentId,CircleId` | `StudentEnrollments(Id,CircleId)` |
| `ExaminationQuestions` | `ExaminationId` | `Examinations(Id)` |
| `Notifications` | `RecipientUserId` | `AspNetUsers(Id)` |
| `Notifications` | `StudentId` | `Students(Id)` |
| `Notifications` | `StudentGuardianId` | `StudentGuardians(Id)` |
| `Notifications` | `MosqueId` | `Mosques(Id)` |
| `UserDevices` | `UserId` | `AspNetUsers(Id)` |
| `NotificationOutbox` | `NotificationId,RecipientUserId` | `Notifications(Id,RecipientUserId)` |
| `NotificationOutbox` | `UserDeviceId,RecipientUserId` | `UserDevices(Id,UserId)` |
| `AuditLogs` | `UserId` | `AspNetUsers(Id)` |
| `AuditLogs` | `MosqueId` | `Mosques(Id)` |
| `EducationalContents` | `CategoryId` | `EducationalCategories(Id)` |
| `EducationalSections` | `ContentId` | `EducationalContents(Id)` |
| `EducationalAttachments` | `SectionId` | `EducationalSections(Id)` |
| `RecitationRecords` | `StudentEnrollmentId,CircleId` | `StudentEnrollments(Id,CircleId)` |
| `RecitationRecords` | `CircleTeacherId,CircleId` | `CircleTeachers(Id,CircleId)` |
| `RevisionRecords` | `StudentEnrollmentId,CircleId` | `StudentEnrollments(Id,CircleId)` |
| `RevisionRecords` | `CircleTeacherId,CircleId` | `CircleTeachers(Id,CircleId)` |
| `HomeworkRecords` | `StudentEnrollmentId,CircleId` | `StudentEnrollments(Id,CircleId)` |
| `HomeworkRecords` | `CircleTeacherId,CircleId` | `CircleTeachers(Id,CircleId)` |
| `Examinations` | `StudentEnrollmentId,CircleId` | `StudentEnrollments(Id,CircleId)` |
| `Examinations` | `CircleTeacherId,CircleId` | `CircleTeachers(Id,CircleId)` |
| `Mosques` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `Mosques` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `MosqueAdmins` | `AssignedByUserId` | `AspNetUsers(Id)` |
| `TeacherMosques` | `JoinedByUserId` | `AspNetUsers(Id)` |
| `TeacherMosques` | `EndedByUserId` | `AspNetUsers(Id)` |
| `StudentMosques` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `StudentGuardians` | `LinkedByUserId` | `AspNetUsers(Id)` |
| `Circles` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `Circles` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `CircleTeachers` | `AssignedByUserId` | `AspNetUsers(Id)` |
| `StudentEnrollments` | `EnrolledByUserId` | `AspNetUsers(Id)` |
| `StudentEnrollments` | `EndedByUserId` | `AspNetUsers(Id)` |
| `RecitationRecords` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `RecitationRecords` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `RecitationRecords` | `DeletedByUserId` | `AspNetUsers(Id)` |
| `RevisionRecords` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `RevisionRecords` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `RevisionRecords` | `DeletedByUserId` | `AspNetUsers(Id)` |
| `HomeworkRecords` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `HomeworkRecords` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `HomeworkRecords` | `DeletedByUserId` | `AspNetUsers(Id)` |
| `CircleSessions` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `AttendanceRecords` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `AttendanceRecords` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `AttendanceRecords` | `DeletedByUserId` | `AspNetUsers(Id)` |
| `Examinations` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `Examinations` | `UpdatedByUserId` | `AspNetUsers(Id)` |
| `Examinations` | `DeletedByUserId` | `AspNetUsers(Id)` |
| `EducationalContents` | `CreatedByUserId` | `AspNetUsers(Id)` |
| `EducationalContents` | `UpdatedByUserId` | `AspNetUsers(Id)` |

## 3. المفاتيح الفريدة والقيود

### Unique / alternate keys

| الجدول | المفتاح |
|---|---|
| AspNetUsers | NormalizedUserName؛ فريد عالمي |
| AspNetRoles | NormalizedName |
| AspNetUserRoles | UserId بالإضافة إلى PK المركب |
| Teachers / Students / Guardians | UserId لكل جدول؛ الخدمة تمنع عدم توافق الدور أو إنشاء ملفات عبر أدوار مختلفة |
| EducationLevels | Name بعد تطبيع متفق عليه |
| CircleLevels / Circles | (MosqueId, Name) بعد تطبيع الاسم؛ لا تكرار داخل الجامع |
| CircleSessions | (CircleId, SessionDate) |
| ExaminationQuestions | (ExaminationId, QuestionNumber) |
| UserDevices | FirebaseInstallationId (nullable؛ القيم غير NULL فريدة) |
| RefreshTokens | TokenHash |
| NotificationOutbox | (NotificationId, UserDeviceId) |

المفاتيح البديلة المركبة المطلوبة للمراجع: CircleLevels(Id,MosqueId)، Circles(Id,MosqueId)، TeacherMosques(Id,MosqueId)، StudentMosques(Id,MosqueId)، CircleTeachers(Id,CircleId)، StudentEnrollments(Id,CircleId)، CircleSessions(Id,CircleId)، Notifications(Id,RecipientUserId)، UserDevices(Id,UserId)، UserSessions(Id,UserId) (تفصيل اتساق مستنبط). تعرف كـ UNIQUE/alternate keys وفق EF Core. لا تكفي FK منفصلة على كل عمود.

### Partial Unique Indexes

| الجدول | الأعمدة | الشرط |
|---|---|---|
| MosqueAdmins | MosqueId, UserId | EndedAt IS NULL |
| TeacherMosques | MosqueId, TeacherId | EndedAt IS NULL |
| StudentMosques | StudentId | EndedAt IS NULL |
| StudentEnrollments | StudentMosqueId | EndedAt IS NULL |
| StudentGuardians | StudentId | EndedAt IS NULL |
| CircleTeachers | CircleId | EndedAt IS NULL |
| AttendanceRecords | CircleSessionId, StudentEnrollmentId | DeletedAt IS NULL |
| UserDevices | SessionId | IsActive = true |

لا unique يومي للتسميع أو المراجعة أو الاختبار. قيد StudentEnrollments وحده لا يمنع التسجيل تحت عضوية جامع منتهية؛ يجب إغلاق التسجيل عند إنهاء العضوية والتحقق من العضوية النشطة مع قفل متسق.

### Check Constraints

| مجال | القاعدة |
|---|---|
| Gender | 1 Male، 2 Female |
| JuzNumber | 1..30 |
| FromPage, ToPage | FromPage >= 1 وToPage >= FromPage؛ الحد الأعلى وتوافق الجزء بعد اعتماد المصحف |
| Attendance Status | 1 Present، 2 Absent، 3 Excused |
| Examination Result | 1 Passed، 2 Failed |
| Marks | كلا القيمتين NULL أو كلتاهما موجودة؛ MaxScore > 0 و0 <= ObtainedScore <= MaxScore (اقتران القيم تفصيل مقترح للتنفيذ) |
| QuestionNumber | >= 1، سؤال واحد على الأقل تتحقق منه الخدمة |
| DayOfWeek | 0..6، السبت 0 والجمعة 6 |
| Schedule/Session | EndTime > StartTime ضمن اليوم |
| Membership/Assignment | EndedAt IS NULL أو >= تاريخ البداية |
| UserSessions | ExpiresAt > CreatedAt، RevokedAt/LastUsedAt لا تسبق CreatedAt عند وجودها |
| UserDevices | (IsActive = true وFirebaseInstallationId IS NOT NULL) أو (IsActive = false وFirebaseInstallationId IS NULL) |
| Outbox | AttemptCount >= 0؛ الحالات الخمس في NOT-03.B؛ LeaseUntil وClaimToken موجودان معاً في Processing فقط |
| FileType / FileSizeBytes | 1 Image، 2 Audio؛ حجم موجب |
| Deletion metadata | DeletedAt وDeletedByUserId كلاهما موجود أو كلاهما NULL (تفصيل تنفيذ مقترح) |

اعتمدت قيم StudentMosques.Status في M-03.3، وقيم Notifications.Type وNotificationOutbox.Status في M-05.2 كما أدناه. ثُبتت قيم AuditLogs.Action في قاموس الجدول ووصلت إلى 63 مع M-06.2 (48..50 للتسميع، 51..53 للمراجعة، 54..56 للواجبات، 57..60 للحضور والجلسة، 61..63 للاختبارات). عند إضافة عمليات جديدة يُحدّث قيد التحقق دون إعادة ترقيم القيم الموجودة. يجب منع إدخال enum غير معرف. قواعد العمل العابرة للصفوف: الدور، الجنس، العضوية النشطة، زمن التعيين، السجل المغلق، صاحب الارتباط، معلم واحد لكل حلقة نشطة (الفهرس يضمن **على الأكثر** واحداً، الخدمة تضمن وجوده)، وعدم تعديل معلم جديد لسجلات السابق. لا triggers لمنطق العمل الاعتيادي؛ معاملات وأقفال وتحقق BS.

ترقيم Notifications.Type المعتمد في M-05.2:

| النوع | القيمة |
|---|---|
| RecitationCreated / RecitationUpdated / RecitationDeleted | 1 / 2 / 3 |
| RevisionCreated / RevisionUpdated / RevisionDeleted | 4 / 5 / 6 |
| HomeworkCreated / HomeworkUpdated / HomeworkDeleted | 7 / 8 / 9 |
| ExaminationCreated / ExaminationUpdated / ExaminationDeleted | 10 / 11 / 12 |
| AbsenceRecorded | 13 |
| AttendanceCorrected | 14 |

حالات Outbox: Pending=1، Processing=2، Accepted=3، Failed=4، Cancelled=5. الترقيم لا يغير مصفوفة الحضور أو معنى قبول FCM؛ لا تنفيذ للإرسال أو الحجز في M-05.2.

ينفذ `20261219212923_AddNotificationFoundation` الجداول الثلاثة وFK الثمانية المحددة في المخطط، جميعها Restrict، دون تغيير الجداول السابقة أو أكواد Audit. أعمدة StudentId وStudentGuardianId وMosqueId وEntityId تبقى nullable في النموذج العام، ويستلزم CHECK وجودها للأنواع التعليمية المدعومة حالياً. تفرض قيود المحتوى العنوان غير الفارغ حتى 200 محرف، والنص غير الفارغ، وعدم سبق ReadAt للإنشاء. تتحقق مطابقة الطالب والمستلم والجامع والربط في BS؛ لا تكفي FK المنفصلة لإثباتها.

يفرض UserDevices ملكية الجلسة بالمفتاح المركب، وFID فريداً غير فارغ من NULL عند النشاط وNULL عند التعطيل، وتسجيلاً فعالاً واحداً للجلسة. لا يعاد استخدام صف التسجيل القديم ولا تحذف سجلاته في هذه الدفعة. لا تفسر قيمة FID أو تضيف حداً لطولها من هذا الترحيل. يفرض Outbox تطابق المستلم مع الإشعار والجهاز بمفتاحين مركبين، وفرادة NotificationId/UserDeviceId، وAttemptCount غير سالب. يوجد NextAttemptAt في Pending فقط، وLeaseUntil/ClaimToken معاً في Processing فقط، وProcessedAt في الحالات النهائية فقط؛ تمسح بيانات الحجز والموعد عند الإلغاء. Accepted لا يحتفظ بـLastError. حدود المحاولات وتنفيذ الحجز والاحتفاظ لمرحلة M-07.

أضيفت فهارس المستلم/وقت الإنشاء/Id، وغير المقروء الجزئي بصورة مستقلة، وStudentGuardianId، وCreatedAt/Id للتنظيف، وPending/Processing الجزئيان، وفهارس FK والفرادة. يمنح notifications-grants.sql حساب التطبيق SELECT/INSERT/UPDATE فقط للجداول الثلاثة دون DELETE أو TRUNCATE؛ تضاف صلاحية تنظيف Notifications/Outbox مع خدمة الاحتفاظ في M-07. لا حذف تعاقبي. Down المولد يحذف Outbox ثم Notifications ثم UserDevices؛ فحص Up/Down/Up يطبق على القاعدة المعزولة الفارغة قبل بيانات الحالات، وليس تراجعاً عن بيانات التطوير.

## 4. فهارس القراءة المقترحة

| الجدول | المفتاح المقترح |
|---|---|
| MosqueAdmins | UserId, MosqueId (نشط) |
| TeacherMosques | TeacherId, MosqueId (نشط) |
| StudentMosques | MosqueId, StudentId (نشط) |
| StudentEnrollments | CircleId, EndedAt (أو partial نشط) |
| StudentGuardians | GuardianId, EndedAt (أو partial نشط) |
| CircleTeachers | TeacherMosqueId, EndedAt (أو partial نشط) |
| RecitationRecords | StudentEnrollmentId, RecitationAt, Id |
| RevisionRecords | StudentEnrollmentId, RevisionAt, Id |
| HomeworkRecords | StudentEnrollmentId, CreatedAt, Id |
| AttendanceRecords | StudentEnrollmentId, CircleSessionId |
| Examinations | StudentEnrollmentId, ExaminationAt, Id |
| Notifications | RecipientUserId, CreatedAt, Id؛ partial غير مقروء؛ StudentGuardianId (NOT-03.C)؛ CreatedAt, Id للتنظيف (NOT-06) |
| NotificationOutbox | Partial Index (NextAttemptAt, Id) للمهام Pending؛ Partial Index (LeaseUntil, Id) للمهام Processing — معتمدان NOT-03.B |
| AuditLogs | (CreatedAt, Id)، (MosqueId, CreatedAt, Id)، (UserId, CreatedAt, Id)، (StudentId, CreatedAt, Id)، (EntityType, EntityId) |
| UserSessions | UserId, RevokedAt |
| RefreshTokens | TokenHash unique؛ SessionId لتتبع الجلسة |
| UserDevices | UserId, IsActive؛ SessionId |

افحص فهارس FK من EF وPK وUnique قبل إضافة فهرس مكرر. PostgreSQL لا ينشئ فهرساً على كل عمود FK تلقائياً. الفهارس المرشحة تقاس باستعلامات واقعية وEXPLAIN ANALYZE. ترتيب مستقر للترقيم (التاريخ ثم Id)، 30 افتراضياً و100 حداً أقصى.

## 5. الحذف والتاريخ

- Restrict/NoAction للعلاقات التجارية والتاريخية، لا cascade من الجامع أو الطالب أو الحلقة. سلوك Identity القياسي يُراجع منفصلاً كي لا يحذف تاريخاً تجارياً. حذف الحساب المرتبط بتدقيق أو تاريخ مرفوض؛ إيقاف الحساب بدلاً منه.
- الحذف النهائي للطالب/المعلم/الحلقة التي أنشئت بالخطأ فقط إذا لم ترتبط بتاريخ أو علاقات مانعة. إنشاء الطالب عادة ينشئ عضوية؛ حذفها مع الحساب يحتاج تعريفاً صريحاً للعضوية الابتدائية غير التاريخية، وإلا يرفض الحذف ويستخدم الإيقاف. لا حذف نهائي لحساب مشترك من مدير جامع.
- إغلاق التسجيل يمنع تعديل/حذف جميع سجلاته حتى للمدير. Soft Delete للعمليات التعليمية المفتوحة بما فيها الحضور والاختبارات؛ استبعاد المحذوف من القراءة والإحصاءات، وتسجيل التدقيق. أسئلة الاختبار تُدار داخل aggregate؛ لا تظهر عند حذف الجذر.
- لا حذف للسجلات التاريخية عند تغيير المعلم أو الجدول الأسبوعي أو المستوى. تغيير المستوى مسموح ويعرض مستواه الحالي في التقارير. القاموس المرتبط بطلاب/حلقات يوقف ولا يحذف.
- محتوى المكتبة يمكن إلغاء نشره أو حذفه بواسطة SuperAdmin، وتنظيف الملفات المرتبطة بأمان. الجلسات الملغاة ومهام Outbox تحتاج سياسة تنظيف. سجل التدقيق لا يحذف عبر التطبيق.

## 6. المعاملات والتزامن

معاملة واحدة لإنشاء الحساب والملف والعضوية، النقل، تعيين المعلم، الحضور الجماعي، حفظ الاختبار وأسئلته، حفظ السجل والإشعار والمهام والتدقيق، وإعادة كلمة المرور وإلغاء الجلسات. لا FCM داخل المعاملة. Scoped DbContext واحد؛ تنسيق UserManager مع UoW.

Read Committed افتراضياً. في النقل وتعديل السجل تستخدم العمليات المتنافسة نفس قفل التسجيل/الطالب ثم تعيد التحقق من الحالة؛ Partial Unique يمنع التسجيل المزدوج لكن لا يغني عن هذا القفل. عمليات تغيير المعلم تستخدم قفل الحلقة نفسه الذي يعتمد عليه تحقق الكتابة عند الحاجة. Optimistic Concurrency باستخدام xmin ونسخة العميل؛ 409 عند التعارض، ورفض تعديل السجل المغلق. اختبار rollback وأقفال متزامنة على PostgreSQL حقيقي.

## 7. نقاط تنفيذية مفتوحة يجب ألا تتحول إلى قرارات ضمنية

- كشف refresh token reuse وربط الجهاز بالجلسة معتمدان في AUTH؛ يبقى تنظيف تاريخ رموز المصادقة؛ انتقال FID بين الحسابات والجلسات معتمد في NOT-05.
- Claim/lease وحالات Outbox واحتمال تكرار FCM معتمدة في NOT-03.B؛ سحب الربط والتزامن في NOT-03.C معتمدان؛ retry/backoff معتمدة (NOT-04)، وتقليل التكرار والتنظيف (NOT-06) معتمدان.
- حُسم مرجع المصحف والجزء/الصفحات في M-05.1 أعلاه؛ تبقى أرقام Status وType وAction للميزات غير المنفذة وأطوال/قيود الأسماء ووقت الجامع المحلي عند الحاجة. تُراعى قرارات العضويات والجنس والحذف المعتمدة في دفعاتها؛ صلاحيات الإنشاء والحذف المنطقي موثقة في 07.
- تطابق MosqueId/StudentId في Notifications يثبت عبر سياق الحدث والعضوية الموثوقة في BS؛ FK مستقل لا يثبت أن الطالب ينتمي للجامع. Audit EntityId وNotification EntityId مراجع متعددة الأنواع لا FK عامة.
- حماية حسابات الأطفال وملفاتهم، الاحتفاظ والتدقيق والنسخ الاحتياطي. المخطط لا يعد SQL معتمداً أو اختباراً لسلامة قاعدة البيانات قبل migrations والاختبارات.

## 8. تحديثات معتمدة بعد AUTH وAPI-14

- RefreshTokens هو الجدول رقم 38؛ لا RefreshTokenHash داخل UserSessions. UserDevices.SessionId إلزامي. قيد FK المركب مع UserId موضح هنا كتفصيل تنفيذ منطقي، يحتاج اختباراً.
- منع تكرار مواعيد اليوم الواحد للحلقة: فهرس فريد على CircleId,DayOfWeek عند غياب ValidTo، مع حفظ النسخ المغلقة. الحلقة النشطة تتطلب تعيين معلم واحد وموعداً واحداً على الأقل.
- حفظ الحضور الجزئي PATCH؛ السجل غير المرسل لا يتغير؛ لا حالة رابعة. version على السجلات المعدلة.
- الإشعارات تنظف بعد 3 أشهر تقويمية UTC من CreatedAt مع المهام التابعة، يومياً وعند بدء التطبيق على دفعات حتى 500، وتستبعد من API عند الانتهاء حتى قبل الحذف؛ لا حذف آلي Audit في MVP، سياسة خصوصية قبل الإنتاج.
- راجع 06/07/08/09 لبقية العقود والقرارات؛ لم يكتب SQL أو migrations.


## تحديث NOT-01 (معتمد)

NOT-01: يلزم تمييز فترة ارتباط ولي الأمر التي نشأ فيها الإشعار لمنع إحيائه عند إعادة الربط. آلية الحقول والقيود اعتمدت لاحقاً في NOT-03.C.

## تحديث NOT-02 (معتمد)
Title وBody في Notifications بصيغة Snapshot لا يتغيران بتصحيح السجل؛ ReadAt عند فتح التفاصيل بنجاح. لا جدول Templates. لا تغيير بنيوي.

## تحديث NOT-03.A (معتمد)
لا حقول أو جداول جديدة في هذه الخطوة. معاملة واحدة للحدث والتدقيق والإشعار ومهام Outbox المطلوبة لكل جهاز مؤهل، لا commit مستقل للإشعارات، مع Batch Queries للأولياء والأجهزة في العمليات الجماعية. لم تتغير بنية ERD أو schema.json في NOT-03.A؛ حجز المهام وفترة الارتباط اعتمدا لاحقاً في NOT-03.B/C.

## تحديث NOT-03.B (معتمد)
أضيف الحقلان LeaseUntil وClaimToken إلى قاموس NotificationOutbox وschema.json ومخطط ERD_05_Operations؛ لا جدول أو FK جديد. الحجز الذري عبر FOR UPDATE SKIP LOCKED ومعاملة قصيرة، والاستعادة بعد انتهاء الحجز وتحديث النتائج المشروط به. اعتمدت الفهارس الجزئية والحالات المنطقية؛ أرقام enum مفتوحة؛ سياسة المحاولات اعتمدت في NOT-04. Polling 10s، Lease 60s، FCM Timeout 15s في Configuration. آلية ربط الإشعار بفترة StudentGuardians اعتمدت لاحقاً في NOT-03.C. لا migration منفذة.

## تحديث NOT-03.C (معتمد)
StudentGuardianId في Notifications (uuid nullable في الجدول العام، إلزامي للتعليمي)، FK إلى StudentGuardians.Id وفهرس على الحقل. BS يضمن تطابق الطالب والمستلم مع فترة الارتباط (GuardianId يشير إلى Guardians.Id وليس UserId)، ويمنع قراءة/إرسال إشعار تعليمي بلا مرجع صحيح. حفظ تاريخ الارتباط، سجل جديد عند إعادة الربط. قفل صف Students في معاملات الإنشاء والربط وفكه، وترتيب ثابت في الجماعي وإعادة تحقق بعد القفل. انتهاء الارتباط وإلغاء Pending/Processing جماعياً ومسح بيانات الحجز وAudit ضمن معاملة واحدة. حجب القراءة بالاستعلام، لا IsHidden/IsDeleted. لا جدول جديد؛ 38 جدولاً و85 FK. تفاصيل القيود التنفيذية للأنواع وأرقام enum مؤجلة، لا migration منفذة.

## تحديث NOT-04 (معتمد)
لا تغيير في أعمدة أو أنواع أو علاقات schema/ERD. دلالة AttemptCount وNextAttemptAt وProcessedAt وLastError مبينة في القاموس و10؛ لا حقل ExpiresAt. خمسة محاولات وعمر 60 دقيقة من CreatedAt، وحدود الإرسال من Configuration. تحديث عداد المحاولات قبل FCM ذري ومشروط بالحجز والأهلية، واستعادة المهام المنتهية مع إنهائها Failed عند نفاد الحدود. جميع انتقالات الحالة تلتزم بمسح حقول الحجز والموعد خارج Pending/Processing حسب دلالتها. عند إلغاء المهام جماعياً تعبئة ProcessedAt. تعطيل تسجيل غير صالح مشروط بمعرف التسجيل والجلسة ووجهة الإرسال الأصلية؛ تفاصيل التسجيل معتمدة في NOT-05. اختبار القيود وخطط الاستعلام وأرقام enum عند التنفيذ؛ لا migration منفذة.

## تحديث NOT-05 (معتمد)
استبدال FcmToken بـ FirebaseInstallationId nullable unique؛ فهرس فريد جزئي على SessionId للتسجيلات الفعالة وقيد اتساق النشاط/وجود FID. ملكية سجل الجهاز ثابتة؛ تعطيل وإلغاء مهام وإنشاء تسجيل جديد عند تغير الوجهة أو الجلسة، مع الحفاظ على المراجع التاريخية. تحديث schema.json وERD_05_Operations؛ 38 جدولاً و85 FK دون تغيير. تفاصيل القيود في القاموس و10؛ لا migration أو اختبار منفذ.

## تحديث NOT-06 (معتمد)
فهرس Notifications(CreatedAt, Id) لخدمة التنظيف؛ فهرس Outbox الفريد الحالي يخدم حذف المهام التابعة. لا تغيير لحقول أو أنواع أو FK أو سياسة Cascade؛ schema.json والمخططات تصف الحقول والعلاقات ولا يلزم تعديلها لفهرس موثق في هذا القاموس. حذف Outbox ثم Notifications داخل معاملة لكل دفعة حتى 500، مع أقفال الصفوف وSKIP LOCKED وتجاوز الحجز الساري؛ لا حذف للسجلات التعليمية أو AuditLogs. مدة الاحتفاظ ثلاثة أشهر تقويمية UTC من الإنشاء، ونفس معيار الانتهاء في القراءة والتنظيف. خطة الاستعلام وحدود الأشهر والتزامن مؤجلة للاختبار. 38 جدولاً و85 FK؛ لا migration منفذة.

## تحديث NOT-07 (معتمد)
لا تغيير للحقول أو العلاقات أو الفهارس؛ 38 جدولاً و85 FK. اعتماد تنسيق أقفال تسجيلات الأجهزة المختارة مع تعطيلها عند إنشاء Outbox، والتحقق من النشاط تحت القفل وترتيب ثابت مع الأقفال الأخرى. اختبار التزامن والفهارس ودلالة CreatedAt في UTC + ثلاثة أشهر تقويمية (لا 90 يوماً ولا طرح أشهر من الآن دون تكافؤ). لا migration منفذة.

## تحديث FS-01 (معتمد)
LogoPath وProfileImagePath وImagePath وCoverImagePath وFilePath تحفظ Relative Storage Keys يولدها الخادم، لا absolute path أو مسار يختاره العميل. EducationalAttachments يحتفظ بـ FileType وFileSizeBytes؛ لا bytes في DB ولا حقول metadata إضافية للصور المفردة. لا جدول Files/GeneratedReports، ولا تعديل للحقول أو القيود أو schema.json أو ERD. الإجمالي 38 جدولاً و85 FK. راجع 11.

## تحديث FS-02 (معتمد)
مراجع الصور النهائية storage keys بامتداد .webp، المرفقات الصوتية .mp3؛ FileType للمرفق يعبر عن نوعه الفعلي، FileSizeBytes عن الحجم المحفوظ الفعلي بالـ bytes بعد المعالجة (لا multipart). الحدود والتحقق في 11 منطق BS/API؛ لا حقل جديد أو تعديل Schema/ERD. 38 جدولاً و85 FK.

## تحديث FS-03 المبسطة (معتمد)
لا تعديل Schema/ERD. تبقى مفاتيح الملفات النسبية الحالية؛ كل ملف بديل يحصل على UUID جديد، لا إعادة استخدام مفتاح قديم. حفظ مرجع الملف وAudit وتحقق Version ضمن معاملة قصيرة؛ الملف الجديد مكتمل قبل commit. لا جدول عام للملفات أو queue حذف أو أعمدة حالات تخزين. 38 جدولاً و85 FK.


## تنفيذ الحضور M-06.1

ولّد EF Core الترحيل 20261222115018_AddAttendance من الموديلات والإعدادات، ثم روجع الكود وSQL. يضيف CircleSessions وAttendanceRecords وفق المخطط المنطقي، مع xmin للحضور، و8 FK من نوع Restrict، وفرادة الحلقة/التاريخ وفرادة session/enrollment للحضور غير المحذوف. الفترات تنسب للتسجيل والتعيين الأصليين؛ لا حقل حالة رابعة أو أعمدة إلغاء جلسة جديدة.

فحص SQL الفعلي يثبت الحالات 1..3 وحدود الملاحظات وبيانات التعديل/الحذف، والفهارس الجزئية والمراجع المركبة. حساب التطبيق يملك SELECT/INSERT على الجلسات فقط، وSELECT/INSERT/UPDATE على الحضور؛ لا حذف فعلي أو تعديل snapshot الجلسة.

Audit: CircleSessionCreated=57، AttendanceCreated=58، AttendanceUpdated=59، AttendanceDeleted=60، دون إعادة ترقيم الموجود. عدّل جزء Down المولد فقط ليبقي السماح بأكواد Audit حتى 60 بعد إزالة جدولَي الميزة؛ استعادة قيد 56 كانت ستفشل عند وجود تاريخ حضور، ولا يجوز حذف Audit لتجاوزها. جُرّب Down بعد كتابة بيانات فعلية ثم Up من SQL idempotent مع بقاء Audit.

Asia/Damascus إعداد الاستضافة المرجعي. تاريخ الجلسة date ووقتاها time، ولا تتغير بعد أول حفظ. تحويل البداية إلى UTC والتحقق من فترات الطالب والمعلم داخل BS؛ الزمن الفعلي للنظام وCreatedAt/UpdatedAt/Audit UTC. غياب/التباس إزاحة محلية تاريخية يرفض بدلاً من التخمين.

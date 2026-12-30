# مخطط العلاقات — Entity Relationship Diagram

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

**الإصدار 1.1 | 2026-12-14**

المخطط متزامن مع قاموس البيانات `03_Database_Design_AR.md`، ويضم 39 جدولاً و86 مرجع FK بعد M-09.1 (بما فيها حقول المستخدم المنفذ للعملية). المراجع المركبة تعد علاقة واحدة. هذا تصميم منطقي، لا مخطط مستخرج من قاعدة بيانات منفذة.

## 1. المخطط الكامل

تحديث M-03.3، أضيف Country الاختياري من نوع varchar(100) إلى Students باعتماد صاحب المشروع. صار المخطط المنطقي 330 حقلاً مع بقاء 38 جدولاً و85 FK. حُدّث schema.json ورسمَا Organization وOperations التفصيليان؛ المراجع بين الجداول ثابتة.

![ERD overview](diagrams/ERD_Overview.svg)

[فتح المخطط الكامل لكل المراجع (SVG)](diagrams/ERD_00_Complete.svg) — يمكن تكبيره بلا فقد الدقة. تعرض النسخة الكاملة جميع الكيانات والمراجع بما فيها المراجع إلى المستخدم المنفذ. نسخة Overview تخفي مراجع المنفذ فقط لسهولة القراءة. التفاصيل الإلزامية والقيود موجودة في قاموس البيانات.

## 2. المخططات التفصيلية حسب الوحدة

| المخطط | النطاق |
|---|---|
| [01 — Identity](diagrams/ERD_01_Identity.svg) | حسابات Identity والجلسات |
| [02 — Organization](diagrams/ERD_02_Organization.svg) | الجوامع والمديرون والمعلمون والطلاب وأولياء الأمور والتحصيل الدراسي |
| [03 — Circles](diagrams/ERD_03_Circles.svg) | الحلقات والمستويات والتعيينات والمواعيد والتسجيل |
| [04 — Education](diagrams/ERD_04_Education.svg) | التسميع والمراجعة والواجبات والحضور والاختبارات والأسئلة |
| [05 — Operations](diagrams/ERD_05_Operations.svg) | الإشعارات والأجهزة والمهام والتدقيق |
| [06 — Library](diagrams/ERD_06_Library.svg) | التصنيفات والمواد والفصول والمرفقات |

كل مخطط تفصيلي يضم الحقول الرئيسية والمراجع التجارية للكيانات داخل الوحدة، وقد يكرر كياناً مرجعياً من وحدة أخرى للسياق. روابط المنفذ (CreatedByUserId وما شابه) تظهر في المخطط الكامل، وترد جميعها صراحة في جدول FK بقاموس البيانات. الأسهم تربط الطرف التابع بمرجعه، وشكل crow عند طرف التابع يوضح نمط FK العام؛ قيود الحد الأقصى أو الاختيارية مبينة أدناه وفي القاموس (ليست كل علامة crow علاقة N غير مقيدة).

## 3. علاقات الأعمال والحدود

| الأصل | التابع | الحد الأقصى في الوضع الحالي |
|---|---|---|
| AspNetUsers | AspNetUserRoles | دور واحد لكل حساب؛ وجوده تضمنه الخدمة |
| AspNetRoles | AspNetUserRoles | عدة مستخدمين للدور |
| AspNetUsers | Teachers / Students / Guardians | ملف واحد مطابق للدور؛ لا ملفات بأدوار متعددة للحساب نفسه |
| AspNetUsers | UserSessions | عدة جلسات مستقلة |
| UserSessions | RefreshTokens | عدة رموز دوارة مع تاريخ إعادة الاستخدام |
| UserSessions | UserDevices | ارتباط الجهاز بالجلسة وصاحبها |
| RefreshTokens | RefreshTokens | رمز بديل اختياري |
| Mosques / AspNetUsers | MosqueAdmins | عدة مدراء وعدة جوامع، لا ارتباط نشط مكرر |
| Mosques / Teachers | TeacherMosques | عدة جوامع وعدة معلمين، لا ارتباط نشط مكرر |
| EducationLevels | Students | عدة طلاب |
| Students / Mosques | StudentMosques | جامع نشط واحد للطالب، عدة عضويات تاريخية |
| Students / Guardians | StudentGuardians | ولي نشط واحد للطالب؛ عدة أبناء للولي |
| Mosques | CircleLevels / Circles | عدة مستويات وحلقات |
| CircleLevels | Circles | مستوى اختياري واحد للحلقة؛ عدة حلقات للمستوى |
| Circles / TeacherMosques | CircleTeachers | تعيين نشط واحد للحلقة؛ عدة تعيينات تاريخية |
| Circles | CircleSchedules | عدة نسخ زمنية، موعد حالي واحد لكل يوم أسبوعي |
| Circles | CircleSuspensionPeriods | عدة فترات إيقاف، واحدة مفتوحة على الأكثر |
| StudentMosques / Circles | StudentEnrollments | حلقة نشطة واحدة لعضوية الطالب، عدة تسجيلات تاريخية |
| StudentEnrollments | RecitationRecords / RevisionRecords / HomeworkRecords / Examinations | عدة سجلات |
| CircleTeachers | RecitationRecords / RevisionRecords / HomeworkRecords / Examinations / CircleSessions | عدة سجلات مرتبطة بالتعيين التاريخي |
| Circles | CircleSessions | جلسة واحدة لكل تاريخ، عدة جلسات عبر الأيام |
| CircleSessions / StudentEnrollments | AttendanceRecords | سجل نشط واحد للطالب في الجلسة |
| Examinations | ExaminationQuestions | سؤال واحد على الأقل؛ عدة أسئلة، رقم فريد |
| AspNetUsers | Notifications / UserDevices | عدة إشعارات وأجهزة |
| StudentGuardians | Notifications | عدة إشعارات مرتبطة بفترة واحدة؛ مرجع مطلوب للتعليمي |
| Notifications / UserDevices | NotificationOutbox | مهمة إرسال واحدة لكل إشعار وجهاز |
| EducationalCategories | EducationalContents | عدة مواد |
| EducationalContents | EducationalSections | عدة فصول أو خطوات |
| EducationalSections | EducationalAttachments | عدة صور أو صوتيات |
| AspNetUsers / Mosques | AuditLogs | عدة سجلات؛ الجامع اختياري للتدقيق العام |

## 4. أهم المفاتيح المركبة

```mermaid
flowchart LR
  SM[StudentMosques: Id + MosqueId] --> E[StudentEnrollments: StudentMosqueId + CircleId + MosqueId]
  C[Circles: Id + MosqueId] --> E
  C --> T[CircleTeachers: CircleId + TeacherMosqueId + MosqueId]
  TM[TeacherMosques: Id + MosqueId] --> T
  L[CircleLevels: Id + MosqueId] --> C
  E --> R[Educational records: StudentEnrollmentId + CircleId]
  T --> R
  T --> S[CircleSessions: CircleTeacherId + CircleId]
  S --> A[AttendanceRecords: CircleSessionId + StudentEnrollmentId + CircleId]
  E --> A
  N[Notifications: Id + RecipientUserId] --> O[NotificationOutbox]
  D[UserDevices: Id + UserId] --> O
```

تعريف الحقول الدقيق وأطراف كل FK موجود في `03_Database_Design_AR.md`. الرسم أعلاه يوضح الغرض، لا يستبدل تعريف القيود. المفاتيح المركبة تمنع اختلاط الجوامع والحلقات والأجهزة، بينما التحقق من النشاط والصلاحيات والتاريخ مسؤولية الخدمات والمعاملات أيضاً.

## 5. ملفات المصدر والتحقق

- ملفات `.svg` للعرض في المتصفح أو داخل أدوات التصميم.
- ملفات `.dot` قابلة للتعديل عبر Graphviz وإعادة التوليد بأمر `dot -Tsvg input.dot -o output.svg`.
- `diagrams/schema.json` يحوي قاموس الحقول والمراجع بصيغة آلية لأدوات البرمجة؛ لا يحتوي كود migrations ولا يمثل عقد SQL نهائي.
- بعد M-09.1 يضم القاموس 39 جدولاً و86 علاقة. تشمل اختبارات PostgreSQL فهرس الموعد الحالي وفهرس الإيقاف المفتوح وقيود الفترات.

## تحديث NOT-03.B (معتمد)
تمت إضافة LeaseUntil (timestamptz nullable) وClaimToken (uuid nullable) إلى NotificationOutbox في schema.json ومخطط العمليات التفصيلي ERD_05_Operations. المخططان العامان لا يعرضان الحقول، لذلك لم يحتاجا تغييراً؛ كان العدد بعد NOT-03.B هو 38 جدولاً و84 FK؛ علاقة فترة الارتباط أضيفت لاحقاً في NOT-03.C.

## تحديث NOT-03.C (معتمد)
أضيف Notifications.StudentGuardianId (uuid nullable في الجدول العام، مطلوب للتعليمي) وFK إلى StudentGuardians.Id وفهرس الحقل في القاموس. تحديث schema.json والمخطط الكامل وOverview وOperations (DOT/SVG). المجموع 38 جدولاً و85 FK؛ لا migration منفذة.

## تحديث NOT-05 (معتمد)
في UserDevices استبدال FcmToken بـ FirebaseInstallationId (text nullable unique). فهرس فريد جزئي على SessionId عندما IsActive=true وقيد النشاط ووجود FID موثق في 03. لا تغيير للعلاقات أو العدد (38 جدولاً، 85 FK)؛ تحديث schema.json ومخطط ERD_05_Operations التفصيلي فقط.

## M-08.3 — مرفقات المكتبة

أضيف للحقلين الأساسيين لتحديد المرفق وقسمه معرّف عملية فريد `UploadId` وبصمة `OriginalSha256` بطول 32 بايت. راجع [مخطط المكتبة](diagrams/ERD_06_Library.svg) و[قاموس الأعمدة](diagrams/schema.json). لا تغيير في عدد الجداول أو العلاقات في التصميم. يظل القسم مالك المرفق، وحذف القسم يحذف سجلات مرفقاته.

# M-09.1 — تاريخ المواعيد وإيقاف الحلقات

## ترتيب القراءة

1. افتح [`CircleScheduleHistory.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleHistory.cs) ثم [`circle-history-time.ps1`](backend/verification/circle-history-time.ps1). تابع موعد الرابعة عند إيقاف الحلقة قبل بدايته أو عندها أو بعدها.
2. اقرأ [`CircleScheduleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleService.cs). عند انتقال موعد الإثنين من الرابعة إلى السادسة، تنتهي النسخة الأولى وتبدأ الثانية في لحظة مشتركة. يبقى موعد الثلاثاء دون تغيير. الحفظ الأول يحرر اليوم لإدخال النسخة الجديدة داخل المعاملة نفسها.
3. انتقل إلى [`CircleAccess.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleAccess.cs) ثم [`CircleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleService.cs). تابع انتقال الحلقة من الإنشاء الموقوف إلى التفعيل ثم الإيقاف التلقائي. قفل الحلقة ونسختها يحميان من طلبين متزامنين، ويفرض الفهرس الفريد فترة مفتوحة واحدة على الأكثر.
4. راجع [`20261230000736_AddCircleHistory.cs`](backend/src/QuranCircles.Data/Migrations/20261230000736_AddCircleHistory.cs) ثم [`circle-history-checks.ps1`](backend/verification/circle-history-checks.ps1). تحقق من بدء التاريخ الموثوق عند الترقية ومن بقاء الموعد الأصلي بعد فشل التدقيق.

## تمرين قصير

أعد كتابة الدالة في مكانها داخل [`CircleScheduleHistory.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleHistory.cs) والمثال أمامك.

```csharp
public static bool IsSuspendedAt(CircleSuspensionPeriod period, DateTime sessionStart) =>
    period.StartedAt <= sessionStart &&
    (period.EndedAt == null || sessionStart < period.EndedAt);
```

إذا بدأ الإيقاف الساعة الرابعة فهو يشمل موعد الرابعة. إذا انتهى الساعة الرابعة فلا يشمله. جرّب تفسير أثر تحويل المقارنة الأخيرة إلى `<=` على اختبار انتهاء الإيقاف. بعد أي تعديل أعد البناء قبل تشغيل فحص الوقت.

## حدود الدفعة

- تُحسب بداية الموعد في Asia/Damascus وتُقارن باللحظات المخزنة بتوقيت UTC. يُعدّ اليوم مرة واحدة بالحد الأقصى، مراعاة لوجود جلسة حضور واحدة للحلقة والتاريخ. الموعد المستقبلي لا يدخل في الحساب.
- يتلقى الحاسِب تاريخ حلقة واحدة بعد التحقق من نطاقها، بما فيه النسخ المغلقة. أقدم بداية معروفة للجدول أو الإيقاف تحدد التغطية. إذا تعذّر حسم يوم سابق للترقية أو جزء غير موثوق من يوم الانتقال يعيد `null`. لا يصح تحويلها إلى غياب أو تقصير.
- لا تغيير لعقد الحضور أو الجلسات المحفوظة أو واجهة الإدارة. ربط حاسبة المواعيد بقراءات التقارير ومقارنة الأيام بسجلات الحضور والتصدير ضمن M-09.2 بعد اعتمادها.
- ولّد EF الترحيل ثم استُبدلت القيمة الافتراضية التاريخية بتوقيت الترقية الفعلي. يطبّق ملف المنح مع الترقية في معاملة واحدة. **الرجوع يفقد فترات الإيقاف ونسخ الجدول المغلقة** ويحتفظ بالجدول الحالي فقط. اقتصر فحص الرجوع على قواعد مؤقتة.
- نجح البناء بلا تحذيرات أو أخطاء، وفحص EF بلا تغييرات معلقة. نجح 11 فحصاً للتوقيت و72 تحققاً للحضور والتاريخ و26 للاختبارات التعليمية. روجعت مراجع القاموس وبنية XML للمخططات. لم تُفتح واجهة مرئية.
- طُبقت الترقية للأمام على قاعدة التطوير وفُحصت صلاحيات التطبيق واتساق الحالة. بقي عدد الحلقات والمواعيد وجلسات الحضور كما كان.

### إعادة الفحص من جذر المشروع

```powershell
dotnet build backend/QuranCircles.slnx --no-restore
dotnet ef migrations has-pending-model-changes -p backend/src/QuranCircles.Data -s backend/src/QuranCircles.Api --no-build
pwsh -NoProfile -File backend/verification/circle-history-time.ps1
```

لإعادة اختبار PostgreSQL وHTTPS اتبع قسمي الحضور والاختبارات في [`README.md`](backend/verification/README.md).

## خريطة الملفات

القراءة سطراً سطراً تخص الأسطر المعدّلة مع سياقها. افتح اسم الملف للانتقال إليه.

### قواعد العمل

| الملف | الخطورة | القراءة | الوظيفة وما تراجعه |
|---|---|---|---|
| [`CircleScheduleHistory.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleHistory.cs) | عالية | سطراً سطراً | يحدد بداية التاريخ الموثوق ويختبر الموعد في يومه المحلي. ركز على حدود الفترة والفرق بين false وnull. |
| [`AttendanceTime.cs`](backend/src/QuranCircles.BS/Features/Attendance/AttendanceTime.cs) | متوسطة | الفروقات فقط | يستخرج تاريخ دمشق من لحظة UTC. تحقق من تغيّر اليوم عند منتصف الليل. |
| [`CircleScheduleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleScheduleService.cs) | عالية | سطراً سطراً | يقارن الأيام ويحفظ النسخة المنتهية قبل إدراج البديل. راجع التراجع إذا فشل التدقيق بعد الحفظ الأول. |
| [`CircleAccess.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleAccess.cs) | عالية | سطراً سطراً | يغيّر حالة الحلقة ويفتح أو يغلق الفترة. تتبّع عدم تكرار الإيقاف ومنع التفعيل إذا فُقدت الفترة. |
| [`CircleService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleService.cs) | عالية | سطراً سطراً | يفتح إيقاف الإنشاء ويمرّر التفعيل والإيقاف اليدويين للمسار المشترك. راجع شروط التفعيل وحذف المسودة الصرف. |
| [`CircleTeacherService.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleTeacherService.cs) | عالية | سطراً سطراً | يوحّد توقيت إنهاء التعيين وإيقاف الحلقة عند إزالة المعلم. |
| [`CircleLifecycle.cs`](backend/src/QuranCircles.BS/Features/Circles/CircleLifecycle.cs) | عالية | سطراً سطراً | يمرر لحظة انتهاء عضوية المعلم نفسها إلى مسار الإيقاف. راجع إيقاف الحساب أيضاً. |

### البيانات والترحيل

| الملف | الخطورة | القراءة | الوظيفة وما تراجعه |
|---|---|---|---|
| [`CircleSchedule.cs`](backend/src/QuranCircles.Data/Features/Circles/CircleSchedule.cs) | متوسطة | الفروقات فقط | يضيف ValidFrom وValidTo. ميّز وقت سريان الموعد عن وقت إنشائه. |
| [`CircleSuspensionPeriod.cs`](backend/src/QuranCircles.Data/Features/Circles/CircleSuspensionPeriod.cs) | متوسطة | الفروقات فقط | يربط بداية ونهاية الإيقاف بمعرّف الحلقة. الفترة المفتوحة بلا نهاية. |
| [`ICircleRepository.cs`](backend/src/QuranCircles.Data/Features/Circles/ICircleRepository.cs) | متوسطة | الفروقات فقط | يعرّف عمليات الإيقاف وإزالة جدول المسودة. راجع الاستخدام بعد التحقق من النطاق. |
| [`CircleRepository.cs`](backend/src/QuranCircles.Data/Features/Circles/CircleRepository.cs) | عالية | سطراً سطراً | يعزل الجدول الحالي ويقرأ فترة الإيقاف المفتوحة. راجع حصر حذف جميع النسخ بالمسودة المقفلة داخل المعاملة. |
| [`CircleScheduleConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/CircleScheduleConfiguration.cs) | عالية | سطراً سطراً | يربط IsActive بغياب ValidTo ويفرض تفرد الموعد الحالي لكل يوم. |
| [`CircleSuspensionPeriodConfiguration.cs`](backend/src/QuranCircles.Data/Persistence/Configurations/CircleSuspensionPeriodConfiguration.cs) | عالية | سطراً سطراً | يفرض فترة واحدة مفتوحة لكل حلقة ويربطها بالأب. راجع قيد الزمن والحذف التبعي. |
| [`QuranCirclesDbContext.cs`](backend/src/QuranCircles.Data/Persistence/QuranCirclesDbContext.cs) | متوسطة | الفروقات فقط | يسجل المجموعة وتهيئة النموذج الجديد. |
| [`20261230000736_AddCircleHistory.cs`](backend/src/QuranCircles.Data/Migrations/20261230000736_AddCircleHistory.cs) | عالية | سطراً سطراً | ترحيل EF المعدّل. اقرأ تهيئة الحلقات القديمة والقيود ونتيجة الرجوع على التاريخ. |
| [`20261230000736_AddCircleHistory.Designer.cs`](backend/src/QuranCircles.Data/Migrations/20261230000736_AddCircleHistory.Designer.cs) | عالية | الفروقات البنيوية | وصف نموذج EF عند إنشاء الترحيل. راجع تطابقه مع اللقطة. |
| [`QuranCirclesDbContextModelSnapshot.cs`](backend/src/QuranCircles.Data/Migrations/QuranCirclesDbContextModelSnapshot.cs) | عالية | الفروقات البنيوية | لقطة النموذج. راجع فروقات الأعمدة والفهارس والعلاقة فقط. |
| [`circle-history-grants.sql`](backend/database/circle-history-grants.sql) | عالية | سطراً سطراً | يضبط صلاحيات دور التطبيق على الجدول الجديد. تأكد من غياب الحذف المباشر. |

### التحقق

| الملف | الخطورة | القراءة | الوظيفة وما تراجعه |
|---|---|---|---|
| [`circle-history-time.ps1`](backend/verification/circle-history-time.ps1) | متوسطة | الفروقات فقط | يختبر دالة العمل الفعلية عند الرابعة والتغطية الجزئية وأثر تغير الجدول خلال الشهر. |
| [`circle-history-checks.ps1`](backend/verification/circle-history-checks.ps1) | متوسطة | الفروقات فقط | يفحص سباق الإيقاف وفشل التدقيق وتغيير يوم والإيقاف التلقائي ومنع عبور نطاق الجامع. |
| [`attendance-integration.ps1`](backend/verification/attendance-integration.ps1) | متوسطة | الفروقات فقط | يضم فحوص الحلقات لبيئة الحضور ويتحقق من الترقية فوق بيانات قائمة. |
| [`examinations-integration.ps1`](backend/verification/examinations-integration.ps1) | متوسطة | الفروقات فقط | يعالج انتظار pg_ctl على Windows بتشغيل مخفي. راجع بقاء المسار الآخر وعزل قاعدة الاختبار. |
| [`README.md`](backend/verification/README.md) | منخفضة | الفروقات فقط | يوثق أوامر الفحص بعد تغيير المنح. راجع حدود سكربتات الرجوع. |

### التوثيق والمخططات

| الملف | الخطورة | القراءة | الوظيفة وما تراجعه |
|---|---|---|---|
| [`03_Database_Design_AR.md`](Quran_Project_Docs/03_Database_Design_AR.md) | متوسطة | الفروقات فقط | يوضح حقول الجدول الجديد وقيود الصلاحية. طابق تعريف البداية والنهاية مع الترحيل. |
| [`04_ERD_AR.md`](Quran_Project_Docs/04_ERD_AR.md) | متوسطة | الفروقات فقط | يربط الحلقة بفترات الإيقاف. راجع عدد العلاقات وملكية الفترة. |
| [`05_Implementation_Roadmap_AR.md`](Quran_Project_Docs/05_Implementation_Roadmap_AR.md) | منخفضة | الفروقات فقط | يحدد ما اكتمل وما ينتظر اعتماد M-09.2. |
| [`08_REST_API_AR.md`](Quran_Project_Docs/08_REST_API_AR.md) | متوسطة | الفروقات فقط | يميّز عقد لوحة الحضور الحالية عن حساب الأيام المطلوبة لاحقاً. |
| [`09_Open_Decisions_AR.md`](Quran_Project_Docs/09_Open_Decisions_AR.md) | متوسطة | الفروقات فقط | يسجل ما اعتمدناه وأي تفاصيل للتقارير ما زالت مفتوحة. |
| [`schema.json`](Quran_Project_Docs/diagrams/schema.json) | متوسطة | الفروقات فقط | يعرّف الأعمدة والفهرس الحالي والعلاقة. طابق الأسماء مع EF. |
| [`Architecture.dot`](Quran_Project_Docs/diagrams/Architecture.dot) | منخفضة | الفروقات فقط | يحدّث عدد الجداول المنطقية في مصدر المخطط. |
| [`Architecture.svg`](Quran_Project_Docs/diagrams/Architecture.svg) | منخفضة | الفروقات فقط | يعرض عدد الجداول الجديد في الرسم المعماري. |
| [`ERD_00_Complete.dot`](Quran_Project_Docs/diagrams/ERD_00_Complete.dot) | منخفضة | الفروقات فقط | يضيف العلاقة إلى مصدر المخطط الكامل. |
| [`ERD_00_Complete.svg`](Quran_Project_Docs/diagrams/ERD_00_Complete.svg) | منخفضة | الفروقات فقط | يوضح ارتباط الإيقاف بالحلقات في المخطط الكامل. |
| [`ERD_03_Circles.dot`](Quran_Project_Docs/diagrams/ERD_03_Circles.dot) | متوسطة | الفروقات فقط | يحدّث أعمدة المواعيد ويضيف فترات الإيقاف لمخطط الحلقات التفصيلي. |
| [`ERD_03_Circles.svg`](Quran_Project_Docs/diagrams/ERD_03_Circles.svg) | متوسطة | الفروقات فقط | يعرض التواريخ الأربعة والارتباط بالحلقة. |
| [`ERD_Overview.dot`](Quran_Project_Docs/diagrams/ERD_Overview.dot) | منخفضة | الفروقات فقط | يضيف الجدول إلى مجموعة الحلقات في مصدر النظرة العامة. |
| [`ERD_Overview.svg`](Quran_Project_Docs/diagrams/ERD_Overview.svg) | منخفضة | الفروقات فقط | يعرض المجموعة مع العلاقة الجديدة. |
| [`M09_1_REVIEW.md`](M09_1_REVIEW.md) | منخفضة | الفروقات فقط | يجمع مسار القراءة والتمرين وحدود التجربة. |

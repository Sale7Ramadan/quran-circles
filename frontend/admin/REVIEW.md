# مراجعة الاختبارات M-06.2 + W-03.4

ابدأ بقراءة عقد API-09 المنفذ في 08، ثم خدمة الكتابة، ثم قيود EF، ثم شاشة الإدارة. الصلاحيات والعزل والمعاملات والتزامن وقيود DB عالية الخطورة حتى لو تغير حقل واحد.

| الملف | الوظيفة والتغيير | الخطورة وسببها | ركّز على | القراءة |
| --- | --- | --- | --- | --- |
| `Examination.cs`, `ExaminationQuestion.cs`, `ExaminationResult.cs` | كيانات الاختبار والأسئلة والنتيجة | عالية؛ شكل البيانات المخزنة | الحقول والعلاقات دون منطق صلاحيات | سطر بسطر |
| `ExaminationConfiguration.cs`, `ExaminationQuestionConfiguration.cs` | قيود العنوان والنتيجة والعلامات والبيانات الوصفية والمراجع المركبة | عالية؛ قيود DB | Restrict، العلامتان معاً، الفهرس الجزئي، xmin | سطر بسطر |
| `AuditAction.cs`, `AuditLogConfiguration.cs` | أكواد 61..63 وتوسيع CK | عالية؛ تدقيق | عدم إعادة ترقيم القيم السابقة | سطر بسطر |
| `QuranCirclesDbContext.cs` | DbSets والإعدادات | متوسطة؛ تسجيل النموذج | عدم نسيان الأسئلة | الفروقات |
| `20261223214130_AddExaminations.cs` والـDesigner واللقطة | Migration مولدة ثم مراجعة Down لحفظ Audit | عالية؛ مخطط | Up/Down والجداول والقيود | بنية وفروقات؛ Migration حسب أثر البيانات |
| `examinations-grants.sql` | SELECT/INSERT/UPDATE للاختبارات وDELETE للأسئلة فقط | عالية؛ صلاحيات حساب التطبيق | عدم منح DELETE على Examinations | سطر بسطر |
| `ExaminationRepository.cs` وواجهته وModels | استعلامات محددة النطاق وقفل الصف واستبدال الأسئلة | عالية؛ عزل SQL | VisibleContexts، عدم تسريب IQueryable، تحميل الأسئلة بلا N+1 في القائمة | سطر بسطر |
| `ExaminationService.cs`, `ExaminationReadService.cs`, Mapping وDTOs | قواعد الكتابة والقراءة والنسبة والإغلاق | عالية؛ صلاحيات ومعاملة وتزامن | القفل، Writer، xmin، no-op، النسبة، Audit/Outbox | سطر بسطر |
| Controllers وRequest models | حدود HTTP ورفض الحقول الزائدة | عالية؛ عقد مكشوف | PUT الكامل، version، المسارات الذاتية | سطر بسطر |
| `DependencyInjection.cs` في Data وBS | تسجيل الخدمات | منخفضة؛ DI | التسجيل فقط | الفروقات |
| `examinations-integration.ps1` ودليل verification | فحص معزول | متوسطة؛ تحقق | لا يمس قاعدة التطوير | المسار والنتائج |
| مجلد `features/examinations` والمسارات وروابط الطالب | شاشة الإدارة | متوسطة؛ حالة الواجهة | PUT بالنسخة، منع الكتابة للمغلق، RTL | المسار أول مرة ثم الفروقات |
| `tests/examinations.spec.ts` و`run-tests.mjs` | اختبارات العميل | متوسطة؛ سلوك الواجهة | 409 والنتيجة والعلامات | الفروقات |
| وثائق 03/05/07/08/09 وREADME وAGENTS وHANDOFF | تثبيت القرارات والحالة | منخفضة؛ توثيق | عدم إعادة فتح القرارات | الفروقات |

الدمج لصاحب المشروع. لا تفترض نجاح فحص لم يُشغَّل.

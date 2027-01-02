# 14 — Deployment & Infrastructure

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

## DEP-01 — معتمد
- VPS مستقل لكل جامع، Ubuntu 24.04 LTS، موارد أولية 2 vCPU و4 GB RAM و80 GB SSD (تقدير لا قياس).
- Docker وDocker Compose؛ Nginx يقدم Angular static files ويحول API إلى ASP.NET Core مع العامل المستضاف؛ PostgreSQL داخلي وLocal Storage دائم. Let's Encrypt وHTTPS ودومين واحد للويب و/api/v1/؛ Flutter يستخدم نفس API.
- /opt/quran-circles/ يحوي backend وfrontend وnginx وstorage وbackups وdocker-compose.yml و.env؛ بيانات DB والملفات دائمة، الأسرار خارج GitHub.
- GitHub Actions عند push إلى main: build ثم نشر SSH ثم تحديث Compose ثم health check. migrations مضبوطة ونسخة احتياطية قبل التغييرات المؤثرة.
- لا Kubernetes أو Load Balancer أو Redis أو RabbitMQ أو microservices أو replication أو CDN أو Elasticsearch أو multiple backend instances؛ زيادة الموارد رأسياً عند الحاجة المقاسة.
- لا تنفيذ فعلي؛ تفاصيل الإصدارات وأداة فحص الملفات ومواردها والتحقق من النشر باقية للتنفيذ.

## DEP-02 — معتمد
النسخ الاحتياطي اليومي 03:00 بتوقيت الجامع، 7 يومية و4 أسبوعية، وقبل migrations المؤثرة، pg_dump وملفات وإعدادات وأسرار مشفرة، نسخة خارج السيرفر، Cron. إيقاف جميع الكتابات بما فيها العامل الخلفي مؤقتاً أثناء أخذ نسخة متسقة من DB والملفات. SSH keys وتعطيل root login وUFW وHTTPS ومنافذ داخلية وتحديثات أمنية وGitHub Secrets وتشغيل غير root قدر الإمكان. استعادة تجريبية قبل الإنتاج، logs وrotation وhealth checks ومراقبة القرص وفشل النسخ وتنبيه المسؤول. وجهة النسخ والتنبيه وتفاصيل الخصوصية والفحص المحلي تحدد لاحقاً. اعتمد صاحب المشروع هذه السياسة.


## تحديث DEP-02 — 2026-12-16
اعتمد صاحب المشروع القرارات الثمانية لـ DEP-02 كما في 14_Deployment_Architecture_AR.md. اكتمل Deployment & Infrastructure؛ التالي Final Documentation ثم التنفيذ بعد الاعتماد. تفاصيل الاختبارات مؤجلة للتنفيذ. لا تغيير DB/schema/ERD/API ولا تنفيذ أو اختبارات فعلية. تسليم الملفات عند الطلب فقط.

## فحص الملفات على Ubuntu

تحتاج بيئة Linux إلى `clamdscan` و`clamav-daemon` وقاعدة بصمات ClamAV محدثة. امنح حساب الـAPI وصولاً إلى مقبس Unix المحلي، واضبط `StreamMaxLength` و`MaxFileSize` على 32 ميبيبايت على الأقل لتغطية الحد الحالي للصوتيات. تبقى نتيجة الفحص شرطاً لاعتماد الملف. يعمل AMSI على Windows، وتُرفض محاولة الرفع مؤقتاً إذا تعذّر الفحص على أي منهما.

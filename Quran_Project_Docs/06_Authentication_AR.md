# Authentication Design — معتمد حتى 2026-12-14

**تحديث التسليم النهائي — 2026-12-16:** اكتمل التصميم العام حتى DEP-02 والمراجعة النهائية في [15_Final_Review_AR.md](15_Final_Review_AR.md). إشارات «التالي» في سجلات المراحل السابقة تاريخية؛ نقطة البداية الحالية M-00 Foundation بعد موافقة صاحب المشروع، والقرارات التنفيذية المفتوحة في 09 تُحسم عند الحاجة. لا كود أو اختبارات تشغيل في هذه الحزمة.

## AUTH-01..10: القرارات

| المجال | القرار |
|---|---|
| الهوية | ASP.NET Core Identity<Guid>، دخول باسم مستخدم وكلمة مرور لجميع الأدوار، دور واحد للحساب، لا تسجيل ذاتي أو Google/OTP/2FA/CAPTCHA في MVP |
| Access Token | JWT عمره 15 دقيقة؛ claims: sub, sid, jti, iat, exp, iss, aud؛ لا role أو mosque permissions داخل JWT |
| التحقق | التوقيع، issuer، audience، expiry، ثم DB query حي للتحقق من الحساب النشط والجلسة غير الملغاة وغير المنتهية والدور؛ توحيد الاستعلام قدر الإمكان |
| Refresh | رمز عشوائي 256-bit، تخزين SHA-256 hash فقط (64 hex)، rotation لكل تجديد، خمول 30 يوماً وحد مطلق 90 يوماً من تسجيل الدخول |
| Replay | الاحتفاظ بتاريخ hashes في RefreshTokens، إعادة استخدام رمز مستعمل تلغي الجلسة المتأثرة وتمنع الرموز اللاحقة منها؛ transaction وقفل للتجديد والإلغاء |
| Sessions | جلسة لكل دخول/جهاز، مستقلة، لا حد عددي في MVP، عرض/إلغاء الجهاز الحالي أو الآخر أو الجميع، ربط FCM بالجلسة |
| كلمة المرور | 15–128 حرفاً، لا قواعد تركيب إلزامية، منع الشائعة/المخترقة، ASP.NET Identity PasswordHasher، لا تغيير دوري أو إجباري عند أول دخول |
| Reset | المدير المخول يضع كلمة جديدة ويسلمها بأمان دون رؤية القديمة، لا استعادة عبر هاتف/بريد حالياً، تغيير/reset أو تعطيل الحساب يلغي كل الجلسات والأجهزة؛ إعادة التفعيل لا تحييها |
| Lockout | 5 محاولات دخول فاشلة، قفل 15 دقيقة، لا إلغاء تلقائي لجلسات سابقة بسبب lockout فقط |
| الأمان | HTTPS/HSTS، مفاتيح وأسرار خارج Git، logs بلا كلمات مرور أو tokens، Swagger/تفاصيل exceptions في dev فقط، trusted proxies وCSP وCORS مضبوط |

## التطبيق المحلي في M-01 — 2026-12-18

- اسم المستخدم من 3 إلى 50 محرفاً من الأحرف الإنجليزية والأرقام و`._-`. يفحص Identity التفرّد بالاسم المطبّع. يسمح بكلمات مرور عربية ومسافات، مع التحقق من الطول بنقاط Unicode. يسبق التعيين فحص محلي ثم فحص [Pwned Passwords](https://haveibeenpwned.com/API/v3#PwnedPasswords) ببادئة من خمس خانات من بصمة SHA-1 مع `Add-Padding`. تتم المقارنة محلياً. تعذر الخدمة يمنع التعيين مؤقتاً (503) ولا يؤثر في تسجيل الدخول المعتاد. لا تُحفظ بصمة الفحص.
- يجهّز [سكربت التطوير](../backend/setup-development.ps1) كلمة مرور فريدة ومفتاح توقيع محلياً. يقتصر أمر `bootstrap-superadmin` على Development ويستخدم الاسم `admin` من الكود. يُنفذ في قاعدة فارغة فقط، ولا يعدّل حساباً موجوداً. يُحفظ المستخدم والدور وأثر التدقيق معاً. لا تنقل حساب التطوير للإنتاج.
- مفتاح `Auth:SigningKey` من 32 بايت عشوائية على الأقل بترميز Base64. يستخدم التوقيع HS256 ومعرّف `kid`. عند التدوير انقل المفتاح الساري إلى `Auth:PreviousSigningKey` واضبط مفتاحاً جديداً وأعد التشغيل. أزل القديم عند انتهاء صلاحية آخر Access Token صادر به وأعد التشغيل، أو أزله فوراً عند الاشتباه بتسريبه. اضبط `Auth:Issuer` و`Auth:Audience` ومفاتيح مستقلة لكل نشر.
- يُحدّث `LastUsedAt` عند الدخول والتجديد. يحتفظ النظام بسلسلة البصمات حتى نهاية العمر المطلق للجلسة. عند الدخول الناجح التالي للمستخدم تُحذف بصمات جلساته المنتهية بعد 90 يوماً وتبقى سجلات الجلسات. لا عامل تنظيف مستقل.
- تقفل تعديلات الجلسات صف الحساب أولاً. يقرأ التجديد الرمز والجلسة تحت القفل ويعيد التحقق. عند التنافس يُقبل رمز واحد، وتثبّت معاملة الطلب الثاني إلغاء الجلسة قبل إعادة 401. يبقى التنسيق لمنع التجديد المتوازي مطلوباً على العميل.

## تجربة العقود

| العملية | الطلب | الاستجابة الناجحة |
|---|---|---|
| CSRF | `GET /auth/csrf-token` | `token` مع Cookie خاصة بحماية الطلبات |
| Login | `userName`، `password`، `deviceName` اختياري حتى 200 محرف | `accessToken` و`expiresAt`، وطريقة تسليم رمز التجديد حسب العميل |
| Refresh | الويب دون جسم أو بجسم فارغ، Android يرسل `refreshToken` | زوج رموز جديد |
| Me | Bearer | `userId, userName, role, sessionId, scope` |
| Sessions | Bearer | قائمة `id, platform, deviceName, createdAt, lastUsedAt, expiresAt, isCurrent` للجلسات الفعالة |
| Change password | `currentPassword, newPassword` | 204 وإلغاء كل الجلسات |
| Reset password | `newPassword` لحساب آخر | 204 وإلغاء جلسات الحساب المستهدف |
| إلغاء جلسة أو تسجيل خروج أو تغيير النشاط | دون جسم | 204 |

المسارات الكاملة أدناه تحت `/api/v1`. ثُبّت فرعان للتعامل مع طلبات الجلسة.

1. **الويب** يستخدم `Auth:WebOrigin` مطابقاً للأصل الفعلي، محلياً `https://localhost:7143`. احصل على رمز CSRF أولاً وأرسل `X-CSRF-Token` في كل POST وDELETE ضمن `/auth` مع Cookie الحماية وOrigin الصحيح. يُرسل رمز التجديد عبر Cookie باسم `__Secure-QuranCircles.Refresh`، ولا يُقبل من جسم طلب المتصفح. تُفحص بيانات Fetch Metadata عند وجودها. Swagger المحلي يضيف ترويسة CSRF تلقائياً. في طلب التجديد أرسل `{}` من Swagger.
2. **Android** يرسل `X-Client: Android` في طلبات الدخول والتجديد والعمليات المغيّرة للجلسة. يتلقى `refreshToken` ضمن JSON. تُرفض محاولة استخدام هذا النمط مع Cookie أو Origin أو Referer أو ترويسات `Sec-Fetch-*`. لا يسمح الخادم بتجديد جلسة من منصة أخرى. لا تمنح ترويسة العميل أي دور أو صلاحية.

للطلبات المحمية أرسل `Authorization: Bearer <accessToken>`. `scope` حالياً `global` لمدير النظام و`self` لبقية الأدوار، ولا يحل هذا الوصف محل التحقق من المورد. تسمح M-03.2 لمدير الجامع بإدارة حساب المعلم ذي العضوية الفعالة الوحيدة في جامعه الفعال. الحساب المشترك أو غير المرتبط يبقى تحت إدارة SuperAdmin. يغيّر المدير كلمته عبر مسار التغيير الشخصي. لا تُلغى حالة التعطيل بإصدار رمز جديد، ولا تعيد إعادة التفعيل الجلسات السابقة.

يدعم M-03.2 تعديل هاتف المعلم الذاتي عبر `PATCH /users/me/phone` مع `version` من ملفه. يتجدد ختم الحساب دون إلغاء الجلسات، ويحمي من تعارض التعديل الإداري. تغيير اسم الدخول يلغي جميع الجلسات. إنهاء عضوية الجامع يحفظ الحساب والجلسات، وتتحدد صلاحيات الموارد بالعضويات الحالية. يظل مسار الهاتف حالياً لدور Teacher حتى تنفيذ الملفات الذاتية لبقية الأدوار في دفعاتها.

### منصة الجلسة وطريقة نقل رمز التجديد

أضافت M-03.3 إدارة حساب الطالب من مدير جامعه الفعال ما دامت عضويته فعالة، مع إعادة فحص النطاق تحت القفل. لا تمنح العضوية المنتهية هذه الصلاحية. يتاح مسار الهاتف الذاتي لـ Teacher وStudent وGuardian مع نسخة الحساب المقروءة؛ هاتف Guardian مطلوب حتى 20 محرفاً. تبقى الجلسات عند تغيير الهاتف وتلغى عند تغيير اسم الدخول أو كلمة المرور أو إيقاف الحساب.

أضافت M-03.4 نطاق حساب الولي من ارتباطاته غير المنتهية بأبناء ذوي عضوية جامع فعالة. يديره مدير جامع مخول إذا كان النطاق المحلي جامعاً واحداً؛ الحساب ذو الارتباطات بعدة جوامع داخل القاعدة نفسها أو بلا أبناء مؤهلين يديره SuperAdmin. يعاد الفحص تحت أقفال الحساب والجامع. كل استضافة مستقلة بحساباتها؛ لا تسجيل دخول أو جلسات مشتركة بين تطبيقات الجوامع. فك الربط لا يلغي الجلسات، لكنه يمنع قراءة الابن في الاستعلام التالي، ويبقى الملف الذاتي متاحاً بعد فك آخر ربط.

يصف `ClientPlatform` في BS منصة الجلسة ويُحفظ ضمن `ClientInfo` و`CurrentSession`. يحوّله `AuthService` إلى قيم `SessionPlatform` الموجودة في قاعدة البيانات.

تختص API بطريقة النقل عبر `RefreshTokenTransport` بقيمتي `Cookie` و`Body`. تجمع `RequestClient` منصة الطلب وطريقة النقل. تقرأ `X-Client: Android` لتختار منصة Android والنقل في الجسم، وتستخدم منصة Web والنقل عبر Cookie لباقي الطلبات الخاضعة لضوابط الويب. يعتمد `ClientProtection` على طريقة النقل عند تطبيق ضوابط العميل، وتتحقق خدمات الأعمال من منصة الجلسة عند التجديد.

## دورة الجلسة

1. Login: تحقق من الاسم وكلمة المرور والنشاط والدور وحدود الطلبات. إنشاء UserSessions وRefreshTokens في معاملة، إصدار access token.
2. API: JWT middleware يتحقق تشفيرياً، ثم تحقق حي من الحساب والجلسة والدور؛ ICurrentUser في نطاق الطلب فقط. صلاحية المورد والنطاق في BS. لا cache بين الطلبات.
3. Refresh: تحديد hash والتحقق من الرمز والجلسة والحساب والعمر، قفل جلسة/رمز ضمن transaction؛ mark UsedAt ثم إنشاء رمز جديد وتعيين ReplacedByTokenId. لا يتجاوز expiry الجديد نهاية الجلسة المطلقة. إعادة الاستخدام تعطل الجلسة (حتى لو كان سببها سباق عميل، لذا single-flight). لا تسجل الرموز.
4. Logout أو revoke: تحديث RevokedAt والسبب وتعطيل الأجهزة المرتبطة وإلغاء الرموز اللازمة. access token غير المنتهي يصبح غير صالح بعد فحص DB. تغيير/reset password وإيقاف الحساب يلغي الكل.
5. LastUsedAt/expiry: تصميم كتابة آخر استعمال بكفاءة لا يفرض تحديث DB على كل GET دون دراسة؛ لا تخزين صلاحيات مؤقت. تفاصيل touch/cleanup لاحقاً.

## Web (Angular) وMobile (Flutter)

- Angular وAPI نفس Origin خلف Nginx. Access في الذاكرة فقط. Refresh في host-only HttpOnly Secure SameSite=Strict cookie، Path=/api/v1/auth. لا localStorage أو sessionStorage للرموز. CSRF token وOrigin validation لعمليات cookie، بما فيها login/refresh/logout وفق التهديد. CORS ليس بديلاً عن CSRF.
- Flutter: access في الذاكرة، refresh في secure storage، يرسل في body للمسارات المخصصة للدعم؛ لا يُسمح لمتصفح بتجاوز CSRF عبر claim/platform يختاره. فصل معاملة browser/native موثوقة يحتاج اختباراً قبل الإنتاج. لا أسرار تطبيق ثابتة كضمان لهوية العميل.
- single-flight refresh (عبر tabs في Angular وعبر الطلبات في Flutter)، لا إعادة طلب إنشاء بعد خطأ غامض بالشبكة؛ retry مرة عند 401 بعد تجديد ناجح إذا كانت إعادة العملية آمنة. 403 لا يعالج بالتجديد. تفاصيل تنسيق tabs وعودة التطبيق لاحقاً.

## Rate limits الأولية (قابلة للضبط والقياس)

| العملية | الحد |
|---|---|
| Login | 10/min/IP |
| Refresh | 20/min/IP |
| Change password | 5/15min/user |
| Reset password | 10/min/admin |
| CSRF token | 30/min/IP |
| Protected API | 120/min/user |
| Public library | 60/min/IP |

429 مع Retry-After. راجع NAT/IP المشترك ولا تعتمد IP وحده، واضبط trusted forwarded headers. لا ترسل تفاصيل حساسة عن وجود حساب في أخطاء الدخول.

## مسارات /api/v1

| Method | Route |
|---|---|
| POST | /auth/login, /auth/refresh, /auth/logout, /auth/logout-all, /auth/logout-others, /auth/change-password |
| GET | /auth/me, /auth/csrf-token, /auth/sessions |
| DELETE | /auth/sessions/{id} |
| POST | /users/{id}/reset-password, /users/{id}/activate, /users/{id}/deactivate |

Login/refresh/csrf-token allow anonymous على مستوى middleware فقط؛ refresh يثبت الجلسة والرمز داخلياً. بقية عمليات الحساب تخضع للصلاحيات. المستخدم لا يلغي جلسة لغيره؛ المدير المخول فقط للعمليات الإدارية. /auth/me يعرض الدور والنطاق الحالي حسب DB وليس claims قديمة.

## الاختبارات المطلوبة

expired/invalid signature/issuer/audience، session/account revoked، role تغير، replay، concurrent refresh، rollback عند فشل Identity، CSRF/Origin وcookie flags، عدم تجاوز browser protection، logout one/all/others، lockout/rate limits، reset multi-mosque denied، FCM disable، عدم تسرب أسرار. لا توجد نتائج اختبار فعلية حتى الآن.

## تحديث NOT-05 (معتمد)
ربط UserDevices بالجلسة مستمر مع FID لا token قديم. تسجيل Guardian مستقل عن نجاح الدخول، وتعطيل التسجيلات المتأثرة وإلغاء مهامها غير المكتملة عند logout/revoke/reset/change password/deactivate بحسب نطاق AUTH. إزالة FID، لا إعادة تفعيل تسجيل قديم؛ refresh rotation لا يغير تسجيل الجلسة. تفاصيل 10 واختبار تزامن الإلغاء مع تسجيل الجهاز؛ لا تغيير في سياسات الرموز والجلسات.

## تحديث ANG-02 (معتمد)
لا تغيير لقرارات AUTH-01..10 أو عقد المصادقة. تطبيق Angular في 12: استعادة الجلسة عند reload، refresh عند الحاجة دون timer، Single-flight داخل tab وWeb Locks للتنسيق عبر tabs؛ BroadcastChannel للتبليغ عن logout وتغيير الحساب دون نقل tokens. عدم retry الأعمى لنتيجة refresh مجهولة. Offline logout يمسح الحالة المحلية ويمنع الاستعادة التلقائية مع تنبيه عدم تأكد إلغاء الخادم. CSRF token وOrigin validation والـ cookie flags باقية. اختبار التزامن وتبديل الحساب وعدم استخدام طلبات الحساب السابق بعد التغيير؛ تفاصيل التنفيذ ليست اختبارات منفذة.

## Flutter integration (FLT-02 — بتفويض صاحب المشروع)
تطبيق السياسات السابقة دون تغيير: access في الذاكرة وrefresh في flutter_secure_storage، restore/refresh عند الحاجة، single-flight Future، تجنب إعادة refresh بنتيجة مجهولة، عدم استكمال طلبات حساب سابق، logout يمسح محلياً مع تمييز عدم تأكد إلغاء الخادم دون اتصال. Dio interceptor للـ API الموثوق فقط وgo_router redirects للعرض؛ اختبار فصل browser/native وCSRF، session revoke وتزامن rotation/storage/callbacks إلزامي قبل الإنتاج. راجع 13؛ لا نتائج اختبارات.

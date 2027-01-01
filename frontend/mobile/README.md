# حلقات القرآن على Android

يشمل التطبيق F-01 حتى F-04. من الشاشة الأولى سجّل الدخول أو اختر تصفّح المكتبة كزائر. تبقى الإدارة عبر الويب.

## مسار التجربة

- المعلّم يفتح حلقاته الحالية ثم يختار حلقة للحضور أو البحث عن طالب. اختر حالة طالب واحد واحفظ، ثم أعد فتح الحضور للتحقق من بقاء بقية الطلاب دون تسجيل. في سجل الطالب اختر التسميع أو المراجعة أو الواجبات أو الاختبارات، ثم أضف سجلاً. التعديل والحذف من تفاصيل السجل المفتوح. التعيينات السابقة من أيقونة التاريخ والتقارير للقراءة.
- ولي الأمر يفتح ابناً ثم ملخصه وسجلاته وحضوره. الجرس يفتح الإشعارات. افتح التفاصيل ثم تحقّق من العدّاد. الروابط الخارجية تقتصر على أرقام أجازها الخادم بعد اختيار المستخدم.
- الطالب يطالع سجله الشخصي وتقاريره. الحساب والمكتبة متاحان من شريط التنقل.
- الزائر يختار تصنيفاً أو يبحث في كل الدروس. افتح درساً لقراءة أقسامه وصوره. شغّل المقطع يدوياً وجرّب الانتقال إلى وقت آخر ثم غادر الصفحة. مشغّل Android يحتاج شهادة HTTPS يثق بها النظام، إذ يخص LOCAL_CERT_DER عميل Dio فقط. لا تعطّل TLS للتجربة.

## التشغيل المحلي

من PowerShell على جهاز التطوير مع Flutter 3.44 وDart 3.12 وJDK 17 وAndroid SDK. يحتاج أول بناء إلى الوصول لمستودع Google Maven. معرّف التطبيق المبدئي `org.qurancircles.quran_circles` والحد الأدنى Android API 24. راجع المعرّف قبل تسجيل تطبيق Firebase وتوقيع إصدار النشر.

```powershell
Set-Location C:\Projects\QuranCircles\frontend\mobile
flutter doctor -v
flutter pub get
flutter analyze
flutter test
```

شغّل API المحلي على https://localhost:7143 وجهّز محاكياً أو جهازاً موصولاً ومصرّحاً له. عند وجود جهاز واحد فقط، نفّذ الآتي. يمرر الأمر شهادة التطوير العامة فقط إلى نسخة Debug. لا تنقل ملف PFX إلى الهاتف.

```powershell
$cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object {
  $_.Subject -eq 'CN=localhost' -and $_.NotAfter -gt (Get-Date) -and
  $_.Extensions.Oid.Value -contains '1.3.6.1.4.1.311.84.1.1'
} | Sort-Object NotAfter -Descending | Select-Object -First 1
if (!$cert) { throw 'Missing ASP.NET Core localhost certificate' }
$der = [Convert]::ToBase64String($cert.RawData)
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:7143 tcp:7143
flutter run "--dart-define=LOCAL_CERT_DER=$der"
```

لخادم آخر مرّر `--dart-define=API_ORIGIN=https://your-domain.example` دون مسار. يُضاف `/api/v1/` تلقائياً. HTTPS والتحقق من الشهادة إلزاميان. إصدار النشر يتطلب عنواناً صريحاً وشهادة موثوقة وتوقيعاً خاصاً بالإصدار.

## الإشعارات

يعمل التطبيق دون Firebase ويعرض عدم توفر الإشعارات. لتجربة التسجيل مرّر `--dart-define-from-file=firebase.local.json` مع قيم تطبيق Android العامة من مشروع Firebase المطابق. المفاتيح المطلوبة هي `FIREBASE_PROJECT_ID` و`FIREBASE_SENDER_ID` و`FIREBASE_APP_ID` و`FIREBASE_API_KEY`. لا تضع حساب خدمة أو مفتاح خادم أو بيانات دخول في إعدادات البناء. راجع [دليل Firebase للتسجيل عبر FID](https://firebase.google.com/docs/cloud-messaging/migrate/tokens-to-fids).

اختبر على جهاز Android بخدمات Google. سجّل كولي أمر، اسمح بالإشعارات، تحقّق من تسجيل الجهاز مع الجلسة الحالية، اسحب الإذن ثم ارجع للتطبيق وتحقق من فك التسجيل. بدّل الحساب وتحقق من عدم وصول إشعارات الجلسة السابقة. عند الضغط على الإشعار يتحقق التطبيق من المعرّف ويجلب تفاصيله من الخادم ضمن جلسة الولي.

## التحقق المعزول

من جذر المستودع بعد بناء API في Debug وتجهيز SQL تراكمي من EF كما في فحص M-10، ومع PostgreSQL 16 وشهادة التطوير الموثوقة، نفّذ الأمر التالي. يستخدم ملف SQL محلياً ويُنشئ قاعدة مؤقتة بحسابات اختبار. لا تشغّل ملف Dart الحي مباشرة على بيانات حقيقية، إذ يلغي جلسات الاختبار.

```powershell
& ./backend/verification/attendance-integration.ps1 -SchemaSql (Resolve-Path backend/.local/m10-schema.sql).Path -MobileOnly
```

يعتمد فحص HTTPS على مخزن مؤقت بالذاكرة ومعرّف جهاز تجريبي. لاختبار العرض مع بيانات ثابتة داخل Flutter استخدم `flutter test --dart-define=CAPTURE=true`. تُحفظ الصور في `build/screens` محلياً.

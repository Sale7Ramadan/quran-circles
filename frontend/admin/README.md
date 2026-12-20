# لوحة إدارة حلقات القرآن — W-01.1

هذه دفعة الأساس للواجهة العربية RTL. فيها هيكل الإدارة المتجاوب وصفحة معاينة للمكونات بأمثلة توضيحية. لا تتصل حالياً بالـAPI ولا تتضمن تسجيل دخول أو بيانات مستخدمين. تبدأ المصادقة الفعلية في W-01.2 بعد اعتمادها.

## التشغيل المحلي — PowerShell

من جذر المستودع:

```powershell
Set-Location frontend/admin
npm ci
npm start
```

افتح [المعاينة المحلية](http://localhost:4200/preview). لا تحتاج تشغيل Backend أو إدخال كلمة مرور PostgreSQL لهذه الدفعة. للإيقاف اضغط Ctrl+C في النافذة التي تشغل الخادم. استخدم Node 24 وnpm 11؛ اختُبرت التوافقية أولاً مع Node 24.11.1 وnpm 11.21.0 الموجودين على جهاز التطوير، ولا يعتمد التشغيل على Angular CLI عالمي.

أوامر التحقق:

```powershell
npm run build
npm run build -- --configuration development
npm run format:check
npm ls --depth=0
npm audit
```

الناتج في `dist/quran-circles-admin/browser`. لا يوجد إطار اختبارات مفروض أو أمر `npm test` صوري؛ تسجل الفحوص الفعلية وحدودها في خارطة الطريق. استخدم `npm ci` لاستعادة الإصدارات المقفلة ولا ترفع `node_modules` أو `.angular` أو `dist`.

## التنظيم والمسؤوليات

- `core/config`: إعداد ألوان PrimeNG وترجمته، دون خدمة API أو auth فارغة.
- `layout/admin-layout`: التنقل ورأس ومساحة الواجهة؛ Drawer للهاتف. لا حساب وهمي أو منطق صلاحيات.
- `features/preview`: نموذج Typed Reactive Form وجدول أمثلة وDialog. الحالة مؤقتة داخل المكون؛ لا تخزين متصفح ولا حفظ أو طلب شبكة. نطاق ترتيب 0..1000 توضيحي في المعاينة فقط، ولا يغير عقد مستويات الحلقات في Backend.
- `shared/not-found`: معالجة المسار غير الموجود مع رابط رجوع.
- `app.routes.ts`: Lazy Loading لهيكل الإدارة والمعاينة. المسار الافتراضي `/preview`.

أسماء الملفات تستخدم لاحقة `.component` واسم كلاس واضح؛ لا مجلدات ميزات فارغة أو طبقات Repository/Use Cases في الواجهة. [دليل المراجعة ملفاً بملف](REVIEW.md).

## التنسيق والمكتبات

PrimeNG 21.1.10 Community للمكونات، Angular 21.2.28 وCLI/Build 21.2.34 وCDK 21.2.14. اختيرت مجموعة 21 المتوافقة مع Node المثبت دون تحديث نظام الجهاز. الإصدارات المباشرة مثبتة و`package-lock.json` يقفل الشجرة.

انخفضت تنبيهات npm audit من 16 إلى تنبيه عالي واحد في tar ضمن أدوات التطوير بعد أربعة overrides محددة. قرر صاحب المشروع إبقاء Node الحالي وتوثيق المتبقي. راجع [سجل المكتبات والتوافق](DEPENDENCIES.md) قبل تعديل الإصدارات؛ نجاح البناء لا يعني غياب التنبيه أو اكتمال فحص الإنتاج.

Bootstrap 5.3.9: ملف Grid RTL فقط؛ لا Bootstrap Reboot أو JavaScript. Tailwind 4.3.5: utilities ببادئة `tw:` دون Preflight. ترتيب CSS: `base → bootstrap → primeng → utilities`؛ SCSS محلي للتخطيط المخصص. الملف العالمي CSS لأن Tailwind يعالج بـPostCSS، ويمكن أن تبقى أنماط المكونات SCSS. لا Bootstrap buttons/forms أو نسخ مكونات بديلة.

IBM Plex Sans Arabic من حزمة محلية، بأوزان 400/500/600 وعربية ولاتينية دون CDN. ستة ألوان أساسية في `styles.css`، وثيم PrimeNG في `app-theme.ts`؛ وضع فاتح ثابت. الذهبي علامة هامش، ولا يستعمل للنص الصغير على الأبيض.

المعاينة تختبر المسميات العربية وRTL والأحجام الصغيرة وDrawer/Dialog والتحقق من نموذج تجريبي. ليست صفحة عمليات فعلية. لا يشير نجاحها إلى اختبار مصادقة W-01.2 أو صلاحيات الخادم.

مراجع الإعداد: [Angular compatibility](https://angular.dev/reference/versions)، [Tailwind مع Angular](https://tailwindcss.com/docs/installation/framework-guides/angular)، [تعطيل Preflight](https://tailwindcss.com/docs/preflight)، [Bootstrap Grid](https://getbootstrap.com/docs/5.3/layout/grid/). رُوجع ملف LICENSE.md داخل حزمة PrimeNG 21.1.10 المنشورة من npm؛ Community برخصة MIT، وليس إصداراً بلاحقة `-lts`. يحتفظ بناء الإنتاج بإشعارات المكتبات في `3rdpartylicenses.txt`.

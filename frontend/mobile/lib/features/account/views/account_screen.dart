import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
import '../../auth/models/account.dart';
import '../../auth/viewmodels/auth_view_model.dart';
import '../../devices/repositories/device_repository.dart';

class AccountScreen extends StatelessWidget {
  const AccountScreen({super.key});
  Future<void> _leave(
    BuildContext context,
    AuthViewModel auth,
    bool all,
  ) async {
    final ok = await confirm(
      context,
      all ? 'الخروج من كل الأجهزة؟' : 'تسجيل الخروج؟',
      all
          ? 'ستحتاج إلى تسجيل الدخول مجدداً على جميع أجهزتك.'
          : 'سيتم تسجيل الخروج من حسابك على هذا الجهاز.',
    );
    if (ok && context.mounted) await auth.logout(all: all);
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthViewModel>();
    final account = auth.account;
    if (account == null) return const SizedBox.shrink();
    return Scaffold(
      appBar: AppBar(title: const Text('حسابي')),
      body: SafeArea(
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 600),
            child: ListView(
              padding: const EdgeInsets.all(20),
              children: [
                Container(
                  padding: const EdgeInsets.all(22),
                  decoration: BoxDecoration(
                    color: pine,
                    borderRadius: BorderRadius.circular(18),
                  ),
                  child: Row(
                    children: [
                      const Icon(
                        Icons.account_circle_outlined,
                        color: paper,
                        size: 44,
                      ),
                      const SizedBox(width: 16),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(
                              account.name,
                              style: const TextStyle(
                                fontSize: 22,
                                color: paper,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                            Text(
                              account.role.label,
                              style: const TextStyle(
                                fontSize: 16,
                                color: Color(0xffd3e8dd),
                              ),
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
                const SizedBox(height: 20),
                if (auth.message != null) FeedbackText(auth.message!),
                if (account.role.isAdmin)
                  const FeedbackText(
                    'لإدارة الجامع، افتح لوحة الإدارة على الموقع.',
                  )
                else ...[
                  _Link(
                    Icons.devices_outlined,
                    'الأجهزة المسجّل دخولها',
                    () => context.push('/sessions'),
                  ),
                  _Link(
                    Icons.lock_outline,
                    'تغيير كلمة المرور',
                    () => context.push('/password'),
                  ),
                ],
                _Link(
                  Icons.menu_book_outlined,
                  'تصنيفات المكتبة',
                  () => context.push('/library'),
                ),
                if (account.role == Role.guardian) _Notifications(auth.devices),
                const SizedBox(height: 28),
                OutlinedButton.icon(
                  onPressed: () => _leave(context, auth, false),
                  icon: const Icon(Icons.logout),
                  label: const Text('تسجيل الخروج'),
                ),
                if (!account.role.isAdmin)
                  TextButton(
                    onPressed: () => _leave(context, auth, true),
                    child: const Text('الخروج من كل الأجهزة'),
                  ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _Link extends StatelessWidget {
  const _Link(this.icon, this.text, this.open);
  final IconData icon;
  final String text;
  final VoidCallback open;
  @override
  Widget build(BuildContext context) => Column(
    children: [
      ListTile(
        contentPadding: EdgeInsets.zero,
        leading: Icon(icon, color: pine),
        title: Text(text),
        trailing: const Icon(Icons.arrow_forward_ios_rounded, size: 16),
        onTap: open,
      ),
      const Divider(),
    ],
  );
}

class _Notifications extends StatelessWidget {
  const _Notifications(this.devices);
  final DeviceRepository devices;
  @override
  Widget build(BuildContext context) => ValueListenableBuilder(
    valueListenable: devices.state,
    builder: (context, state, _) => Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        ListTile(
          contentPadding: EdgeInsets.zero,
          leading: const Icon(Icons.notifications_outlined, color: pine),
          title: const Text('إشعارات الجهاز'),
          subtitle: Text(switch (state) {
            Registration.unavailable => 'غير متاحة في هذه النسخة',
            Registration.pending => 'جارٍ التحقّق…',
            Registration.active => 'مفعّلة على هذا الجهاز',
            Registration.disabled =>
              'السماح بالإشعارات من إعدادات الجهاز مطلوب للتفعيل.',
            Registration.failed => 'تعذّر تحديث تسجيل الجهاز.',
          }),
        ),
        if (state == Registration.disabled || state == Registration.failed)
          TextButton(
            onPressed: () => devices.sync(ask: true),
            child: Text(
              state == Registration.disabled
                  ? 'تفعيل الإشعارات'
                  : 'إعادة المحاولة',
            ),
          ),
      ],
    ),
  );
}

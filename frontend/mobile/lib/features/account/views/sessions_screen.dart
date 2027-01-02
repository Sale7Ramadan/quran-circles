import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
import '../viewmodels/sessions_view_model.dart';

class SessionsScreen extends StatelessWidget {
  const SessionsScreen({super.key});
  Future<void> _end(
    BuildContext context,
    SessionsViewModel vm,
    String? id,
  ) async {
    if (await confirm(
      context,
      id == null ? 'الخروج من باقي الأجهزة؟' : 'الخروج من هذا الجهاز الآخر؟',
      'سيبقى حسابك مفتوحاً على الجهاز اللي عم تستخدمه هلّق.',
    )) {
      await vm.revoke(id);
    }
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<SessionsViewModel>();
    final busy = vm.busy || vm.loading;
    return Scaffold(
      appBar: AppBar(
        title: const Text('الأجهزة المسجّل دخولها'),
        actions: [
          IconButton(
            tooltip: 'تحديث قائمة الأجهزة',
            onPressed: busy ? null : vm.load,
            icon: const Icon(Icons.refresh),
          ),
        ],
      ),
      body: SafeArea(
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 600),
            child: vm.loading
                ? const Center(child: CircularProgressIndicator())
                : vm.message != null
                ? MessagePanel(vm.message!, retry: vm.load)
                : vm.items.isEmpty
                ? MessagePanel('ما في أجهزة لعرضها.', retry: vm.load)
                : ListView.builder(
                    padding: const EdgeInsets.all(20),
                    itemCount: vm.items.length + 1,
                    itemBuilder: (context, index) {
                      if (index == vm.items.length) {
                        if (!vm.items.any((item) => !item.current)) {
                          return const SizedBox.shrink();
                        }
                        return Padding(
                          padding: const EdgeInsets.only(top: 28),
                          child: OutlinedButton(
                            onPressed: busy
                                ? null
                                : () => _end(context, vm, null),
                            child: const Text('الخروج من باقي الأجهزة'),
                          ),
                        );
                      }
                      final item = vm.items[index];
                      final date = MaterialLocalizations.of(context);
                      final day = date.formatMediumDate(item.lastUsed);
                      final time = date.formatTimeOfDay(
                        TimeOfDay.fromDateTime(item.lastUsed),
                      );
                      return Column(
                        children: [
                          ListTile(
                            contentPadding: const EdgeInsets.symmetric(
                              vertical: 10,
                            ),
                            leading: Icon(
                              item.platform == 'Android'
                                  ? Icons.smartphone
                                  : Icons.computer,
                              color: pine,
                            ),
                            title: Text(
                              item.device ??
                                  (item.platform == 'Web'
                                      ? 'الموقع'
                                      : item.platform),
                              style: const TextStyle(
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                            subtitle: Text(
                              '${item.current ? "هذا الجهاز\n" : ""}آخر استخدام\n$day، $time',
                            ),
                            trailing: item.current
                                ? null
                                : TextButton(
                                    onPressed: busy
                                        ? null
                                        : () => _end(context, vm, item.id),
                                    child: const Text('تسجيل الخروج'),
                                  ),
                          ),
                          const Divider(),
                        ],
                      );
                    },
                  ),
          ),
        ),
      ),
    );
  }
}

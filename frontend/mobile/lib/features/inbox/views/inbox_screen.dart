import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../auth/viewmodels/auth_view_model.dart';
import '../../auth/models/account.dart';
import '../../devices/services/messaging_service.dart';
import '../repositories/inbox_repository.dart';
import '../viewmodels/inbox_model.dart';

class InboxButton extends StatefulWidget {
  const InboxButton({super.key});
  @override
  State<InboxButton> createState() => _InboxButtonState();
}

class _InboxButtonState extends State<InboxButton> {
  late final InboxModel vm;
  late final AppLifecycleListener lifecycle;
  late final String session;
  String? showing;
  @override
  void initState() {
    super.initState();
    session = context.read<AuthViewModel>().account!.sessionId;
    vm = InboxModel(context.read<InboxRepository>())..refresh();
    lifecycle = AppLifecycleListener(onResume: vm.refresh);
    final devices = context.read<FirebaseDevices?>();
    if (devices != null) vm.observe(devices, _open);
  }

  Future<void> _open([String? id]) async {
    if (!mounted) return;
    final account = context.read<AuthViewModel>().account;
    if (account?.role != Role.guardian || account?.sessionId != session) return;
    if (!vm.opened) {
      vm.opened = true;
      vm.list.move(1);
      showScreen(context, _Inbox(vm)).whenComplete(() {
        vm.opened = false;
      });
    }
    if (id != null && id != showing) {
      showing = id;
      await showScreen(context, _Detail(vm, id));
      showing = null;
    }
  }

  @override
  void dispose() {
    lifecycle.dispose();
    vm.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: vm.count,
    builder: (_, _) => IconButton(
      onPressed: _open,
      tooltip: 'الإشعارات',
      icon: Badge.count(
        count: vm.count.value ?? 0,
        isLabelVisible: (vm.count.value ?? 0) > 0,
        child: const Icon(Icons.notifications_outlined),
      ),
    ),
  );
}

class _Inbox extends StatelessWidget {
  const _Inbox(this.vm);
  final InboxModel vm;
  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: vm,
    builder: (_, _) => Frame(
      'الإشعارات',
      Column(
        children: [
          Wrap(
            alignment: WrapAlignment.center,
            spacing: 10,
            children: [
              FilterChip(
                label: const Text('غير المقروءة'),
                selected: vm.unread,
                onSelected: vm.filter,
              ),
              TextButton(
                onPressed: vm.marking
                    ? null
                    : () async {
                        if (await confirm(
                              context,
                              'تحديد الكل كمقروء؟',
                              'يشمل كل الإشعارات المتاحة على جميع أجهزتك.',
                            ) &&
                            context.mounted) {
                          await vm.mark(null);
                        }
                      },
                child: const Text('قراءة الكل'),
              ),
            ],
          ),
          if (vm.message != null) FeedbackText(vm.message!),
          Expanded(
            child: PagedBody(
              vm.list,
              'لا توجد إشعارات هنا.',
              (item) => RowLink(
                item.title,
                item.read
                    ? Icons.drafts_outlined
                    : Icons.mark_email_unread_outlined,
                note: dateLabel(item.created),
                tap: () => showScreen(context, _Detail(vm, item.id)),
              ),
            ),
          ),
        ],
      ),
      actions: [
        IconButton(
          tooltip: 'تحديث',
          onPressed: vm.refresh,
          icon: const Icon(Icons.refresh),
        ),
      ],
    ),
  );
}

class _Detail extends StatelessWidget {
  const _Detail(this.vm, this.id);
  final InboxModel vm;
  final String id;
  @override
  Widget build(BuildContext context) => Frame(
    'تفاصيل الإشعار',
    ScreenScope(
      () => vm.detail(id)..load(),
      (detail) => LoadBody(detail, (item) {
        if (!item.read) {
          WidgetsBinding.instance.addPostFrameCallback((_) {
            if (context.mounted &&
                ModalRoute.of(context)?.isCurrent == true &&
                !detail.disposed) {
              vm.mark(item.id);
            }
          });
        }
        return ListView(
          padding: const EdgeInsets.all(20),
          children: [
            Intro(
              item.title,
              dateLabel(item.created),
              icon: Icons.notifications_outlined,
            ),
            SelectableText(
              item.body,
              style: const TextStyle(fontSize: 18, height: 1.8),
            ),
            ListenableBuilder(
              listenable: vm,
              builder: (_, _) => vm.message == null
                  ? const SizedBox.shrink()
                  : FeedbackText(vm.message!),
            ),
          ],
        );
      }),
    ),
  );
}

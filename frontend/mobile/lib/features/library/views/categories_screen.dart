import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:provider/provider.dart';
import 'package:go_router/go_router.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
import '../../prayer_times/views/prayer_times_screen.dart';
import 'lessons_screen.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../viewmodels/categories_view_model.dart';

class CategoriesScreen extends StatelessWidget {
  const CategoriesScreen({super.key});
  @override
  Widget build(BuildContext context) {
    final vm = context.watch<CategoriesViewModel>();
    return Scaffold(
      appBar: AppBar(
        title: const Text('تصنيفات المكتبة'),
        leading: BackButton(
          onPressed: () => context.canPop() ? context.pop() : context.go('/'),
        ),
        actions: [
          IconButton(
            tooltip: 'البحث في كل الدروس',
            onPressed: () => showScreen(context, const LessonsScreen()),
            icon: const Icon(Icons.search),
          ),
          IconButton(
            tooltip: 'تحديث التصنيفات',
            icon: const Icon(Icons.refresh),
            onPressed: vm.loading ? null : vm.load,
          ),
        ],
      ),
      body: SafeArea(
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 640),
            child: Column(
              children: [
                const Padding(
                  padding: EdgeInsets.fromLTRB(20, 12, 20, 8),
                  child: PrayerTimesButton(),
                ),
                const Padding(
                  padding: EdgeInsets.symmetric(horizontal: 12),
                  child: _RashidiLink(),
                ),
                Expanded(
                  child: vm.loading
                      ? const Center(child: CircularProgressIndicator())
                      : vm.message != null
                      ? MessagePanel(vm.message!, retry: vm.load)
                      : vm.items.isEmpty
                      ? const MessagePanel(
                          'لا توجد تصنيفات منشورة حالياً.',
                          icon: Icons.menu_book_outlined,
                        )
                      : ListView.separated(
                          padding: const EdgeInsets.all(20),
                          itemCount: vm.items.length,
                          separatorBuilder: (_, _) => const Divider(),
                          itemBuilder: (context, index) {
                            final item = vm.items[index];
                            return ListTile(
                              contentPadding: const EdgeInsets.symmetric(
                                vertical: 10,
                              ),
                              onTap: () => showScreen(
                                context,
                                LessonsScreen(category: item),
                              ),
                              trailing: const Icon(
                                Icons.arrow_forward_ios_rounded,
                                size: 16,
                              ),
                              leading: item.hasImage
                                  ? SizedBox.square(
                                      dimension: 52,
                                      child: PublicImage(
                                        'categories/${item.id}/image',
                                        thumbnail: true,
                                      ),
                                    )
                                  : const Icon(
                                      Icons.collections_bookmark_outlined,
                                      color: pine,
                                    ),
                              title: Text(
                                item.name,
                                style: const TextStyle(
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                              subtitle: item.description == null
                                  ? null
                                  : Text(item.description!),
                            );
                          },
                        ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _RashidiLink extends StatelessWidget {
  const _RashidiLink();

  static final _officialApp = Uri.https(
    'play.google.com',
    '/store/apps/details',
    {'id': 'com.itkan.rasheedy'},
  );

  Future<void> _open(BuildContext context) async {
    try {
      if (await launchUrl(_officialApp, mode: LaunchMode.externalApplication)) {
        return;
      }
    } on PlatformException {
      // The system has no app that can open the store link.
    }
    if (context.mounted) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('تعذّر فتح صفحة الجزء الرشيدي.')),
      );
    }
  }

  @override
  Widget build(BuildContext context) => ListTile(
    leading: const Icon(Icons.menu_book_outlined, color: pine),
    trailing: const Icon(Icons.open_in_new_outlined),
    title: const Text('الجزء الرشيدي'),
    subtitle: const Text('تطبيق إتقان على Google Play'),
    onTap: () => _open(context),
  );
}

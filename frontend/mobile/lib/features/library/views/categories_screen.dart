import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:go_router/go_router.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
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
                        onTap: () =>
                            showScreen(context, LessonsScreen(category: item)),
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
                          style: const TextStyle(fontWeight: FontWeight.w600),
                        ),
                        subtitle: item.description == null
                            ? null
                            : Text(item.description!),
                      );
                    },
                  ),
          ),
        ),
      ),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:go_router/go_router.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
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
                        leading: const Icon(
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

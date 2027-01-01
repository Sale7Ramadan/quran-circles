import 'package:flutter/material.dart';
import '../dates.dart';
import '../load_model.dart';
import '../theme/app_theme.dart';
import 'common.dart';

export '../dates.dart';

class Frame extends StatelessWidget {
  const Frame(this.title, this.body, {super.key, this.actions, this.bottom});
  final String title;
  final Widget body;
  final List<Widget>? actions;
  final Widget? bottom;
  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: Text(title), actions: actions),
    bottomNavigationBar: bottom,
    body: SafeArea(
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 720),
          child: body,
        ),
      ),
    ),
  );
}

class Intro extends StatelessWidget {
  const Intro(
    this.title,
    this.subtitle, {
    super.key,
    this.icon = Icons.auto_stories_outlined,
    this.trailing,
  });
  final String title, subtitle;
  final IconData icon;
  final Widget? trailing;
  @override
  Widget build(BuildContext context) => Container(
    margin: const EdgeInsets.only(bottom: 20),
    padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 22),
    decoration: BoxDecoration(
      color: pine,
      borderRadius: BorderRadius.circular(18),
    ),
    child: Row(
      children: [
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                title,
                style: const TextStyle(
                  color: paper,
                  fontSize: 23,
                  fontWeight: FontWeight.w600,
                ),
              ),
              if (subtitle.isNotEmpty)
                Text(
                  subtitle,
                  style: const TextStyle(
                    color: Color(0xffe2eee8),
                    fontSize: 15,
                  ),
                ),
            ],
          ),
        ),
        const SizedBox(width: 12),
        trailing ?? Icon(icon, color: const Color(0xffe8c98c), size: 36),
      ],
    ),
  );
}

class RowLink extends StatelessWidget {
  const RowLink(
    this.title,
    this.icon, {
    super.key,
    this.note,
    this.tap,
    this.leading,
    this.footer,
  });
  final String title;
  final String? note;
  final IconData icon;
  final Widget? leading, footer;
  final VoidCallback? tap;
  @override
  Widget build(BuildContext context) {
    final subtitle = note == null || note!.isEmpty
        ? null
        : Text(note!, style: const TextStyle(color: muted));
    return Column(
      children: [
        ListTile(
          contentPadding: const EdgeInsets.symmetric(
            vertical: 5,
            horizontal: 4,
          ),
          title: Text(
            title,
            style: const TextStyle(fontWeight: FontWeight.w600),
          ),
          subtitle: footer == null
              ? subtitle
              : Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [?subtitle, footer!],
                ),
          leading: leading ?? Icon(icon, color: pine),
          trailing: tap == null
              ? null
              : const Icon(
                  Icons.arrow_forward_ios_rounded,
                  size: 16,
                  color: muted,
                ),
          onTap: tap,
        ),
        const Divider(),
      ],
    );
  }
}

class LoadBody<T> extends StatelessWidget {
  const LoadBody(this.vm, this.buildData, {super.key});
  final LoadModel<T> vm;
  final Widget Function(T) buildData;
  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: vm,
    builder: (_, _) => vm.busy
        ? const Center(child: CircularProgressIndicator())
        : vm.error != null
        ? MessagePanel(vm.error!, retry: vm.load)
        : vm.value == null
        ? const SizedBox.shrink()
        : buildData(vm.value as T),
  );
}

class Pager extends StatelessWidget {
  const Pager(this.page, this.pages, this.move, {super.key});
  final int page, pages;
  final void Function(int) move;
  @override
  Widget build(BuildContext context) => pages < 2
      ? const SizedBox.shrink()
      : Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            IconButton(
              tooltip: 'السابق',
              onPressed: page > 1 ? () => move(page - 1) : null,
              icon: const Icon(Icons.arrow_back),
            ),
            Flexible(child: Text('$page من $pages')),
            IconButton(
              tooltip: 'التالي',
              onPressed: page < pages ? () => move(page + 1) : null,
              icon: const Icon(Icons.arrow_forward),
            ),
          ],
        );
}

class PagedBody<T> extends StatelessWidget {
  const PagedBody(this.vm, this.empty, this.row, {super.key, this.header});
  final PageModel<T> vm;
  final String empty;
  final Widget Function(T) row;
  final Widget? header;
  @override
  Widget build(BuildContext context) => LoadBody(
    vm,
    (data) => RefreshIndicator(
      onRefresh: vm.load,
      child: ListView.builder(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.all(18),
        itemCount: data.items.length + 2,
        itemBuilder: (context, i) {
          if (i == 0) return header ?? const SizedBox.shrink();
          if (i > data.items.length) {
            return data.items.isEmpty
                ? FeedbackText(empty)
                : Pager(data.page, data.pages, vm.move);
          }
          return row(data.items[i - 1]);
        },
      ),
    ),
  );
}

class DateButton extends StatelessWidget {
  const DateButton(
    this.label,
    this.value,
    this.changed, {
    super.key,
    this.future = false,
  });
  final String label;
  final DateTime? value;
  final ValueChanged<DateTime> changed;
  final bool future;
  @override
  Widget build(BuildContext context) => OutlinedButton.icon(
    icon: const Icon(Icons.calendar_today_outlined, size: 18),
    label: Text('$label ${value == null ? "" : readableDay(day(value!))}'),
    onPressed: () async {
      final date = await showDatePicker(
        context: context,
        initialDate: value ?? damascusToday(),
        firstDate: DateTime(1900),
        lastDate: future ? DateTime(9999, 12, 31) : damascusToday(),
      );
      if (date != null && context.mounted) changed(date);
    },
  );
}

void notice(BuildContext context, String message) {
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(content: Text(message)));
}

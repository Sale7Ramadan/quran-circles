import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../core/network/session_api.dart';
import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../records/models/record.dart';
import '../../study/models/scope.dart';
import '../models/board.dart';
import '../repositories/attendance_repository.dart';
import '../services/attendance_api.dart';
import '../viewmodels/attendance_model.dart';

class AttendanceScreen extends StatelessWidget {
  const AttendanceScreen(this.circle, {super.key});
  final Circle circle;
  @override
  Widget build(BuildContext context) => ScreenScope(
    () => AttendanceModel(
      AttendanceRepository(AttendanceApi(context.read<SessionApi>(), circle)),
    )..load(),
    (vm) => ListenableBuilder(
      listenable: vm,
      builder: (context, _) {
        Future<bool> discard() async =>
            !vm.dirty ||
            await confirm(
              context,
              'تغادر قبل حفظ الحضور؟',
              'اختياراتك بهالصفحة لسه ما انحفظت.',
            );
        Future<void> move(int page, [DateTime? date]) async {
          if (await discard() && context.mounted) vm.move(page, selected: date);
        }

        return PopScope(
          canPop: !vm.saving && !vm.dirty,
          onPopInvokedWithResult: (popped, result) async {
            if (!popped && !vm.saving && await discard() && context.mounted) {
              Navigator.pop(context);
            }
          },
          child: Frame(
            'حضور ${circle.name}',
            Column(
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Flexible(
                      child: DateButton(
                        'التاريخ',
                        vm.date,
                        (date) => move(1, date),
                      ),
                    ),
                    IconButton(
                      tooltip: 'تحديث الحضور',
                      onPressed: vm.saving ? null : () => move(vm.page),
                      icon: const Icon(Icons.refresh),
                    ),
                  ],
                ),
                Expanded(
                  child: LoadBody(
                    vm,
                    (b) => ListView.builder(
                      padding: const EdgeInsets.symmetric(horizontal: 18),
                      itemCount: b.rows.items.length + 2,
                      itemBuilder: (context, i) {
                        if (i == 0) {
                          return FeedbackText(
                            !b.writable
                                ? 'تسجيل الحضور غير متاح بهالموعد.'
                                : b.rows.items.isEmpty
                                ? 'ما في طلاب بهالموعد.'
                                : b.rows.pages > 1
                                ? 'الحضور محدّد مسبقاً للطلاب بلا تسجيل. غيّر حالة الغايبين واحفظ الحضور بكل صفحة.'
                                : 'الحضور محدّد مسبقاً للطلاب بلا تسجيل. غيّر حالة الغايبين واحفظ الحضور.',
                          );
                        }
                        if (i > b.rows.items.length) {
                          return Pager(b.rows.page, b.rows.pages, move);
                        }
                        final row = b.rows.items[i - 1];
                        return _Mark(row, vm, b.writable);
                      },
                    ),
                  ),
                ),
                if (vm.feedback != null)
                  Padding(
                    padding: const EdgeInsets.symmetric(horizontal: 20),
                    child: FeedbackText(vm.feedback!),
                  ),
                if (vm.value?.writable == true)
                  Padding(
                    padding: const EdgeInsets.all(12),
                    child: vm.review
                        ? PrimaryAction(
                            'إعادة تحميل الحضور',
                            onPressed: () => move(vm.page),
                          )
                        : PrimaryAction(
                            'حفظ الحضور',
                            busy: vm.saving,
                            onPressed: vm.canSave ? () => vm.submit() : null,
                          ),
                  ),
              ],
            ),
          ),
        );
      },
    ),
  );
}

class _Mark extends StatelessWidget {
  const _Mark(this.row, this.vm, this.writable);
  final AttendanceRow row;
  final AttendanceModel vm;
  final bool writable;
  Future<void> _notes(BuildContext context) async {
    var text = row.notes;
    final value = await showDialog<String>(
      context: context,
      builder: (c) => AlertDialog(
        title: Text(row.name),
        content: TextFormField(
          initialValue: text,
          onChanged: (s) => text = s,
          maxLength: 10000,
          maxLines: 4,
          decoration: const InputDecoration(labelText: 'ملاحظات'),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(c),
            child: const Text('إلغاء'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(c, text),
            child: const Text('تطبيق'),
          ),
        ],
      ),
    );
    if (value != null && context.mounted) vm.mark(row, row.status, value);
  }

  @override
  Widget build(BuildContext context) {
    final editable = writable && row.writable && !vm.saving && !vm.review;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Expanded(
              child: Text(
                row.name,
                style: const TextStyle(fontWeight: FontWeight.w600),
              ),
            ),
            if (editable && row.status != null)
              IconButton(
                tooltip: 'ملاحظات',
                onPressed: () => _notes(context),
                icon: const Icon(Icons.edit_note_outlined),
              ),
            if (editable && row.id != null)
              IconButton(
                tooltip: 'حذف التسجيل',
                onPressed: vm.dirty
                    ? null
                    : () async {
                        if (await confirm(context, 'حذف التسجيل؟', row.name) &&
                            context.mounted) {
                          await vm.submit(delete: row);
                        }
                      },
                icon: const Icon(Icons.delete_outline),
              ),
          ],
        ),
        if (editable)
          Wrap(
            spacing: 6,
            children: [
              for (var n = 1; n <= 3; n++)
                ChoiceChip(
                  label: Text(attendanceLabels[n]),
                  selected: row.status == n,
                  showCheckmark: true,
                  onSelected: (yes) => vm.mark(
                    row,
                    yes ? n : row.original,
                    yes || row.original != null ? row.notes : row.originalNotes,
                  ),
                ),
            ],
          )
        else
          Text(attendanceLabels[row.status ?? 0]),
        if (row.notes.isNotEmpty) Text(row.notes),
        const SizedBox(height: 12),
        const Divider(),
        const SizedBox(height: 12),
      ],
    );
  }
}

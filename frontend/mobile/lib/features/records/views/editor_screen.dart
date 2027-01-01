import 'package:flutter/material.dart';
import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../models/record.dart';
import 'rating_picker.dart';
import '../repositories/records_repository.dart';
import '../viewmodels/editor_model.dart';

class EditorScreen extends StatefulWidget {
  const EditorScreen(this.repo, this.kind, {super.key, this.record});
  final RecordsRepository repo;
  final RecordKind kind;
  final StudyRecord? record;
  @override
  State<EditorScreen> createState() => _EditorState();
}

class _EditorState extends State<EditorScreen> {
  late final vm = EditorModel(widget.repo, widget.kind, widget.record);
  @override
  void dispose() {
    vm.dispose();
    super.dispose();
  }

  Future<void> _submit({bool delete = false}) async {
    if (delete &&
        !await confirm(
          context,
          'حذف السجل؟',
          'سيُحذف السجل المحدد من سجل الطالب.',
        )) {
      return;
    }
    if (!mounted) return;
    FocusScope.of(context).unfocus();
    final ok = await vm.submit(delete: delete);
    if (!mounted) return;
    if (ok) {
      Navigator.pop(context, true);
      notice(context, delete ? 'تم الحذف' : 'تم الحفظ');
    }
  }

  Widget field(
    String key,
    String label, {
    bool number = false,
    bool optional = false,
  }) => _Input(
    label,
    vm.fields[key] ?? '',
    (v) => vm.fields[key] = v,
    number: number,
    optional: optional,
    max: key == 'title' ? 200 : null,
  );
  @override
  Widget build(BuildContext context) {
    final kind = widget.kind;
    final exam = kind == RecordKind.exam;
    return ListenableBuilder(
      listenable: vm,
      builder: (_, _) => PopScope(
        canPop: !vm.busy,
        child: Frame(
          '${widget.record == null ? "إضافة" : "تعديل"} · ${kind.label}',
          AbsorbPointer(
            absorbing: vm.busy,
            child: Align(
              alignment: Alignment.topCenter,
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(20),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    if (exam) ...[
                      field('title', 'عنوان الاختبار'),
                      for (final q in vm.questions)
                        _Question(
                          q,
                          key: ObjectKey(q),
                          remove: vm.questions.length > 1
                              ? () => vm.remove(q)
                              : null,
                        ),
                      TextButton.icon(
                        onPressed: vm.questions.length < 100
                            ? vm.addQuestion
                            : null,
                        icon: const Icon(Icons.add),
                        label: const Text('إضافة سؤال'),
                      ),
                    ] else ...[
                      field('juzNumber', 'رقم الجزء', number: true),
                      Row(
                        children: [
                          Expanded(
                            child: field('fromPage', 'من صفحة', number: true),
                          ),
                          const SizedBox(width: 12),
                          Expanded(
                            child: field('toPage', 'إلى صفحة', number: true),
                          ),
                        ],
                      ),
                    ],
                    if (kind.hasRating)
                      RatingPicker(
                        value: vm.rating,
                        onSelected: vm.selectRating,
                        revision: kind == RecordKind.revision,
                      ),
                    if (kind == RecordKind.revision)
                      field('revisionText', 'نص المراجعة'),
                    if (kind == RecordKind.homework) ...[
                      field('description', 'وصف الواجب'),
                      DateButton(
                        'تاريخ الاستحقاق',
                        vm.due,
                        vm.setDate,
                        future: true,
                      ),
                      if (vm.due != null)
                        TextButton(
                          onPressed: () => vm.setDate(null),
                          child: const Text('مسح التاريخ'),
                        ),
                    ] else ...[
                      DateButton(
                        vm.selectedDate == damascusToday()
                            ? 'اليوم'
                            : 'التاريخ',
                        vm.selectedDate,
                        vm.setDate,
                      ),
                      const SizedBox(height: 16),
                      field('notes', 'ملاحظات', optional: true),
                    ],
                    if (exam)
                      DropdownButtonFormField<int>(
                        initialValue: vm.result,
                        decoration: const InputDecoration(labelText: 'النتيجة'),
                        items: const [
                          DropdownMenuItem(value: 1, child: Text('ناجح')),
                          DropdownMenuItem(value: 2, child: Text('راسب')),
                        ],
                        onChanged: (v) => vm.result = v,
                      ),
                    if (vm.error != null) FeedbackText(vm.error!),
                    const SizedBox(height: 16),
                    if (vm.review)
                      PrimaryAction(
                        'العودة وتحديث القائمة',
                        onPressed: () => Navigator.pop(context, true),
                      )
                    else
                      PrimaryAction(
                        'حفظ',
                        busy: vm.busy,
                        onPressed: () => _submit(),
                      ),
                    if (widget.record != null && !vm.review)
                      TextButton.icon(
                        onPressed: vm.busy ? null : () => _submit(delete: true),
                        icon: const Icon(Icons.delete_outline),
                        label: const Text('حذف السجل'),
                      ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _Question extends StatelessWidget {
  const _Question(this.q, {super.key, required this.remove});
  final QuestionDraft q;
  final VoidCallback? remove;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(top: 18),
    child: Column(
      children: [
        Row(
          children: [
            Expanded(
              child: _Input(
                'رقم السؤال',
                q.number,
                (v) => q.number = v,
                number: true,
              ),
            ),
            IconButton(
              tooltip: 'إزالة السؤال',
              onPressed: remove,
              icon: const Icon(Icons.remove_circle_outline),
            ),
          ],
        ),
        _Input('نص السؤال', q.text, (v) => q.text = v, optional: true),
        Row(
          children: [
            Expanded(
              child: _Input(
                'الدرجة العظمى *',
                q.max,
                (v) => q.max = v,
                number: true,
              ),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: _Input(
                'المحصلة *',
                q.score,
                (v) => q.score = v,
                number: true,
              ),
            ),
          ],
        ),
        _Input('ملاحظات السؤال', q.note, (v) => q.note = v),
        const Divider(),
      ],
    ),
  );
}

class _Input extends StatelessWidget {
  const _Input(
    this.label,
    this.value,
    this.changed, {
    this.number = false,
    this.optional = false,
    this.max,
  });
  final String label, value;
  final ValueChanged<String> changed;
  final bool number, optional;
  final int? max;
  @override
  Widget build(BuildContext context) => Padding(
    padding: const EdgeInsets.only(bottom: 16),
    child: TextFormField(
      initialValue: value,
      onChanged: number ? (value) => changed(normalizeNumber(value)) : changed,
      textInputAction: number ? TextInputAction.next : null,
      keyboardType: number ? TextInputType.number : TextInputType.multiline,
      maxLength: max ?? (number ? 12 : 10000),
      maxLines: number ? 1 : 4,
      minLines: 1,
      decoration: InputDecoration(
        labelText: optional ? null : label,
        label: optional
            ? Text.rich(
                TextSpan(
                  text: label,
                  children: const [
                    TextSpan(
                      text: ' (اختياري)',
                      style: TextStyle(fontSize: 12),
                    ),
                  ],
                ),
              )
            : null,
        counterText: '',
      ),
    ),
  );
}

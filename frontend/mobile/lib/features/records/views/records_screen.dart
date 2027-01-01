import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../core/network/session_api.dart';
import '../../../shared/load_model.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../study/models/scope.dart';
import '../models/record.dart';
import '../repositories/records_repository.dart';
import '../services/records_api.dart';
import 'editor_screen.dart';

class RecordsScreen extends StatelessWidget {
  const RecordsScreen(
    this.learner,
    this.kind, {
    super.key,
    required this.onChanged,
  });
  final VoidCallback onChanged;
  final Learner learner;
  final RecordKind kind;

  static Future<bool?> showDetails(
    BuildContext context,
    Learner learner,
    StudyRecord item,
  ) {
    final repo = RecordsRepository(
      RecordsApi(context.read<SessionApi>(), learner, item.kind),
    );
    return showScreen<bool>(context, _Details(item, repo));
  }

  @override
  Widget build(BuildContext context) {
    final repo = RecordsRepository(
      RecordsApi(context.read<SessionApi>(), learner, kind),
    );
    final attendance = kind == RecordKind.attendance;
    return ScreenScope(() => PageModel(repo.list)..load(), (vm) {
      Future<void> open(Widget child) async {
        if (await showScreen<bool>(context, child) == true && !vm.disposed) {
          onChanged();
          await vm.move(1);
        }
      }

      return Frame(
        kind.label,
        PagedBody(
          vm,
          'لا توجد سجلات بعد.',
          (item) => RowLink(
            item.heading,
            kind.icon,
            note: [
              if (kind == RecordKind.recitation) item.rating,
              kind == RecordKind.attendance
                  ? item.date
                  : studyDateLabel(studyDay(item.date)),
              item.data['circleName'],
              if (kind == RecordKind.exam) item.result,
              if (item.data['dueDate'] != null)
                'الاستحقاق ${readableDay(item.data["dueDate"])}',
              if (item.data['isClosed'] == true) 'مغلق',
            ].whereType<String>().join(' · '),
            tap: () => open(_Details(item, repo)),
          ),
          header: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(learner.name, style: Theme.of(context).textTheme.titleLarge),
              if (attendance)
                ScreenScope(
                  () => LoadModel(repo.attendanceSummary)..load(),
                  (m) => LoadBody(m, (text) => Text(text)),
                ),
              const SizedBox(height: 16),
            ],
          ),
        ),
        actions: [
          if (learner.canCreate && !attendance)
            TextButton.icon(
              onPressed: () => open(EditorScreen(repo, kind)),
              icon: const Icon(Icons.add),
              label: const Text('إضافة'),
            ),
        ],
      );
    });
  }
}

class _Details extends StatelessWidget {
  const _Details(this.item, this.repo);
  final StudyRecord item;
  final RecordsRepository repo;
  @override
  Widget build(BuildContext context) => Frame(
    item.kind.label,
    ScreenScope(
      () => LoadModel<StudyRecord>(
        (t) async => item.kind == RecordKind.attendance
            ? item
            : await repo.one(item.id, t),
      )..load(),
      (vm) => LoadBody(
        vm,
        (r) => ListView(
          padding: const EdgeInsets.all(20),
          children: [
            Intro(
              r.heading,
              r.kind == RecordKind.attendance
                  ? r.date
                  : studyDateLabel(studyDay(r.date)),
              icon: r.kind.icon,
            ),
            if (r.kind == RecordKind.recitation)
              ListTile(
                contentPadding: EdgeInsets.zero,
                leading: Icon(
                  r.data['rating'] == 4
                      ? Icons.replay
                      : r.data['rating'] == null
                      ? Icons.pending_outlined
                      : Icons.check_circle_outline,
                ),
                title: Text('التقييم · ${r.rating}'),
                subtitle: r.data['rating'] == null || r.data['rating'] == 4
                    ? const Text('لا تدخل هذه الصفحات في الإنجاز حالياً.')
                    : null,
              ),
            Text(
              [
                r.data['circleName'],
                r.data['teacherName'],
              ].whereType<String>().join(' · '),
            ),
            if (r.data['dueDate'] != null)
              Text('الاستحقاق ${readableDay(r.data["dueDate"])}'),
            if (r.kind == RecordKind.exam)
              Text(
                [
                  r.result,
                  if (r.data['percentage'] != null) '${r.data["percentage"]}%',
                ].join(' · '),
              ),
            for (final field in textFields.entries)
              if (r.data[field.key] != null)
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(field.value),
                  subtitle: Text(r.data[field.key]),
                ),
            for (final q in r.questions)
              ListTile(
                contentPadding: EdgeInsets.zero,
                title: Text(
                  'سؤال ${q["questionNumber"]} · ${q["questionText"] ?? ""}',
                ),
                subtitle: Text(
                  [
                    if (q['maxScore'] != null)
                      '${q["obtainedScore"]} من ${q["maxScore"]}',
                    q['notes'],
                  ].whereType<String>().join('\n'),
                ),
              ),
            if (r.editable)
              FilledButton(
                onPressed: () async {
                  if (await showScreen<bool>(
                            context,
                            EditorScreen(repo, r.kind, record: r),
                          ) ==
                          true &&
                      context.mounted) {
                    Navigator.pop(context, true);
                  }
                },
                child: const Text('تعديل أو حذف'),
              ),
          ],
        ),
      ),
    ),
  );
}

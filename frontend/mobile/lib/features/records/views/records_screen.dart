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

class RecordsScreen extends StatefulWidget {
  const RecordsScreen(
    this.learner,
    this.kind, {
    super.key,
    required this.onChanged,
    this.onRoster,
    this.latestRecitation,
  });
  final VoidCallback onChanged;
  final VoidCallback? onRoster;
  final StudyRecord? Function()? latestRecitation;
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
    return showScreen<bool>(
      context,
      _Details(item, repo, teacher: learner.teacher),
    );
  }

  @override
  State<RecordsScreen> createState() => _RecordsScreenState();
}

class _RecordsScreenState extends State<RecordsScreen> {
  StudyRecord? recent;

  @override
  Widget build(BuildContext context) {
    final learner = widget.learner;
    final kind = widget.kind;
    final repo = RecordsRepository(
      RecordsApi(context.read<SessionApi>(), learner, kind),
    );
    final attendance = kind == RecordKind.attendance;
    final teacherExam = learner.teacher && kind == RecordKind.exam;
    return ScreenScope(() => PageModel(repo.list)..load(), (vm) {
      Future<void> open(Widget child) async {
        if (await showScreen<bool>(context, child) == true &&
            mounted &&
            !vm.disposed) {
          if (recent != null) setState(() => recent = null);
          widget.onChanged();
          await vm.move(1);
        }
      }

      Future<void> add() async {
        final result = await showScreen<RecordEditResult>(
          context,
          EditorScreen(
            repo,
            kind,
            suggestedRange: kind == RecordKind.recitation
                ? widget.latestRecitation?.call()?.pageRange
                : null,
          ),
        );
        if (result == null || !mounted || vm.disposed) return;
        setState(() => recent = result.created);
        widget.onChanged();
        await vm.move(1);
      }

      final body = PagedBody(
        vm,
        'لا توجد سجلات بعد.',
        (item) => RowLink(
          item.heading,
          kind.icon,
          note: [
            if (kind.hasRating) item.rating,
            kind == RecordKind.attendance
                ? item.date
                : studyDateLabel(studyDay(item.date)),
            item.data['circleName'],
            if (teacherExam) _examGrade(item),
            if (kind == RecordKind.exam && !teacherExam) item.result,
            if (item.data['dueDate'] != null)
              'موعد التسليم ${readableDay(item.data["dueDate"])}',
            if (item.data['isClosed'] == true) 'مغلق',
          ].whereType<String>().join(' · '),
          footer: teacherExam ? _ExamResult(item) : null,
          tap: () => open(_Details(item, repo, teacher: learner.teacher)),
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
      );
      return Frame(
        kind.label,
        learner.canCreate && !attendance
            ? Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Padding(
                    padding: const EdgeInsets.fromLTRB(18, 8, 18, 0),
                    child: FilledButton.icon(
                      onPressed: add,
                      icon: const Icon(Icons.add),
                      label: const Text('إضافة'),
                    ),
                  ),
                  if (recent case final StudyRecord saved)
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 18),
                      child: RowLink(
                        'آخر سجل أضفته',
                        kind.icon,
                        note: saved.heading,
                        tap: () => open(
                          _Details(saved, repo, teacher: learner.teacher),
                        ),
                      ),
                    ),
                  Expanded(child: body),
                ],
              )
            : body,
        actions: [
          if (widget.onRoster != null)
            IconButton(
              tooltip: 'العودة إلى طلاب الحلقة',
              icon: const Icon(Icons.groups_outlined),
              onPressed: widget.onRoster,
            ),
        ],
      );
    });
  }
}

String? _examGrade(StudyRecord record) {
  final percentage = record.data['percentage'] as num?;
  return percentage == null ? null : 'العلامة ${percentage.round()}%';
}

class _ExamResult extends StatelessWidget {
  const _ExamResult(this.record);
  final StudyRecord record;
  @override
  Widget build(BuildContext context) {
    final colors = Theme.of(context).colorScheme;
    return Text(
      record.result,
      style: TextStyle(
        color: record.data['result'] == 1 ? colors.primary : colors.error,
        fontWeight: FontWeight.w600,
      ),
    );
  }
}

class _Details extends StatelessWidget {
  const _Details(this.item, this.repo, {required this.teacher});
  final StudyRecord item;
  final RecordsRepository repo;
  final bool teacher;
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
                  ? readableDay(r.date)
                  : studyDateLabel(studyDay(r.date)),
              icon: r.kind.icon,
            ),
            if (r.kind.hasRating)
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
                subtitle:
                    r.kind == RecordKind.recitation &&
                        (r.data['rating'] == null || r.data['rating'] == 4)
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
              Text('موعد التسليم ${readableDay(r.data["dueDate"])}'),
            if (r.kind == RecordKind.exam && !teacher)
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
                  [
                    'سؤال ${q["questionNumber"]}',
                    if (q['questionText'] is String &&
                        (q['questionText'] as String).trim().isNotEmpty)
                      q['questionText'],
                  ].join(' · '),
                ),
                subtitle: Text(
                  [
                    if (q['maxScore'] case final num maxScore)
                      if (q['obtainedScore'] case final num obtainedScore)
                        teacher
                            ? '${obtainedScore.round()} من ${maxScore.round()}'
                            : '$obtainedScore من $maxScore',
                    q['notes'],
                  ].whereType<String>().join('\n'),
                ),
              ),
            if (teacher && r.kind == RecordKind.exam) ...[
              const SizedBox(height: 12),
              ListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('نتيجة الاختبار'),
                subtitle: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (_examGrade(r) case final String grade) Text(grade),
                    _ExamResult(r),
                  ],
                ),
              ),
            ],
            if (r.editable)
              FilledButton(
                onPressed: () async {
                  if (await showScreen<RecordEditResult>(
                            context,
                            EditorScreen(repo, r.kind, record: r),
                          ) !=
                          null &&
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

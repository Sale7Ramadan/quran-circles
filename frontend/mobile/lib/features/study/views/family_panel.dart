import 'package:flutter/material.dart';
import '../../../shared/dates.dart';
import '../../../shared/theme/app_theme.dart';
import '../../records/models/record.dart';
import '../models/family_snapshot.dart';

class FamilyPanel extends StatelessWidget {
  const FamilyPanel(this.data, {super.key, required this.onOpen});
  final FamilySnapshot data;
  final ValueChanged<StudyRecord> onOpen;

  @override
  Widget build(BuildContext context) {
    final last = data.recitation;
    final missed = data.absence;
    return Padding(
      padding: const EdgeInsets.only(bottom: 14),
      child: Material(
        color: Colors.white,
        clipBehavior: Clip.antiAlias,
        shape: RoundedRectangleBorder(
          side: const BorderSide(color: line),
          borderRadius: BorderRadius.circular(16),
        ),
        child: Column(
          children: [
            _row(
              RecordKind.recitation,
              'آخر تسميع',
              last == null
                  ? 'لا يوجد تسميع مسجّل'
                  : '${last.pageRangeLabel}\n${studyDateLabel(studyDay(last.date))}',
              last,
              grade: last?.rating,
            ),
            const Divider(indent: 16, endIndent: 16),
            if (data.homework.isEmpty)
              _row(
                RecordKind.homework,
                'آخر الواجبات',
                'لا توجد واجبات مسجّلة',
                null,
              ),
            for (final task in data.homework)
              _row(
                RecordKind.homework,
                'واجب',
                [
                  task.pageRangeLabel,
                  if (task.data['dueDate'] != null)
                    'موعد التسليم ${readableDay(task.data["dueDate"])}',
                ].join('\n'),
                task,
              ),
            const Divider(indent: 16, endIndent: 16),
            _row(
              RecordKind.attendance,
              'آخر غياب',
              missed == null
                  ? 'لا يوجد غياب مسجّل'
                  : '${missed.data["status"] == 3 ? "غياب بعذر" : "غياب"} · ${readableDay(missed.date)}',
              missed,
            ),
          ],
        ),
      ),
    );
  }

  Widget _row(
    RecordKind kind,
    String title,
    String detail,
    StudyRecord? item, {
    String? grade,
  }) => Semantics(
    button: item != null,
    child: InkWell(
      onTap: item == null ? null : () => onOpen(item),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
        child: Row(
          children: [
            Icon(
              kind == RecordKind.attendance
                  ? Icons.event_busy_outlined
                  : kind.icon,
              color: pine,
              size: 26,
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Wrap(
                    spacing: 10,
                    crossAxisAlignment: WrapCrossAlignment.center,
                    children: [
                      Text(
                        title,
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                      if (grade != null)
                        Text(
                          grade,
                          style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.w600,
                            color: item?.data['rating'] == 4
                                ? const Color(0xff97461d)
                                : pine,
                          ),
                        ),
                    ],
                  ),
                  Text(
                    detail,
                    style: const TextStyle(
                      color: muted,
                      fontSize: 15,
                      height: 1.5,
                    ),
                  ),
                ],
              ),
            ),
            if (item != null)
              const Icon(
                Icons.arrow_forward_ios_rounded,
                size: 15,
                color: muted,
              ),
          ],
        ),
      ),
    ),
  );
}

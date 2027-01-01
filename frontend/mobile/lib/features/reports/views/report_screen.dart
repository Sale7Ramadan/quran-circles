import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../core/network/session_api.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../study/models/scope.dart';
import '../../auth/models/account.dart';
import '../../study/views/student_screen.dart';
import '../repositories/report_repository.dart';
import '../services/report_api.dart';
import '../viewmodels/report_model.dart';

class ReportScreen extends StatelessWidget {
  const ReportScreen(this.mosque, {super.key, this.learner, this.circle});
  final String mosque;
  final Learner? learner;
  final Circle? circle;
  static const groups = {
    'students': 'الطلاب',
    'attendance': 'الحضور',
    'recitations': 'التسميع',
    'revisions': 'المراجعة',
    'examinations': 'الاختبارات',
    'circles': 'الحلقة',
  };
  @override
  Widget build(BuildContext context) => ScreenScope(
    () => ReportModel(
      ReportRepository(
        ReportApi(context.read<SessionApi>()),
        mosque,
        circleId: circle?.id,
        studentId: learner?.id,
      ),
    )..load(),
    (vm) => ListenableBuilder(
      listenable: vm,
      builder: (_, _) => Frame(
        'تقرير ${learner?.name ?? circle?.name}',
        Column(
          children: [
            Wrap(
              spacing: 6,
              alignment: WrapAlignment.center,
              children: [
                DateButton('من', vm.start, (d) => vm.update(from: d)),
                DateButton('إلى', vm.end, (d) => vm.update(to: d)),
              ],
            ),
            if (learner != null)
              SwitchListTile(
                title: const Text('تفاصيل السجل'),
                value: vm.history,
                onChanged: (b) => vm.update(detailed: b),
              )
            else
              SingleChildScrollView(
                scrollDirection: Axis.horizontal,
                padding: const EdgeInsets.symmetric(horizontal: 16),
                child: Row(
                  children: [
                    for (final e in groups.entries)
                      Padding(
                        padding: const EdgeInsetsDirectional.only(end: 6),
                        child: ChoiceChip(
                          label: Text(e.value),
                          selected: e.key == vm.type,
                          onSelected: (_) => vm.update(group: e.key),
                        ),
                      ),
                  ],
                ),
              ),
            Expanded(
              child: LoadBody(
                vm,
                (r) => ListView.builder(
                  padding: const EdgeInsets.all(16),
                  itemCount: r.rows.length + 2,
                  itemBuilder: (context, i) {
                    if (i == 0) {
                      return Intro(
                        r.title,
                        r.metrics.join(' · '),
                        icon: Icons.insights,
                      );
                    }
                    if (i > r.rows.length) {
                      return Column(
                        children: [
                          if (r.rows.isEmpty)
                            const Text('لا توجد بيانات ضمن الفترة المختارة.'),
                          if (r.note != null) Text(r.note!),
                          Pager(r.page, r.pages, (n) => vm.update(number: n)),
                        ],
                      );
                    }
                    final cells = r.rows[i - 1];
                    return Column(
                      children: [
                        for (
                          var n = 0;
                          n < cells.length && n < r.columns.length;
                          n++
                        )
                          Padding(
                            padding: const EdgeInsets.symmetric(vertical: 5),
                            child: Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Expanded(child: Text(r.columns[n])),
                                Expanded(
                                  child: Text(
                                    '${cells[n] ?? "—"}',
                                    style: const TextStyle(
                                      fontWeight: FontWeight.w600,
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ),
                        if (circle != null &&
                            vm.type == 'students' &&
                            cells.isNotEmpty)
                          TextButton.icon(
                            onPressed: () => showScreen(
                              context,
                              Frame(
                                'سجل الطالب',
                                StudentBody(
                                  Learner(
                                    Role.teacher,
                                    r.ids[i - 1],
                                    cells.first.toString(),
                                    mosque,
                                    circle: circle,
                                  ),
                                ),
                              ),
                            ),
                            icon: const Icon(Icons.visibility_outlined),
                            label: const Text('عرض السجل للقراءة'),
                          ),
                        const SizedBox(height: 12),
                        const Divider(),
                        const SizedBox(height: 12),
                      ],
                    );
                  },
                ),
              ),
            ),
          ],
        ),
      ),
    ),
  );
}

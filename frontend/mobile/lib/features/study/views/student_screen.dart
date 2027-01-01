import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:url_launcher/url_launcher.dart';
import '../../../shared/load_model.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../auth/models/account.dart';
import '../../records/models/record.dart';
import '../../records/views/records_screen.dart';
import '../../reports/views/report_screen.dart';
import '../models/scope.dart';
import '../repositories/study_repository.dart';

class StudentBody extends StatelessWidget {
  const StudentBody(this.learner, {super.key});
  final Learner learner;
  @override
  Widget build(BuildContext context) {
    final repo = context.read<StudyRepository>();
    return ScreenScope(
      () => LoadModel((t) => repo.summary(learner, t))..load(),
      (summary) => RefreshIndicator(
        onRefresh: summary.load,
        child: ListView(
          physics: const AlwaysScrollableScrollPhysics(),
          padding: const EdgeInsets.all(18),
          children: [
            Intro(
              learner.name,
              learner.circle?.name ?? learner.note,
              icon: Icons.school_outlined,
            ),
            LoadBody(
              summary,
              (s) => Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Text(
                  'صفحات مختلفة · تسميع ${s.memorized}، مراجعة ${s.reviewed}\n${s.recitations} تسميع · ${s.revisions} مراجعة · ${s.tasks} واجب',
                ),
              ),
            ),
            for (final kind in RecordKind.values)
              if (kind != RecordKind.attendance || !learner.teacher)
                RowLink(
                  kind.label,
                  kind.icon,
                  tap: () => showScreen(
                    context,
                    RecordsScreen(learner, kind, onChanged: summary.load),
                  ),
                ),
            if (learner.mosque.isNotEmpty)
              RowLink(
                'تقرير الطالب',
                Icons.insights_outlined,
                tap: () => showScreen(
                  context,
                  ReportScreen(learner.mosque, learner: learner),
                ),
              ),
            if (learner.role != Role.student && learner.circle?.ended == null)
              RowLink(
                'التواصل عبر واتساب',
                Icons.chat_bubble_outline,
                tap: () => showScreen(
                  context,
                  Frame(
                    'التواصل',
                    ScreenScope(
                      () => LoadModel((t) => repo.contacts(learner, t))..load(),
                      (vm) => LoadBody(
                        vm,
                        (items) => items.isEmpty
                            ? const Center(
                                child: Text('لا يوجد رقم متاح للتواصل.'),
                              )
                            : ListView(
                                padding: const EdgeInsets.all(20),
                                children: [
                                  for (final contact in items)
                                    RowLink(
                                      switch (contact.role) {
                                        'Teacher' => 'المعلم',
                                        'Guardian' => 'ولي الأمر',
                                        _ => 'مدير الجامع',
                                      },
                                      Icons.open_in_new,
                                      note: contact.whatsapp == null
                                          ? 'الرقم يحتاج رمز البلد'
                                          : contact.number,
                                      tap: contact.whatsapp == null
                                          ? null
                                          : () async {
                                              try {
                                                if (await launchUrl(
                                                  contact.whatsapp!,
                                                  mode: LaunchMode
                                                      .externalApplication,
                                                )) {
                                                  return;
                                                }
                                              } catch (_) {}
                                              if (context.mounted) {
                                                notice(
                                                  context,
                                                  'تعذّر فتح رابط واتساب.',
                                                );
                                              }
                                            },
                                    ),
                                ],
                              ),
                      ),
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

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
import '../../../shared/widgets/tile_grid.dart';
import '../../../shared/theme/app_theme.dart';
import 'family_panel.dart';
import 'mosque_logo.dart';
import 'study_tile.dart';
import '../repositories/study_repository.dart';

class StudentBody extends StatelessWidget {
  const StudentBody(this.learner, {super.key, this.onRoster});
  final Learner learner;
  final VoidCallback? onRoster;
  @override
  Widget build(BuildContext context) {
    final repo = context.read<StudyRepository>();
    return ScreenScope(
      () => LoadModel((t) => repo.summary(learner, t))..load(),
      (summary) => learner.role == Role.guardian
          ? ScreenScope(
              () => LoadModel((t) => repo.family(learner, t))..load(),
              (family) => _content(
                context,
                repo,
                summary,
                family: LoadBody(
                  family,
                  (data) => FamilyPanel(
                    data,
                    onOpen: (item) =>
                        RecordsScreen.showDetails(context, learner, item),
                  ),
                ),
                refresh: () async {
                  await Future.wait([summary.load(), family.load()]);
                },
              ),
            )
          : learner.teacher
          ? ScreenScope(
              () => LoadModel<StudyRecord?>(
                (t) => repo.latestRecitation(learner, t),
              )..load(),
              (latest) => _content(context, repo, summary, latest: latest),
            )
          : _content(context, repo, summary),
    );
  }

  Widget _content(
    BuildContext context,
    StudyRepository repo,
    LoadModel<StudySummary> summary, {
    Widget? family,
    RefreshCallback? refresh,
    LoadModel<StudyRecord?>? latest,
  }) {
    Future<void> refreshRecitation() async {
      await Future.wait([summary.load(), if (latest != null) latest.load()]);
    }

    final totals = LoadBody(
      summary,
      (s) => Padding(
        padding: const EdgeInsets.only(bottom: 14),
        child: Text(
          'صفحات منجزة ${s.memorized}  ·  صفحات مراجعة ${s.reviewed}\nتسميع ${s.recitations}  ·  مراجعة ${s.revisions}  ·  واجبات ${s.tasks}',
          style: const TextStyle(fontSize: 14, height: 1.65, color: muted),
        ),
      ),
    );

    return RefreshIndicator(
      onRefresh: refresh ?? refreshRecitation,
      child: ListView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.all(18),
        children: [
          Intro(
            learner.name,
            learner.circle?.name ?? learner.note,
            trailing: MosqueLogo(
              learner.mosque,
              fallback: Icons.school_outlined,
            ),
          ),
          ?family,
          if (latest != null)
            ListenableBuilder(
              listenable: latest,
              builder: (context, _) {
                final last = latest.value;
                if (latest.busy || latest.error != null) {
                  return LoadBody(latest, (_) => const SizedBox.shrink());
                }
                return RowLink(
                  'آخر تسميع',
                  RecordKind.recitation.icon,
                  note: last == null
                      ? 'لا يوجد تسميع في التسجيل الحالي.'
                      : '${last.rating} · ${last.pageRangeLabel}\n${studyDateLabel(studyDay(last.date))}',
                  tap: last == null
                      ? null
                      : () async {
                          if (await RecordsScreen.showDetails(
                                    context,
                                    learner,
                                    last,
                                  ) ==
                                  true &&
                              context.mounted) {
                            await refreshRecitation();
                          }
                        },
                );
              },
            ),
          if (!learner.teacher) totals,
          TileGrid([
            for (final kind in RecordKind.values)
              if (kind != RecordKind.attendance || !learner.teacher)
                StudyTile(
                  kind.label,
                  kind.icon,
                  switch (kind) {
                    RecordKind.recitation => pine,
                    RecordKind.revision => const Color(0xff245b87),
                    RecordKind.homework => const Color(0xff945419),
                    RecordKind.exam => const Color(0xff68478a),
                    RecordKind.attendance => const Color(0xff17676b),
                  },
                  tap: () => showScreen(
                    context,
                    RecordsScreen(
                      learner,
                      kind,
                      onChanged: kind == RecordKind.recitation
                          ? refreshRecitation
                          : summary.load,
                      latestRecitation: latest == null
                          ? null
                          : () => latest.value,
                      onRoster: onRoster,
                    ),
                  ),
                ),
            if (learner.mosque.isNotEmpty)
              StudyTile(
                'تقرير الطالب',
                Icons.insights_outlined,
                const Color(0xff485971),
                tap: () => showScreen(
                  context,
                  ReportScreen(learner.mosque, learner: learner),
                ),
              ),
          ]),
          if (learner.teacher) ...[const SizedBox(height: 12), totals],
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
    );
  }
}

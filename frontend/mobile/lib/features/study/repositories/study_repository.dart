import 'dart:typed_data';
import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../../auth/models/account.dart';
import '../models/scope.dart';
import '../models/family_snapshot.dart';
import '../../records/models/record.dart';
import '../services/study_api.dart';

class StudyRepository {
  StudyRepository(this.api);
  final StudyApi api;
  Future<Uint8List> logo(String mosqueId, CancelToken ct) =>
      api.logo(mosqueId, ct);
  Future<PageData<Circle>> circles(
    bool history,
    int page,
    CancelToken ct,
  ) async => PageData.parse(await api.circles(history, page, ct), Circle.from);
  Future<PageData<Schedule>> schedules(int page, CancelToken ct) async =>
      PageData.parse(await api.schedules(page, ct), Schedule.from);
  Future<PageData<Learner>> children(int page, CancelToken ct) async =>
      PageData.parse(await api.children(page, ct), Learner.child);
  Future<PageData<Learner>> roster(
    Circle c,
    String search,
    int page,
    CancelToken ct,
  ) async => PageData.parse(
    await api.roster(c, search, page, ct),
    (j) => Learner.roster(j, c),
  );
  Future<Learner> own(CancelToken ct) async {
    final j = await api.profile(ct);
    final current = await api.ownCircle(ct);
    final group = current['enrollment'];
    return Learner(
      Role.student,
      j['id'],
      j['fullName'],
      j['mosqueId'] ?? '',
      note: group == null
          ? 'لا يوجد تسجيل حالي'
          : [
              group['mosqueName'],
              group['circleName'],
              current['teacherName'],
            ].whereType<String>().join(' · '),
    );
  }

  Future<StudySummary> summary(Learner l, CancelToken ct) async =>
      StudySummary.from(await api.summary(l, ct));
  Future<StudyRecord?> latestRecitation(Learner learner, CancelToken ct) async {
    final rows = await api.latest(
      learner,
      'recitations',
      ct,
      enrollmentId: learner.teacher ? learner.enrollment : null,
    );
    return rows.isEmpty
        ? null
        : StudyRecord(RecordKind.recitation, rows.first, learner);
  }

  Future<FamilySnapshot> family(Learner child, CancelToken ct) async {
    if (child.role != Role.guardian) throw StateError('Guardian only');
    final (recitation, tasks, absent, excused) = await (
      latestRecitation(child, ct),
      api.latest(child, 'homeworks', ct, limit: 2),
      api.latest(child, 'attendance', ct, status: 2),
      api.latest(child, 'attendance', ct, status: 3),
    ).wait;
    final absences = [...absent, ...excused]
      ..sort((a, b) => (b['date'] as String).compareTo(a['date']));
    return FamilySnapshot(
      recitation,
      [for (final task in tasks) StudyRecord(RecordKind.homework, task, child)],
      absences.isEmpty
          ? null
          : StudyRecord(RecordKind.attendance, absences.first, child),
    );
  }

  Future<List<Contact>> contacts(Learner l, CancelToken ct) async =>
      (await api.contacts(l, ct)).map((row) => Contact.from(row)).toList();
}

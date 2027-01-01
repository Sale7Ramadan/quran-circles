import 'package:dio/dio.dart';
import '../../../shared/load_model.dart';
import '../../auth/models/account.dart';
import '../models/scope.dart';
import '../services/study_api.dart';

class StudyRepository {
  StudyRepository(this.api);
  final StudyApi api;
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
  Future<List<Contact>> contacts(Learner l, CancelToken ct) async =>
      (await api.contacts(l, ct)).map((row) => Contact.from(row)).toList();
}

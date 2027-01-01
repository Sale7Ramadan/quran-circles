import 'dart:typed_data';
import 'package:dio/dio.dart';
import '../../../core/network/session_api.dart';
import '../models/scope.dart';

class StudyApi {
  StudyApi(this.api);
  final SessionApi api;
  Future<Uint8List> logo(String mosqueId, CancelToken token) async =>
      await api.get('mosques/$mosqueId/logo', token, bytes: true);
  Future<Json> circles(bool history, int page, CancelToken token) async =>
      await api.get(
        history ? 'teacher/circle-history' : 'teacher/circles',
        token,
        query: {'page': page},
      );
  Future<Json> schedules(int page, CancelToken token) async =>
      await api.get('teacher/schedules', token, query: {'page': page});
  Future<Json> roster(
    Circle c,
    String search,
    int page,
    CancelToken token,
  ) async => await api.get(
    'teacher/circles/${c.id}/students',
    token,
    query: {'page': page, if (search.isNotEmpty) 'search': search},
  );
  Future<Json> children(int page, CancelToken token) async =>
      await api.get('guardian/children', token, query: {'page': page});
  Future<Json> profile(CancelToken token) async =>
      await api.get('student/profile', token);
  Future<Json> ownCircle(CancelToken token) async =>
      await api.get('student/circle', token);
  Future<Json> summary(Learner l, CancelToken token) async =>
      await api.get('${l.path}/summary', token);
  Future<List<Json>> latest(
    Learner l,
    String resource,
    CancelToken token, {
    int limit = 1,
    int? status,
    String? enrollmentId,
  }) async {
    final response = await api.get(
      '${l.path}/$resource',
      token,
      query: {
        'page': 1,
        'pageSize': limit,
        'status': ?status,
        'enrollmentId': ?enrollmentId,
      },
    );
    return (response['items'] as List).cast<Json>();
  }

  Future<List> contacts(Learner l, CancelToken token) async =>
      await api.get('${l.scope}/contacts', token);
}

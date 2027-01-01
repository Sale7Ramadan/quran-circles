import 'package:dio/dio.dart';
import '../../../core/network/api_client.dart';
import '../../../shared/list_view_model.dart';
import '../models/session.dart';
import '../repositories/account_repository.dart';

class SessionsViewModel extends ListViewModel<Session> {
  SessionsViewModel(this._repository);
  final AccountRepository _repository;
  bool busy = false;
  @override
  Future<List<Session>> fetch(CancelToken token) => _repository.sessions(token);

  Future<void> revoke(String? id) async {
    if (busy || loading || disposed) return;
    busy = true;
    notifyListeners();
    try {
      await _repository.revoke(id);
      if (!disposed) await load();
    } catch (error) {
      message = explain(error);
    } finally {
      busy = false;
      if (!disposed) notifyListeners();
    }
  }
}

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import '../core/network/api_client.dart';

abstract class ListViewModel<T> extends ChangeNotifier {
  CancelToken? _request;
  List<T> items = [];
  bool loading = false;
  String? message;
  bool disposed = false;
  Future<List<T>> fetch(CancelToken token);

  Future<void> load() async {
    _request?.cancel();
    final request = _request = CancelToken();
    loading = true;
    message = null;
    notifyListeners();
    try {
      final rows = await fetch(request);
      if (!request.isCancelled) items = rows;
    } catch (error) {
      if (!request.isCancelled) message = explain(error);
    } finally {
      if (!request.isCancelled) {
        loading = false;
        notifyListeners();
      }
    }
  }

  @override
  void dispose() {
    disposed = true;
    _request?.cancel();
    super.dispose();
  }
}

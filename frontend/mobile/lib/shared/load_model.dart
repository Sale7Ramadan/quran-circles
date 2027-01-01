import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import '../core/network/api_client.dart';
import '../core/network/session_api.dart';

class PageData<T> {
  const PageData(this.items, this.page, this.pages, this.total);
  final List<T> items;
  final int page, pages, total;
  factory PageData.parse(Json data, T Function(Json) parse) => PageData(
    (data['items'] as List).cast<Json>().map(parse).toList(),
    data['page'],
    data['totalPages'],
    data['totalCount'],
  );
}

abstract class LoadModel<T> extends ChangeNotifier {
  LoadModel.custom();
  factory LoadModel(Future<T> Function(CancelToken) read) = _ReadModel<T>;
  Future<T> fetch(CancelToken cancel);
  T? value;
  String? error;
  bool busy = false, disposed = false;
  CancelToken? _request;
  Future<void> load() async {
    if (disposed) return;
    _request?.cancel();
    final task = _request = CancelToken();
    value = null;
    error = null;
    busy = true;
    notifyListeners();
    try {
      final result = await fetch(task);
      if (!task.isCancelled) value = result;
    } catch (e) {
      if (!task.isCancelled) error = explain(e);
    } finally {
      if (!task.isCancelled) {
        busy = false;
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

class _ReadModel<T> extends LoadModel<T> {
  _ReadModel(this.read) : super.custom();
  final Future<T> Function(CancelToken) read;
  @override
  Future<T> fetch(CancelToken cancel) => read(cancel);
}

abstract class PageModel<T> extends LoadModel<PageData<T>> {
  PageModel.custom() : super.custom();
  factory PageModel(Future<PageData<T>> Function(int, CancelToken) read) =
      _PageReadModel<T>;
  int page = 1;
  Future<void> move(int number) {
    page = number;
    return load();
  }
}

class _PageReadModel<T> extends PageModel<T> {
  _PageReadModel(this.read) : super.custom();
  final Future<PageData<T>> Function(int, CancelToken) read;
  @override
  Future<PageData<T>> fetch(CancelToken cancel) => read(page, cancel);
}

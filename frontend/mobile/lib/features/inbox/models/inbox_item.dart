import '../../../core/network/session_api.dart';

class InboxItem {
  InboxItem.from(Json json)
    : id = json['id'],
      title = json['title'],
      body = json['body'],
      created = json['createdAt'],
      read = json['readAt'] != null;
  final String id, title, body, created;
  final bool read;
  static String? pushId(Object? value) =>
      value is String &&
          RegExp(
            r'^[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}$',
          ).hasMatch(value)
      ? value
      : null;
}

class Session {
  const Session(
    this.id,
    this.platform,
    this.device,
    this.lastUsed,
    this.current,
  );
  final String id;
  final String platform;
  final String? device;
  final DateTime lastUsed;
  final bool current;

  factory Session.fromJson(Map<String, dynamic> json) => Session(
    json['id'] as String,
    json['platform'] as String,
    json['deviceName'] as String?,
    DateTime.parse(json['lastUsedAt'] as String).toLocal(),
    json['isCurrent'] as bool,
  );
}

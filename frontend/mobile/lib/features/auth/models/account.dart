enum Role {
  teacher('Teacher', 'معلّم'),
  student('Student', 'طالب'),
  guardian('Guardian', 'ولي أمر'),
  admin('SuperAdmin', 'مدير النظام'),
  manager('MosqueAdmin', 'مدير جامع');

  const Role(this.apiName, this.label);
  final String apiName;
  final String label;
  bool get isAdmin => this == admin || this == manager;
}

class Account {
  const Account(this.id, this.sessionId, this.name, this.role);
  final String id;
  final String sessionId;
  final String name;
  final Role role;
  factory Account.fromJson(Map<String, dynamic> json) => Account(
    json['userId'] as String,
    json['sessionId'] as String,
    json['userName'] as String,
    Role.values.singleWhere((e) => e.apiName == json['role']),
  );
}

class Tokens {
  const Tokens(this.access, this.refresh);
  final String access;
  final String refresh;
  factory Tokens.fromJson(Map<String, dynamic> json) {
    final access = json['accessToken'];
    final refresh = json['refreshToken'];
    if (access is! String ||
        access.isEmpty ||
        refresh is! String ||
        refresh.isEmpty) {
      throw const FormatException('Invalid native session response');
    }
    return Tokens(access, refresh);
  }
}

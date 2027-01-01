import 'package:flutter/foundation.dart';
import '../../../core/network/api_client.dart';
import '../../auth/viewmodels/auth_view_model.dart';
import '../repositories/account_repository.dart';

class PasswordViewModel extends ChangeNotifier {
  PasswordViewModel(this._repository, this._auth);
  final AccountRepository _repository;
  final AuthViewModel _auth;
  bool busy = false;
  bool _disposed = false;
  String? message;
  Future<void> change(
    String oldPassword,
    String newPassword,
    String confirmation,
  ) async {
    if (busy) return;
    if (newPassword != confirmation) {
      message = 'كلمتا المرور غير متطابقتين.';
      notifyListeners();
      return;
    }
    message = null;
    busy = true;
    notifyListeners();
    try {
      await _repository.password(oldPassword, newPassword);
      await _auth.logout(passwordChanged: true);
    } catch (error) {
      message = explain(error);
    } finally {
      busy = false;
      if (!_disposed) notifyListeners();
    }
  }

  @override
  void dispose() {
    _disposed = true;
    super.dispose();
  }
}

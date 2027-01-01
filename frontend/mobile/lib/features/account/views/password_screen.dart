import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../shared/widgets/common.dart';
import '../viewmodels/password_view_model.dart';

class PasswordScreen extends StatefulWidget {
  const PasswordScreen({super.key});
  @override
  State<PasswordScreen> createState() => _PasswordScreenState();
}

class _PasswordScreenState extends State<PasswordScreen> {
  final _old = TextEditingController();
  final _new = TextEditingController();
  final _repeat = TextEditingController();
  final _form = GlobalKey<FormState>();
  @override
  void dispose() {
    _old.dispose();
    _new.dispose();
    _repeat.dispose();
    super.dispose();
  }

  void _submit() {
    if (!_form.currentState!.validate()) return;
    FocusScope.of(context).unfocus();
    context.read<PasswordViewModel>().change(
      _old.text,
      _new.text,
      _repeat.text,
    );
  }

  @override
  Widget build(BuildContext context) {
    final vm = context.watch<PasswordViewModel>();
    return PopScope(
      canPop: !vm.busy,
      child: Scaffold(
        appBar: AppBar(title: const Text('تغيير كلمة المرور')),
        body: SafeArea(
          child: Center(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 480),
              child: Form(
                key: _form,
                child: ListView(
                  padding: const EdgeInsets.all(24),
                  children: [
                    const Text(
                      'بعد الحفظ، سجّل الدخول من جديد على جميع أجهزتك.',
                    ),
                    const SizedBox(height: 24),
                    PasswordField(
                      controller: _old,
                      label: 'كلمة المرور الحالية',
                    ),
                    const SizedBox(height: 20),
                    PasswordField(
                      controller: _new,
                      label: 'كلمة المرور الجديدة',
                      newPassword: true,
                    ),
                    const SizedBox(height: 20),
                    PasswordField(
                      controller: _repeat,
                      label: 'تأكيد كلمة المرور',
                      newPassword: true,
                      onSubmit: _submit,
                    ),
                    if (vm.message != null) FeedbackText(vm.message!),
                    const SizedBox(height: 24),
                    PrimaryAction(
                      'حفظ كلمة المرور',
                      onPressed: _submit,
                      busy: vm.busy,
                    ),
                  ],
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

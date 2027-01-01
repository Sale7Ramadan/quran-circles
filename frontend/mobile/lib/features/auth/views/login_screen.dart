import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/common.dart';
import '../viewmodels/auth_view_model.dart';
import 'widgets/book_mark.dart';

class LoginScreen extends StatefulWidget {
  const LoginScreen({super.key});
  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final _form = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _password = TextEditingController();

  @override
  void dispose() {
    _name.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) return;
    FocusScope.of(context).unfocus();
    await context.read<AuthViewModel>().login(_name.text, _password.text);
    if (mounted) _password.clear();
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthViewModel>();
    final offline = auth.phase == Phase.offline;
    return Scaffold(
      body: SafeArea(
        child: LayoutBuilder(
          builder: (context, box) => SingleChildScrollView(
            child: ConstrainedBox(
              constraints: BoxConstraints(minHeight: box.maxHeight),
              child: Center(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 480),
                  child: Padding(
                    padding: EdgeInsets.symmetric(
                      horizontal: 26,
                      vertical: box.maxHeight < 640 ? 14 : 28,
                    ),
                    child: Form(
                      key: _form,
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          SizedBox(
                            height: box.maxHeight < 640 ? 80 : 128,
                            child: const FittedBox(child: BookMark()),
                          ),
                          const SizedBox(height: 16),
                          const Text(
                            'حلقات القرآن',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              fontSize: 32,
                              fontWeight: FontWeight.w600,
                              color: pine,
                            ),
                          ),
                          const SizedBox(height: 6),
                          Text(
                            offline
                                ? (auth.cleanupRequired
                                      ? 'تعذّر تسجيل الخروج'
                                      : 'ما قدر التطبيق يفتح حسابك')
                                : 'سجّل الدخول لمتابعة حلقتك',
                            textAlign: TextAlign.center,
                            style: const TextStyle(fontSize: 16, color: muted),
                          ),
                          SizedBox(height: box.maxHeight < 640 ? 18 : 32),
                          if (!offline) ...[
                            TextFormField(
                              controller: _name,
                              enabled: !auth.busy,
                              autocorrect: false,
                              textInputAction: TextInputAction.next,
                              autofillHints: const [AutofillHints.username],
                              validator: (value) =>
                                  value == null || value.trim().isEmpty
                                  ? 'أدخل اسم المستخدم'
                                  : value.trim().length > 50
                                  ? 'اسم المستخدم طويل جداً'
                                  : null,
                              decoration: const InputDecoration(
                                labelText: 'اسم المستخدم',
                                prefixIcon: Icon(Icons.person_outline_rounded),
                              ),
                            ),
                            const SizedBox(height: 18),
                            PasswordField(
                              controller: _password,
                              label: 'كلمة المرور',
                              onSubmit: _submit,
                            ),
                          ],
                          if (auth.message != null) FeedbackText(auth.message!),
                          const SizedBox(height: 22),
                          PrimaryAction(
                            auth.remaining > 0
                                ? 'انتظر ${auth.remaining} ثانية'
                                : offline
                                ? 'إعادة المحاولة'
                                : 'تسجيل الدخول',
                            busy: auth.busy,
                            onPressed: auth.remaining > 0
                                ? null
                                : offline
                                ? auth.restore
                                : _submit,
                          ),
                          if (offline && !auth.cleanupRequired)
                            TextButton(
                              onPressed: () => auth.logout(),
                              child: const Text('تسجيل الخروج من هالجهاز'),
                            ),
                          const SizedBox(height: 20),
                          const Row(
                            children: [
                              Expanded(child: Divider()),
                              Padding(
                                padding: EdgeInsets.symmetric(horizontal: 16),
                                child: Text(
                                  'أو',
                                  style: TextStyle(color: muted),
                                ),
                              ),
                              Expanded(child: Divider()),
                            ],
                          ),
                          const SizedBox(height: 10),
                          TextButton.icon(
                            onPressed: auth.busy
                                ? null
                                : () => context.push('/library'),
                            icon: const Icon(Icons.menu_book_outlined),
                            label: const Text(
                              'تصفّح المكتبة كزائر',
                              style: TextStyle(
                                fontSize: 16,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

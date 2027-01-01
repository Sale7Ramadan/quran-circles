import 'package:flutter/material.dart';
import '../theme/app_theme.dart';

class PrimaryAction extends StatelessWidget {
  const PrimaryAction(
    this.title, {
    super.key,
    required this.onPressed,
    this.busy = false,
  });
  final String title;
  final VoidCallback? onPressed;
  final bool busy;
  @override
  Widget build(BuildContext context) => SizedBox(
    width: double.infinity,
    child: FilledButton(
      onPressed: busy ? null : onPressed,
      child: busy
          ? const SizedBox.square(
              dimension: 22,
              child: CircularProgressIndicator(
                strokeWidth: 2,
                semanticsLabel: 'جارٍ التنفيذ',
              ),
            )
          : Text(title, textAlign: TextAlign.center),
    ),
  );
}

class PasswordField extends StatefulWidget {
  const PasswordField({
    super.key,
    required this.controller,
    required this.label,
    this.onSubmit,
    this.newPassword = false,
    this.validate,
  });
  final TextEditingController controller;
  final String label;
  final VoidCallback? onSubmit;
  final bool newPassword;
  final String? Function(String)? validate;
  @override
  State<PasswordField> createState() => _PasswordFieldState();
}

class _PasswordFieldState extends State<PasswordField> {
  bool _hidden = true;
  @override
  Widget build(BuildContext context) => TextFormField(
    controller: widget.controller,
    obscureText: _hidden,
    autocorrect: false,
    enableSuggestions: false,
    textDirection: TextDirection.ltr,
    textAlign: TextAlign.right,
    autofillHints: [
      widget.newPassword ? AutofillHints.newPassword : AutofillHints.password,
    ],
    textInputAction: widget.onSubmit == null
        ? TextInputAction.next
        : TextInputAction.done,
    onFieldSubmitted: (_) => widget.onSubmit?.call(),
    validator: (v) => v == null || v.isEmpty
        ? 'أدخل كلمة المرور'
        : v.length > 256
        ? 'كلمة المرور طويلة جداً'
        : widget.validate?.call(v),
    decoration: InputDecoration(
      labelText: widget.label,
      prefixIcon: const Icon(Icons.lock_outline_rounded),
      suffixIcon: IconButton(
        tooltip: _hidden ? 'إظهار كلمة المرور' : 'إخفاء كلمة المرور',
        icon: Icon(
          _hidden ? Icons.visibility_outlined : Icons.visibility_off_outlined,
        ),
        onPressed: () => setState(() => _hidden = !_hidden),
      ),
    ),
  );
}

class FeedbackText extends StatelessWidget {
  const FeedbackText(this.message, {super.key});
  final String message;
  @override
  Widget build(BuildContext context) => Semantics(
    liveRegion: true,
    child: Padding(
      padding: const EdgeInsets.symmetric(vertical: 10),
      child: Text(
        message,
        style: const TextStyle(color: ink, fontWeight: FontWeight.w600),
      ),
    ),
  );
}

class MessagePanel extends StatelessWidget {
  const MessagePanel(
    this.message, {
    super.key,
    this.retry,
    this.icon = Icons.info_outline,
  });
  final String message;
  final VoidCallback? retry;
  final IconData icon;
  @override
  Widget build(BuildContext context) => Center(
    child: SingleChildScrollView(
      padding: const EdgeInsets.all(24),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 40, color: pine),
          const SizedBox(height: 16),
          FeedbackText(message),
          if (retry != null)
            OutlinedButton(
              onPressed: retry,
              child: const Text('إعادة المحاولة'),
            ),
        ],
      ),
    ),
  );
}

Future<bool> confirm(BuildContext context, String title, String text) async =>
    await showDialog<bool>(
      context: context,
      builder: (dialog) => AlertDialog(
        title: Text(title),
        content: Text(text),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialog, false),
            child: const Text('إلغاء'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(dialog, true),
            child: const Text('تأكيد'),
          ),
        ],
      ),
    ) ??
    false;

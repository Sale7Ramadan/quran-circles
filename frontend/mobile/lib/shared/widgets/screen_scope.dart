import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

/// The route owns its model. Popping it also cancels outstanding reads.
class ScreenScope<T extends ChangeNotifier> extends StatelessWidget {
  const ScreenScope(this.create, this.builder, {super.key});
  final T Function() create;
  final Widget Function(T) builder;
  @override
  Widget build(BuildContext context) => ChangeNotifierProvider<T>(
    create: (_) => create(),
    child: Builder(builder: (c) => builder(c.read<T>())),
  );
}

Future<T?> showScreen<T>(BuildContext context, Widget child) =>
    Navigator.of(context).push<T>(MaterialPageRoute(builder: (_) => child));

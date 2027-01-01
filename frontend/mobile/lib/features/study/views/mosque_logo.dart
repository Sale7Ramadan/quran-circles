import 'dart:async';

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../shared/load_model.dart';
import '../../auth/viewmodels/auth_view_model.dart';
import '../repositories/study_repository.dart';

String? singleMosqueId(Iterable<String>? mosqueIds) {
  final ids = mosqueIds?.where((id) => id.isNotEmpty).toSet();
  return ids?.length == 1 ? ids!.single : null;
}

class MosqueLogo extends StatelessWidget {
  const MosqueLogo(this.mosqueId, {super.key, required this.fallback});

  final String? mosqueId;
  final IconData fallback;

  @override
  Widget build(BuildContext context) {
    final session = context.select<AuthViewModel, String?>(
      (auth) => auth.account?.sessionId,
    );
    final placeholder = Icon(
      fallback,
      color: const Color(0xffe8c98c),
      size: 36,
    );
    final id = mosqueId;
    if (session == null || id == null || id.isEmpty) return placeholder;
    return _LogoImage(
      key: ValueKey((session, id)),
      mosqueId: id,
      placeholder: placeholder,
    );
  }
}

class _LogoImage extends StatefulWidget {
  const _LogoImage({
    super.key,
    required this.mosqueId,
    required this.placeholder,
  });

  final String mosqueId;
  final Widget placeholder;

  @override
  State<_LogoImage> createState() => _LogoImageState();
}

class _LogoImageState extends State<_LogoImage> {
  late final LoadModel<MemoryImage> model;

  @override
  void initState() {
    super.initState();
    final repo = context.read<StudyRepository>();
    model = LoadModel((token) async {
      final bytes = await repo.logo(widget.mosqueId, token);
      return MemoryImage(bytes);
    })..load();
  }

  @override
  void dispose() {
    final image = model.value;
    model.dispose();
    if (image != null) unawaited(image.evict());
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: model,
    builder: (_, _) {
      final image = model.value;
      if (image == null) return widget.placeholder;
      return ClipRRect(
        borderRadius: BorderRadius.circular(10),
        child: Image(
          image: image,
          width: 52,
          height: 52,
          fit: BoxFit.contain,
          semanticLabel: 'شعار الجامع',
          errorBuilder: (_, _, _) => widget.placeholder,
        ),
      );
    },
  );
}

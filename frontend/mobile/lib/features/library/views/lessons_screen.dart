import 'dart:typed_data';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../../../shared/load_model.dart';
import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../models/category.dart';
import '../models/lesson.dart';
import '../repositories/library_repository.dart';
import '../viewmodels/lessons_model.dart';
import '../viewmodels/audio_model.dart';

class LessonsScreen extends StatelessWidget {
  const LessonsScreen({super.key, this.category});
  final LibraryCategory? category;
  @override
  Widget build(BuildContext context) => Frame(
    category?.name ?? 'كل الدروس',
    ScreenScope(
      () =>
          LessonsModel(context.read<LibraryRepository>(), category?.id)..load(),
      (vm) => Column(
        children: [
          Padding(
            padding: const EdgeInsets.all(16),
            child: TextField(
              onChanged: vm.search,
              decoration: const InputDecoration(
                labelText: 'البحث في الدروس',
                prefixIcon: Icon(Icons.search),
              ),
            ),
          ),
          Expanded(
            child: LoadBody(
              vm,
              (page) => RefreshIndicator(
                onRefresh: vm.load,
                child: ListView.builder(
                  padding: const EdgeInsets.symmetric(horizontal: 18),
                  physics: const AlwaysScrollableScrollPhysics(),
                  itemCount: page.items.length + 1,
                  itemBuilder: (context, i) {
                    if (i == page.items.length) {
                      return page.items.isEmpty
                          ? const FeedbackText('لم نجد دروساً منشورة.')
                          : Pager(page.page, page.pages, vm.move);
                    }
                    final lesson = page.items[i];
                    return RowLink(
                      lesson.title,
                      Icons.menu_book,
                      note: lesson.description,
                      leading: lesson.cover
                          ? SizedBox.square(
                              dimension: 52,
                              child: PublicImage(
                                'contents/${lesson.id}/cover',
                                thumbnail: true,
                              ),
                            )
                          : null,
                      tap: () => showScreen(context, _LessonScreen(lesson.id)),
                    );
                  },
                ),
              ),
            ),
          ),
        ],
      ),
    ),
  );
}

class PublicImage extends StatelessWidget {
  PublicImage(this.resource, {this.thumbnail = false})
    : super(key: ValueKey(resource));
  final String resource;
  final bool thumbnail;
  @override
  Widget build(BuildContext context) => ScreenScope(
    () => LoadModel<Uint8List>(
      (t) => context.read<LibraryRepository>().image(resource, t),
    )..load(),
    (vm) => ListenableBuilder(
      listenable: vm,
      builder: (_, _) => vm.busy
          ? const Center(child: LinearProgressIndicator())
          : vm.value == null
          ? IconButton(
              tooltip: 'إعادة تحميل الصورة',
              onPressed: vm.load,
              icon: const Icon(Icons.broken_image_outlined),
            )
          : _loadedImage(context, vm.value!),
    ),
  );

  Widget _loadedImage(BuildContext context, Uint8List bytes) {
    final image = ClipRRect(
      borderRadius: BorderRadius.circular(10),
      child: Image.memory(
        bytes,
        cacheWidth: thumbnail ? 144 : 1280,
        fit: thumbnail ? BoxFit.cover : BoxFit.contain,
        semanticLabel: thumbnail ? 'غلاف' : 'صورة الدرس',
        errorBuilder: (_, _, _) => const Icon(Icons.broken_image_outlined),
      ),
    );
    if (thumbnail) return image;

    return Tooltip(
      message: 'تكبير الصورة',
      child: InkWell(
        onTap: () => showDialog<void>(
          context: context,
          builder: (_) => Dialog.fullscreen(
            child: Scaffold(
              appBar: AppBar(
                leading: const CloseButton(),
                title: const Text('صورة الدرس'),
              ),
              body: SafeArea(
                child: InteractiveViewer(
                  maxScale: 5,
                  child: Center(child: Image.memory(bytes)),
                ),
              ),
            ),
          ),
        ),
        child: ConstrainedBox(
          constraints: const BoxConstraints(minHeight: 48),
          child: image,
        ),
      ),
    );
  }
}

class _LessonScreen extends StatefulWidget {
  const _LessonScreen(this.id);
  final String id;
  @override
  State<_LessonScreen> createState() => _LessonState();
}

class _LessonState extends State<_LessonScreen> {
  final audio = AudioModel();
  late final AppLifecycleListener lifecycle;
  @override
  void initState() {
    super.initState();
    lifecycle = AppLifecycleListener(onInactive: audio.pause);
  }

  @override
  void dispose() {
    lifecycle.dispose();
    audio.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Frame(
    'قراءة الدرس',
    ScreenScope(
      () =>
          LoadModel((t) => context.read<LibraryRepository>().read(widget.id, t))
            ..load(),
      (vm) => LoadBody(
        vm,
        (lesson) => ListView(
          padding: const EdgeInsets.all(18),
          children: [
            Intro(lesson.title, lesson.description ?? ''),
            if (lesson.cover) PublicImage('contents/${lesson.id}/cover'),
            if (lesson.sections.isEmpty)
              const FeedbackText('لا توجد أقسام متاحة حالياً.'),
            // Keep each file as a separate lazy list child, even for a single long section.
            for (final part in lesson.sections) ...[
              const SizedBox(height: 20),
              if (part.title != null)
                Text(
                  part.title!,
                  style: Theme.of(context).textTheme.titleLarge,
                ),
              if (part.body != null)
                SelectableText(
                  part.body!,
                  style: const TextStyle(fontSize: 19, height: 1.95),
                ),
              for (final file in part.files)
                Padding(
                  key: ValueKey(file.id),
                  padding: const EdgeInsets.symmetric(vertical: 10),
                  child: switch (file.type) {
                    LessonFileType.image => PublicImage(
                      'attachments/${file.id}/file',
                    ),
                    LessonFileType.audio => _Audio(file, audio),
                    LessonFileType.unsupported => const Text('مرفق غير مدعوم'),
                  },
                ),
              const Divider(),
            ],
          ],
        ),
      ),
    ),
  );
}

class _Audio extends StatelessWidget {
  const _Audio(this.file, this.audio);
  final LessonFile file;
  final AudioModel audio;
  String time(Duration value) =>
      '${value.inMinutes}:${(value.inSeconds % 60).toString().padLeft(2, "0")}';
  @override
  Widget build(BuildContext context) => ListenableBuilder(
    listenable: audio,
    builder: (_, _) {
      final active = audio.current == file.id;
      final max = audio.duration.inMilliseconds.toDouble();
      return Column(
        children: [
          OutlinedButton.icon(
            onPressed: active && audio.loading
                ? null
                : () => audio.toggle(
                    file.id,
                    context.read<LibraryRepository>().audio(file.id),
                  ),
            icon: Icon(
              active && audio.playing ? Icons.pause : Icons.play_arrow,
            ),
            label: Text(
              active && audio.playing ? 'إيقاف مؤقت' : 'تشغيل المقطع',
            ),
          ),
          if (active && audio.loading) const LinearProgressIndicator(),
          if (active && audio.error != null) FeedbackText(audio.error!),
          if (active && max > 0)
            StreamBuilder(
              stream: audio.position,
              builder: (context, snap) {
                final at = snap.data ?? Duration.zero;
                return Directionality(
                  textDirection: TextDirection.ltr,
                  child: Row(
                    children: [
                      Text(time(at)),
                      Expanded(
                        child: Slider(
                          value: at.inMilliseconds.toDouble().clamp(0, max),
                          max: max,
                          onChanged: audio.seek,
                        ),
                      ),
                      Text(time(audio.duration)),
                    ],
                  ),
                );
              },
            ),
        ],
      );
    },
  );
}

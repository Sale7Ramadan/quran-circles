import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:quran_circles/features/library/models/lesson.dart';

void main() {
  test('published sections read the API attachment names', () {
    final payload =
        jsonDecode('''
      {
        "title": "لاحظ النقاط",
        "body": "انظر إلى الحروف",
        "attachments": [
          {"id": "image-id", "fileType": "image"},
          {"id": "audio-id", "fileType": "audio"},
          {"id": "legacy-image", "fileType": 1},
          {"id": "legacy-audio", "fileType": 2},
          {"id": "other-file", "fileType": "video"}
        ]
      }
    ''')
            as Map<String, dynamic>;
    final section = Section.from(payload);

    expect(section.title, 'لاحظ النقاط');
    expect(section.body, 'انظر إلى الحروف');
    expect(section.files.map((file) => file.type), [
      LessonFileType.image,
      LessonFileType.audio,
      LessonFileType.image,
      LessonFileType.audio,
      LessonFileType.unsupported,
    ]);
  });
}

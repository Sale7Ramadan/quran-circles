import '../../../core/network/session_api.dart';

class Lesson {
  Lesson.from(Json row, [this.sections = const []])
    : id = row['id'],
      title = row['title'],
      description = row['description'],
      cover = row['hasCover'] == true;
  final String id, title;
  final String? description;
  final bool cover;
  final List<Section> sections;
}

class Section {
  Section.from(Json row)
    : title = row['title'],
      body = row['body'],
      files = (row['attachments'] as List)
          .cast<Json>()
          .map(LessonFile.from)
          .toList();
  final String? title, body;
  final List<LessonFile> files;
}

class LessonFile {
  LessonFile.from(Json row) : id = row['id'], type = row['fileType'];
  final String id;
  final int type;
}

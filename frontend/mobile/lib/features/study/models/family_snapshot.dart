import '../../records/models/record.dart';

class FamilySnapshot {
  const FamilySnapshot(this.recitation, this.homework, this.absence);
  final StudyRecord? recitation, absence;
  final List<StudyRecord> homework;
}

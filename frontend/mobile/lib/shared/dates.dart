String day(DateTime d) => d.toIso8601String().substring(0, 10);
DateTime damascusToday() {
  final now = DateTime.now().toUtc().add(const Duration(hours: 3));
  return DateTime(now.year, now.month, now.day);
}

// Educational records use the same Damascus calendar as attendance.
DateTime studyDay(String iso) {
  final d = DateTime.parse(iso).toUtc().add(const Duration(hours: 3));
  return DateTime(d.year, d.month, d.day);
}

String readableDay(String iso) {
  final d = DateTime.parse(iso);
  const months = [
    'كانون الثاني',
    'شباط',
    'آذار',
    'نيسان',
    'أيار',
    'حزيران',
    'تموز',
    'آب',
    'أيلول',
    'تشرين الأول',
    'تشرين الثاني',
    'كانون الأول',
  ];
  return '${d.day} ${months[d.month - 1]} ${d.year}';
}

String studyDateLabel(DateTime date) {
  final today = damascusToday();
  final prefix = date == today
      ? 'اليوم'
      : date == DateTime(today.year, today.month, today.day - 1)
      ? 'أمس'
      : '';
  return [if (prefix.isNotEmpty) prefix, readableDay(day(date))].join(' · ');
}

// A past date represents the end of that local day, including late enrolments.
String studyInstant(DateTime date) =>
    (date == damascusToday()
            ? DateTime.now().toUtc()
            : DateTime.utc(
                date.year,
                date.month,
                date.day,
                20,
                59,
                59,
                999,
                999,
              ))
        .toIso8601String();

String dateLabel(String? text) {
  if (text == null) return 'غير محدد';
  if (text.length == 10) return text;
  final value = DateTime.tryParse(text)?.toLocal();
  if (value == null) return text;
  final hour = value.hour % 12 == 0 ? 12 : value.hour % 12;
  final minute = value.minute.toString().padLeft(2, '0');
  final period = value.hour < 12 ? 'صباحاً' : 'مساءً';
  return '${readableDay(day(value))} · $hour:$minute $period';
}

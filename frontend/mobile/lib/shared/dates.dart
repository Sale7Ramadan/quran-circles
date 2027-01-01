String day(DateTime d) => d.toIso8601String().substring(0, 10);
DateTime damascusToday() {
  final now = DateTime.now().toUtc().add(const Duration(hours: 3));
  return DateTime(now.year, now.month, now.day);
}

String dateLabel(String? text) {
  if (text == null) return 'غير محدد';
  if (text.length == 10) return text;
  final value = DateTime.tryParse(text)?.toLocal();
  return value == null
      ? text
      : '${day(value)} · ${value.toString().substring(11, 16)}';
}

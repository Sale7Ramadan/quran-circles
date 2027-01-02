import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../models/daily_prayer_times.dart';
import '../repositories/prayer_times_repository.dart';
import '../services/prayer_location.dart';
import '../viewmodels/prayer_times_model.dart';

class PrayerTimesButton extends StatelessWidget {
  const PrayerTimesButton({super.key});

  @override
  Widget build(BuildContext context) => SizedBox(
    width: double.infinity,
    child: FilledButton.icon(
      onPressed: () => showScreen(context, const PrayerTimesScreen()),
      icon: const Icon(Icons.schedule_outlined),
      label: const Text('مواقيت الصلاة'),
    ),
  );
}

class PrayerTimesScreen extends StatelessWidget {
  const PrayerTimesScreen({super.key});

  @override
  Widget build(BuildContext context) => Frame(
    'مواقيت الصلاة',
    ScreenScope(
      () => PrayerTimesModel(
        context.read<PrayerTimesRepository>(),
        const PrayerLocation(),
      )..load(),
      (vm) => Column(
        children: [
          ListenableBuilder(
            listenable: vm,
            builder: (context, _) => Padding(
              padding: const EdgeInsets.fromLTRB(18, 8, 18, 0),
              child: Column(
                children: [
                  DropdownButtonFormField<String>(
                    key: ValueKey(vm.governorate),
                    initialValue: vm.governorate,
                    isExpanded: true,
                    decoration: const InputDecoration(labelText: 'المحافظة'),
                    hint: const Text('اختر محافظة'),
                    items: [
                      for (final entry in prayerGovernorates.entries)
                        DropdownMenuItem(
                          value: entry.key,
                          child: Text(entry.value),
                        ),
                    ],
                    onChanged: vm.busy
                        ? null
                        : (code) {
                            if (code != null) vm.select(code);
                          },
                  ),
                  Align(
                    alignment: AlignmentDirectional.centerStart,
                    child: TextButton.icon(
                      onPressed: vm.busy ? null : () => vm.select(null),
                      icon: const Icon(Icons.my_location_outlined),
                      label: const Text('تحديد موقعي'),
                    ),
                  ),
                  if (vm.locationUnavailable)
                    const FeedbackText(
                      'ما قدرنا نحدّد موقعك. فيك تختار المحافظة.',
                    ),
                ],
              ),
            ),
          ),
          Expanded(child: LoadBody(vm, (day) => _TodaySchedule(day))),
        ],
      ),
    ),
  );
}

class _TodaySchedule extends StatelessWidget {
  const _TodaySchedule(this.day);
  final DailyPrayerTimes day;

  @override
  Widget build(BuildContext context) {
    final locale = MaterialLocalizations.of(context);
    final times = <(String, PrayerMoment)>[
      ('الفجر', day.fajr),
      ('الشروق', day.sunrise),
      ('الظهر', day.dhuhr),
      ('العصر', day.asr),
      ('المغرب', day.maghrib),
      ('العشاء', day.isha),
    ];

    return ListView(
      padding: const EdgeInsets.all(18),
      children: [
        Intro(day.city, locale.formatFullDate(day.date)),
        for (final (label, time) in times)
          ListTile(
            title: Text(label),
            trailing: Text(
              locale.formatTimeOfDay(
                TimeOfDay(hour: time.hour, minute: time.minute),
              ),
              style: Theme.of(context).textTheme.titleMedium,
            ),
          ),
        const SizedBox(height: 12),
      ],
    );
  }
}

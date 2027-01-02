import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:provider/provider.dart';
import '../../../shared/load_model.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../auth/models/account.dart';
import '../../auth/viewmodels/auth_view_model.dart';
import '../../attendance/views/attendance_screen.dart';
import '../../inbox/views/inbox_screen.dart';
import '../../prayer_times/views/prayer_times_screen.dart';
import '../../reports/views/report_screen.dart';
import '../../teacher_attendance/views/teacher_attendance_screen.dart';
import '../models/scope.dart';
import '../repositories/study_repository.dart';
import '../viewmodels/roster_model.dart';
import 'student_screen.dart';
import 'mosque_logo.dart';

class StudyHome extends StatelessWidget {
  const StudyHome({super.key});
  @override
  Widget build(BuildContext context) {
    final account = context.select<AuthViewModel, Account?>((a) => a.account);
    if (account == null || account.role.isAdmin) return const SizedBox.shrink();
    final repo = context.read<StudyRepository>();
    final teacher = account.role == Role.teacher;
    final family = account.role == Role.guardian;
    final title = teacher
        ? 'حلقاتي'
        : family
        ? 'أبنائي'
        : 'سجلّي';
    return Frame(
      title,
      Column(
        children: [
          const Padding(
            padding: EdgeInsets.fromLTRB(16, 8, 16, 4),
            child: PrayerTimesButton(),
          ),
          Expanded(
            child: switch (account.role) {
              Role.teacher => const _Circles(),
              Role.guardian => ScreenScope(
                () => PageModel(repo.children)..load(),
                (vm) => PagedBody(
                  vm,
                  'لا يوجد أبناء مرتبطون بحسابك.',
                  (l) => _StudentLink(l),
                  header: ListenableBuilder(
                    listenable: vm,
                    builder: (_, _) => Intro(
                      'متابعة الأبناء',
                      'اختر اسماً لمراجعة سجله وحضوره',
                      trailing: MosqueLogo(
                        singleMosqueId(
                          vm.value?.items.map((child) => child.mosque),
                        ),
                        fallback: Icons.family_restroom_outlined,
                      ),
                    ),
                  ),
                ),
              ),
              Role.student => ScreenScope(
                () => LoadModel(repo.own)..load(),
                (vm) => LoadBody(vm, (l) => StudentBody(l)),
              ),
              _ => const SizedBox.shrink(),
            },
          ),
        ],
      ),
      actions: [
        if (family) const InboxButton(),
        if (teacher)
          IconButton(
            tooltip: 'التعيينات السابقة',
            icon: const Icon(Icons.history),
            onPressed: () => showScreen(
              context,
              const Frame('التعيينات السابقة', _Circles(history: true)),
            ),
          ),
        if (teacher)
          IconButton(
            tooltip: 'مواعيدي',
            onPressed: () => showScreen(context, const _Schedules()),
            icon: const Icon(Icons.calendar_month_outlined),
          ),
      ],
      bottom: NavigationBar(
        selectedIndex: 0,
        backgroundColor: paper,
        indicatorColor: const Color(0xffdcece2),
        onDestinationSelected: (i) {
          if (i == 1) context.push('/library');
          if (i == 2) context.push('/account');
        },
        destinations: [
          NavigationDestination(
            icon: Icon(
              teacher
                  ? Icons.groups_outlined
                  : family
                  ? Icons.family_restroom
                  : Icons.school_outlined,
            ),
            label: title,
          ),
          const NavigationDestination(
            icon: Icon(Icons.menu_book_outlined),
            label: 'المكتبة',
          ),
          const NavigationDestination(
            icon: Icon(Icons.person_outline),
            label: 'حسابي',
          ),
        ],
      ),
    );
  }
}

class _Circles extends StatelessWidget {
  const _Circles({this.history = false});
  final bool history;
  @override
  Widget build(BuildContext context) {
    final repo = context.read<StudyRepository>();
    return ScreenScope(
      () => PageModel<Circle>((p, t) => repo.circles(history, p, t))..load(),
      (vm) => PagedBody(
        vm,
        history ? 'لا توجد تعيينات سابقة.' : 'لا توجد حلقات مسندة إليك الآن.',
        (c) => RowLink(
          c.name,
          Icons.groups_outlined,
          note:
              '${c.place} · ${c.ended != null
                  ? "انتهت في ${dateLabel(c.ended)}"
                  : c.active
                  ? "فعّالة"
                  : "متوقفة"}',
          tap: () => showScreen(
            context,
            c.ended == null ? _Roster(c) : ReportScreen(c.mosque, circle: c),
          ),
        ),
        header: history
            ? null
            : ListenableBuilder(
                listenable: vm,
                builder: (_, _) => Intro(
                  'حلقات التعليم',
                  'اختر حلقة للحضور أو متابعة طلابها',
                  trailing: MosqueLogo(
                    singleMosqueId(
                      vm.value?.items.map((circle) => circle.mosque),
                    ),
                    fallback: Icons.auto_stories_outlined,
                  ),
                ),
              ),
      ),
    );
  }
}

class _Schedules extends StatelessWidget {
  const _Schedules();
  static const days = [
    'السبت',
    'الأحد',
    'الاثنين',
    'الثلاثاء',
    'الأربعاء',
    'الخميس',
    'الجمعة',
  ];
  @override
  Widget build(BuildContext context) => Frame(
    'مواعيدي',
    ScreenScope(
      () => PageModel(context.read<StudyRepository>().schedules)..load(),
      (vm) => PagedBody(
        vm,
        'لا توجد مواعيد حالية.',
        (s) => RowLink(
          s.circle,
          Icons.schedule,
          note:
              '${s.place} · ${days[s.weekday]}\n${s.start} – ${s.end} بتوقيت دمشق',
        ),
      ),
    ),
  );
}

class _Roster extends StatelessWidget {
  const _Roster(this.circle);
  final Circle circle;
  @override
  Widget build(BuildContext context) => Frame(
    circle.name,
    ScreenScope(
      () => RosterModel(context.read<StudyRepository>(), circle)..load(),
      (vm) => Column(
        children: [
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16),
            child: Column(
              children: [
                Wrap(
                  spacing: 12,
                  children: [
                    FilledButton.icon(
                      onPressed: () =>
                          showScreen(context, AttendanceScreen(circle)),
                      icon: const Icon(Icons.fact_check_outlined),
                      label: Text(circle.active ? 'حضور اليوم' : 'عرض الحضور'),
                    ),
                    OutlinedButton.icon(
                      onPressed: () => showScreen(
                        context,
                        ReportScreen(circle.mosque, circle: circle),
                      ),
                      icon: const Icon(Icons.bar_chart),
                      label: const Text('التقارير'),
                    ),
                  ],
                ),
                if (circle.active) ...[
                  const SizedBox(height: 10),
                  SizedBox(
                    width: double.infinity,
                    child: OutlinedButton.icon(
                      onPressed: () =>
                          showScreen(context, TeacherAttendanceScreen(circle)),
                      icon: const Icon(Icons.how_to_reg_outlined),
                      label: const Text('سجّل حضوري'),
                    ),
                  ),
                ],
                const SizedBox(height: 14),
                TextField(
                  onChanged: vm.search,
                  decoration: const InputDecoration(
                    labelText: 'بحث باسم الطالب',
                    prefixIcon: Icon(Icons.search),
                  ),
                ),
              ],
            ),
          ),
          Expanded(
            child: PagedBody(
              vm,
              'لا يوجد طلاب مطابقون.',
              (l) => _StudentLink(l),
            ),
          ),
        ],
      ),
    ),
  );
}

class _StudentLink extends StatelessWidget {
  const _StudentLink(this.learner);
  final Learner learner;
  @override
  Widget build(BuildContext context) => RowLink(
    learner.name,
    Icons.person_outline,
    note: learner.note,
    tap: () {
      final navigator = Navigator.of(context);
      final roster = learner.teacher ? ModalRoute.of(context) : null;
      void returnToRoster() {
        if (roster?.isActive == true) {
          navigator.popUntil((route) => route == roster);
        }
      }

      showScreen(
        context,
        Frame(
          'سجل الطالب',
          StudentBody(
            learner,
            onRoster: roster == null ? null : returnToRoster,
          ),
          actions: [
            if (roster != null)
              IconButton(
                tooltip: 'العودة إلى طلاب الحلقة',
                icon: const Icon(Icons.groups_outlined),
                onPressed: returnToRoster,
              ),
          ],
        ),
      );
    },
  );
}

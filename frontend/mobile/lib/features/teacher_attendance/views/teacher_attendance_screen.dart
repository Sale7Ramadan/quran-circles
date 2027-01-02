import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../../core/network/session_api.dart';
import '../../../shared/widgets/common.dart';
import '../../../shared/widgets/learning.dart';
import '../../../shared/widgets/screen_scope.dart';
import '../../study/models/scope.dart';
import '../repositories/teacher_attendance_repository.dart';
import '../services/teacher_attendance_api.dart';
import '../viewmodels/teacher_attendance_model.dart';

class TeacherAttendanceScreen extends StatefulWidget {
  const TeacherAttendanceScreen(this.circle, {super.key});
  final Circle circle;

  @override
  State<TeacherAttendanceScreen> createState() =>
      _TeacherAttendanceScreenState();
}

class _TeacherAttendanceScreenState extends State<TeacherAttendanceScreen> {
  final topic = TextEditingController();

  @override
  void dispose() {
    topic.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => ScreenScope(
    () => TeacherAttendanceModel(
      TeacherAttendanceRepository(
        TeacherAttendanceApi(context.read<SessionApi>(), widget.circle),
      ),
    )..load(),
    (vm) => Frame(
      'حضوري',
      LoadBody(
        vm,
        (record) => ListView(
          padding: const EdgeInsets.all(18),
          children: [
            Intro(
              widget.circle.name,
              dateLabel(record.date),
              icon: Icons.fact_check_outlined,
            ),
            if (record.submitted) ...[
              const FeedbackText('تم تسجيل حضورك وإرسال موضوع الدرس للإدارة.'),
              Text(
                'موضوع الدرس',
                style: Theme.of(context).textTheme.titleMedium,
              ),
              const SizedBox(height: 8),
              SelectableText(record.topic!),
            ] else if (!record.canSubmit)
              const FeedbackText('حضور هالحلقة مسجّل اليوم.')
            else ...[
              TextField(
                controller: topic,
                enabled: !vm.saving,
                maxLength: TeacherAttendanceModel.topicLimit,
                minLines: 2,
                maxLines: 4,
                decoration: const InputDecoration(labelText: 'موضوع درس اليوم'),
              ),
              if (vm.feedback case final message?) FeedbackText(message),
              const SizedBox(height: 14),
              ListenableBuilder(
                listenable: topic,
                builder: (_, _) => FilledButton(
                  onPressed: vm.saving || topic.text.trim().isEmpty
                      ? null
                      : () => vm.submit(topic.text),
                  child: Text(vm.saving ? 'عم نسجّل الحضور…' : 'إرسال الحضور'),
                ),
              ),
            ],
          ],
        ),
      ),
    ),
  );
}

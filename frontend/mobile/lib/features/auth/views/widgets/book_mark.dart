import 'dart:math' as math;
import 'package:flutter/material.dart';
import '../../../../shared/theme/app_theme.dart';

class BookMark extends StatelessWidget {
  const BookMark({super.key});
  @override
  Widget build(BuildContext context) => const SizedBox(
    height: 128,
    width: 320,
    child: CustomPaint(painter: _BookPainter()),
  );
}

class _BookPainter extends CustomPainter {
  const _BookPainter();
  @override
  void paint(Canvas canvas, Size size) {
    canvas.translate(size.width / 2, 0);
    final pen = Paint()
      ..style = PaintingStyle.stroke
      ..strokeCap = StrokeCap.round
      ..strokeJoin = StrokeJoin.round;
    final arch = Path()
      ..moveTo(-48, 108)
      ..lineTo(-48, 68)
      ..cubicTo(-48, 40, -18, 26, 0, 12)
      ..cubicTo(18, 26, 48, 40, 48, 68)
      ..lineTo(48, 108)
      ..quadraticBezierTo(0, 134, -48, 108)
      ..close();
    for (final scale in [1.12, 1.23]) {
      canvas.save();
      canvas.translate(0, 65);
      canvas.scale(scale);
      canvas.translate(0, -65);
      canvas.drawPath(
        arch,
        pen
          ..strokeWidth = .8
          ..color = const Color(0xffdfcfab),
      );
      canvas.restore();
    }
    canvas.drawPath(arch, Paint()..color = pine);
    for (final sign in [-1.0, 1.0]) {
      canvas.save();
      canvas.scale(sign, 1);
      canvas.drawLine(
        const Offset(67, 82),
        Offset(math.max(68, size.width / 2 - 12), 82),
        pen
          ..color = gold
          ..strokeWidth = .8,
      );
      final leaf = Path()
        ..moveTo(0, 70)
        ..quadraticBezierTo(12, 59, 28, 60)
        ..lineTo(28, 91)
        ..quadraticBezierTo(12, 90, 0, 100)
        ..close();
      canvas.drawPath(
        leaf,
        pen
          ..color = paper
          ..strokeWidth = 2.5,
      );
      canvas.drawPath(
        Path()
          ..moveTo(5, 65)
          ..quadraticBezierTo(10, 57, 20, 54),
        pen
          ..color = const Color(0xffe3c381)
          ..strokeWidth = 1.6,
      );
      canvas.restore();
    }
    canvas.translate(0, 44);
    for (int i = 0; i < 8; i++) {
      canvas.drawLine(
        const Offset(0, -5),
        Offset(0, i.isEven ? -11 : -8),
        pen..strokeWidth = 1.6,
      );
      canvas.rotate(math.pi / 4);
    }
    canvas.drawCircle(Offset.zero, 2, Paint()..color = paper);
  }

  @override
  bool shouldRepaint(_BookPainter oldDelegate) => false;
}

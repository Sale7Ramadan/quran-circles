import 'package:flutter/material.dart';
import '../../../shared/theme/app_theme.dart';
import '../../../shared/widgets/tile_grid.dart';
import '../models/record.dart';

class RatingPicker extends StatelessWidget {
  const RatingPicker({
    super.key,
    required this.value,
    required this.onSelected,
    this.revision = false,
  });
  final int? value;
  final ValueChanged<int?> onSelected;
  final bool revision;

  @override
  Widget build(BuildContext context) => Column(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      Text(
        revision ? 'تقييم المراجعة (اختياري)' : 'تقييم التسميع (مطلوب)',
        style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 16),
      ),
      const SizedBox(height: 10),
      TileGrid([
        for (final entry in ratings.entries) _choice(entry.key, entry.value),
      ]),
      if (revision && value != null)
        TextButton(
          onPressed: () => onSelected(null),
          child: const Text('مسح التقييم'),
        ),
      if (!revision && value == 4)
        const Padding(
          padding: EdgeInsets.only(bottom: 12),
          child: Text(
            'تُحسب الصفحات عند إعادة تسميعها بنجاح.',
            style: TextStyle(color: muted),
          ),
        ),
    ],
  );

  Widget _choice(int id, String label) {
    final selected = id == value;
    final color = id == 4 ? const Color(0xff944620) : pine;
    return Semantics(
      selected: selected,
      inMutuallyExclusiveGroup: true,
      child: OutlinedButton(
        style: OutlinedButton.styleFrom(
          backgroundColor: selected ? color : Colors.white,
          foregroundColor: selected ? Colors.white : color,
          minimumSize: const Size(0, 54),
          padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 10),
          side: BorderSide(color: selected ? color : line),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
          ),
        ),
        onPressed: () => onSelected(id),
        child: Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(
              selected
                  ? Icons.check_circle_rounded
                  : Icons.radio_button_unchecked,
              size: 19,
            ),
            const SizedBox(width: 6),
            Flexible(
              child: Text(
                label,
                textAlign: TextAlign.center,
                style: const TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

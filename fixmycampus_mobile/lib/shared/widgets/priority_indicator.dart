import 'package:flutter/material.dart';

import '../../core/theme/app_colors.dart';

class PriorityIndicator extends StatelessWidget {
  const PriorityIndicator({super.key, required this.priority});
  final Object? priority;

  @override
  Widget build(BuildContext context) {
    final (label, color, bgColor, borderColor) = switch (priority) {
      1 || 'Low' => ('Low', const Color(0xFF475569), const Color(0xFFF1F5F9), const Color(0xFFE2E8F0)),
      2 || 'Medium' => ('Medium', const Color(0xFF1D4ED8), const Color(0xFFEFF6FF), const Color(0xFFDBEAFE)),
      3 || 'High' => ('High', const Color(0xFFC2410C), const Color(0xFFFFF7ED), const Color(0xFFFFEDD5)),
      4 || 'Critical' => ('Critical', const Color(0xFFB91C1C), const Color(0xFFFEF2F2), const Color(0xFFFECACA)),
      Enum value => switch (value.name.toLowerCase()) {
        'low' => ('Low', const Color(0xFF475569), const Color(0xFFF1F5F9), const Color(0xFFE2E8F0)),
        'medium' => ('Medium', const Color(0xFF1D4ED8), const Color(0xFFEFF6FF), const Color(0xFFDBEAFE)),
        'high' => ('High', const Color(0xFFC2410C), const Color(0xFFFFF7ED), const Color(0xFFFFEDD5)),
        'critical' => ('Critical', const Color(0xFFB91C1C), const Color(0xFFFEF2F2), const Color(0xFFFECACA)),
        _ => ('Normal', AppColors.secondaryText, const Color(0xFFF1F5F9), const Color(0xFFE2E8F0)),
      },
      _ => ('Normal', AppColors.secondaryText, const Color(0xFFF1F5F9), const Color(0xFFE2E8F0)),
    };
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      decoration: BoxDecoration(
        color: bgColor,
        borderRadius: BorderRadius.circular(6),
        border: Border.all(color: borderColor),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 6,
            height: 6,
            decoration: BoxDecoration(color: color, shape: BoxShape.circle),
          ),
          const SizedBox(width: 5),
          Text(
            label,
            style: TextStyle(
              color: color,
              fontSize: 11,
              fontWeight: FontWeight.w700,
            ),
          ),
        ],
      ),
    );
  }
}

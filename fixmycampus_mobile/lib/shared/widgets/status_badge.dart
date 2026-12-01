import 'package:flutter/material.dart';

import '../../core/theme/app_colors.dart';

class StatusBadge extends StatelessWidget {
  const StatusBadge({super.key, required this.status});
  final Object? status;

  static const _numericLabels = {
    1: 'Submitted',
    2: 'Approved',
    3: 'Assigned',
    4: 'In progress',
    5: 'On hold',
    6: 'Resolved',
    7: 'Rejected',
  };

  @override
  Widget build(BuildContext context) {
    final rawStatus = switch (status) {
      Enum value => value.name,
      _ => status?.toString(),
    };
    final label = status is int
        ? _numericLabels[status] ?? 'Unknown'
        : (rawStatus ?? 'Unknown').replaceAllMapped(
            RegExp(r'([a-z])([A-Z])'),
            (match) => '${match[1]} ${match[2]}',
          );
    final normalized = label.toLowerCase();
    final (textColor, bgColor, borderColor) =
        normalized.contains('progress') || normalized.contains('assign')
        ? (const Color(0xFF4F46E5), const Color(0xFFEEF2FF), const Color(0xFFE0E7FF))
        : normalized.contains('resolved') || normalized.contains('approved')
        ? (const Color(0xFF16A34A), const Color(0xFFF0FDF4), const Color(0xFFBBF7D0))
        : normalized.contains('hold') || normalized.contains('review') || normalized.contains('submit')
        ? (const Color(0xFFCA8A04), const Color(0xFFFEFCE8), const Color(0xFFFEF08A))
        : normalized.contains('reject')
        ? (const Color(0xFFDC2626), const Color(0xFFFEF2F2), const Color(0xFFFECACA))
        : (const Color(0xFF64748B), const Color(0xFFF1F5F9), const Color(0xFFE2E8F0));

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: bgColor,
        borderRadius: BorderRadius.circular(6),
        border: Border.all(color: borderColor),
      ),
      child: Text(
        label,
        style: TextStyle(
          color: textColor,
          fontSize: 11,
          fontWeight: FontWeight.w700,
        ),
      ),
    );
  }
}

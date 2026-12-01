import 'package:flutter/material.dart';

import '../../core/theme/app_colors.dart';
import 'priority_indicator.dart';
import 'status_badge.dart';

class TicketCard extends StatelessWidget {
  const TicketCard({
    super.key,
    required this.title,
    required this.ticketNumber,
    required this.status,
    required this.priority,
    required this.onTap,
    this.location,
    this.category,
    this.createdAt,
  });

  final String title;
  final String ticketNumber;
  final Object? status;
  final Object? priority;
  final VoidCallback onTap;
  final String? location;
  final String? category;
  final String? createdAt;

  @override
  Widget build(BuildContext context) => Card(
    elevation: 0,
    color: AppColors.surface,
    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
    child: InkWell(
      borderRadius: BorderRadius.circular(18),
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    ticketNumber,
                    style: const TextStyle(
                      color: AppColors.primary,
                      fontSize: 12,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                ),
                StatusBadge(status: status),
              ],
            ),
            const SizedBox(height: 8),
            Text(
              title,
              maxLines: 2,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(
                color: AppColors.text,
                fontSize: 16,
                fontWeight: FontWeight.w800,
              ),
            ),
            if (location != null || category != null) ...[
              const SizedBox(height: 8),
              Text(
                [category, location]
                    .whereType<String>()
                    .where((value) => value.isNotEmpty)
                    .join(' • '),
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(color: AppColors.secondaryText),
              ),
            ],
            const SizedBox(height: 10),
            PriorityIndicator(priority: priority),
          ],
        ),
      ),
    ),
  );
}

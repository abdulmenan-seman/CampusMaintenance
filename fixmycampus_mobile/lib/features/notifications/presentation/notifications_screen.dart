import 'package:flutter/material.dart';
import 'package:dio/dio.dart';

import '../../auth/application/auth_provider.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/utils/date_formatter.dart';
import '../../../core/utils/error_message_mapper.dart';
import '../../../shared/widgets/empty_state_view.dart';
import '../../../shared/widgets/error_state_view.dart';
import '../data/models/notification_model.dart';

class NotificationsScreen extends StatefulWidget {
  const NotificationsScreen({super.key, required this.state});
  final AppState state;

  @override
  State<NotificationsScreen> createState() => _NotificationsScreenState();
}

class _NotificationsScreenState extends State<NotificationsScreen> {
  List<CampusNotification> notifications = [];
  bool loading = true;
  String? error;

  @override
  void initState() {
    super.initState();
    load();
  }

  Future<void> load() async {
    setState(() {
      loading = true;
      error = null;
    });
    try {
      notifications = await widget.state.notificationService.getNotifications();
    } on DioException catch (exception) {
      if (mounted) {
        setState(() => error = ErrorMessageMapper.fromDio(exception));
      }
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  Future<void> markRead(String id) async {
    try {
      await widget.state.notificationService.markRead(id);
      await load();
    } on DioException catch (exception) {
      _showError(exception);
    }
  }

  Future<void> markAllRead() async {
    try {
      await widget.state.notificationService.markAllRead();
      await load();
    } on DioException catch (exception) {
      _showError(exception);
    }
  }

  void _showError(DioException exception) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(ErrorMessageMapper.fromDio(exception))),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF8FAFC),
      appBar: AppBar(
        title: const Text(
          'Notifications',
          style: TextStyle(fontWeight: FontWeight.w800),
        ),
        foregroundColor: const Color(0xFF0F172A),
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(1),
          child: Container(color: const Color(0xFFE2E8F0), height: 1),
        ),
        actions: [
          TextButton(
            onPressed: notifications.isEmpty ? null : markAllRead,
            style: TextButton.styleFrom(
              foregroundColor: const Color(0xFF2563EB),
              textStyle: const TextStyle(fontWeight: FontWeight.w700),
            ),
            child: const Text('Mark all read'),
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: load,
        color: campusBlue,
        child: ListView(
          padding: const EdgeInsets.all(18),
          children: [
            if (loading)
              const Padding(
                padding: EdgeInsets.only(top: 80),
                child: Center(child: CircularProgressIndicator()),
              )
            else if (error != null)
              ErrorStateView(
                message: error!,
                onRetry: load,
              )
            else if (notifications.isEmpty)
              const EmptyStateView(
                icon: Icons.notifications_none_rounded,
                title: 'No notifications',
                message: 'You are all caught up!',
              )
            else
              ...notifications.map(
                (notification) => Card(
                  margin: const EdgeInsets.only(bottom: 10),
                  elevation: 0,
                  color: notification.isRead
                      ? Colors.white
                      : const Color(0xFFF0F5FF),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(16),
                    side: BorderSide(
                      color: notification.isRead
                          ? const Color(0xFFE8EDFA)
                          : const Color(0xFFC7DAFF),
                    ),
                  ),
                  child: ListTile(
                    contentPadding: const EdgeInsets.symmetric(
                      horizontal: 16,
                      vertical: 6,
                    ),
                    onTap: notification.isRead
                        ? null
                        : () => markRead(notification.id),
                    leading: Container(
                      width: 40,
                      height: 40,
                      decoration: BoxDecoration(
                        color: notification.isRead
                            ? const Color(0xFFF3F4F6)
                            : const Color(0xFFEAF1FF),
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: Icon(
                        notification.isRead
                            ? Icons.notifications_outlined
                            : Icons.notifications_active_rounded,
                        color: notification.isRead
                            ? const Color(0xFF9CA3AF)
                            : campusBlue,
                        size: 22,
                      ),
                    ),
                    title: Text(
                      notification.title,
                      style: TextStyle(
                        color: campusNavy,
                        fontWeight: notification.isRead
                            ? FontWeight.w600
                            : FontWeight.w800,
                      ),
                    ),
                    subtitle: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        const SizedBox(height: 4),
                        Text(
                          notification.message,
                          style: const TextStyle(
                            color: Color(0xFF56617A),
                            fontSize: 13,
                          ),
                        ),
                        if (notification.createdAt != null) ...[
                          const SizedBox(height: 6),
                          Text(
                            DateFormatter.dateTime(notification.createdAt),
                            style: const TextStyle(
                              color: Color(0xFF9AA7C0),
                              fontSize: 11,
                            ),
                          ),
                        ],
                      ],
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

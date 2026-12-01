import 'package:dio/dio.dart';

import '../../../../core/constants/api_endpoints.dart';
import '../models/notification_model.dart';

class NotificationService {
  const NotificationService(this._dio);
  final Dio _dio;

  Future<List<CampusNotification>> getNotifications() async {
    final response = await _dio.get(
      ApiEndpoints.notifications,
      queryParameters: const {'page': 1, 'pageSize': 50},
    );
    final data = response.data as Map<String, dynamic>;
    final items = data['items'] as List<dynamic>;
    return items
        .map(
          (item) => CampusNotification.fromJson(item as Map<String, dynamic>),
        )
        .toList(growable: false);
  }

  Future<int> getUnreadCount() async {
    final response = await _dio.get(
      ApiEndpoints.notifications,
      queryParameters: const {
        'page': 1,
        'pageSize': 1,
        'unreadOnly': true,
      },
    );
    final data = response.data;
    if (data is! Map<String, dynamic> || data['totalCount'] is! int) {
      throw const FormatException('Unexpected notification count response.');
    }
    return data['totalCount'] as int;
  }

  Future<void> markRead(String notificationId) async {
    await _dio.patch('/notifications/$notificationId/read');
  }

  Future<void> markAllRead() async {
    await _dio.patch('/notifications/read-all');
  }
}

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:fixmycampus_mobile/features/notifications/data/services/notification_service.dart';

void main() {
  test('unread count requests the total from the unread-only page', () async {
    final dio = Dio(BaseOptions(baseUrl: 'https://campusfix.example'));
    dio.interceptors.add(
      InterceptorsWrapper(
        onRequest: (options, handler) {
          expect(options.queryParameters['unreadOnly'], isTrue);
          expect(options.queryParameters['pageSize'], 1);
          handler.resolve(
            Response<Map<String, dynamic>>(
              requestOptions: options,
              data: {'items': [], 'totalCount': 3, 'page': 1, 'pageSize': 1},
            ),
          );
        },
      ),
    );

    expect(await NotificationService(dio).getUnreadCount(), 3);
    dio.close();
  });
}

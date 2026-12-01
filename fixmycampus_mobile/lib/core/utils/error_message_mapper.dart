import 'package:dio/dio.dart';

class ErrorMessageMapper {
  const ErrorMessageMapper._();

  static String fromDio(Object error) {
    if (error is DioException) {
      final response = error.response?.data;
      if (response is Map) {
        final detail = response['detail'];
        if (detail is String && detail.isNotEmpty) return detail;
        final title = response['title'];
        if (title is String && title.isNotEmpty) return title;
        final errors = response['errors'];
        if (errors is Map) {
          for (final value in errors.values) {
            if (value is List && value.isNotEmpty) {
              return value.first.toString();
            }
          }
        }
      }
      if (error.type == DioExceptionType.connectionTimeout ||
          error.type == DioExceptionType.receiveTimeout) {
        return 'The server took too long to respond. Try again.';
      }
      if (error.response == null) {
        return 'Could not connect to CampusFix. Check your connection.';
      }
    }
    return 'Something went wrong. Please try again.';
  }
}

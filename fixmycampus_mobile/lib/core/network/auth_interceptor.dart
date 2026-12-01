import 'dart:async';

import 'package:dio/dio.dart';

import '../constants/api_endpoints.dart';
import 'api_exception.dart';
import '../storage/secure_storage_service.dart';

typedef RefreshAccessToken = Future<String?> Function();
typedef ExpireSession = Future<void> Function();

class AuthInterceptor extends Interceptor {
  AuthInterceptor({
    required this._dio,
    required this._storage,
    required this._refreshAccessToken,
    required this._expireSession,
  });

  final Dio _dio;
  final SecureStorageService _storage;
  final RefreshAccessToken _refreshAccessToken;
  final ExpireSession _expireSession;

  Completer<void>? _refreshCompleter;

  @override
  void onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    final token = await _storage.readAccessToken();
    if (token != null && token.isNotEmpty) {
      options.headers['Authorization'] = 'Bearer $token';
    }
    handler.next(options);
  }

  @override
  void onError(DioException err, ErrorInterceptorHandler handler) async {
    final request = err.requestOptions;
    if (err.response?.statusCode != 401 ||
        request.extra['authRetry'] == true ||
        _isPublicAuthRequest(request.path)) {
      handler.next(err);
      return;
    }

    try {
      String? token;
      final existingRefresh = _refreshCompleter;
      if (existingRefresh != null) {
        await existingRefresh.future;
        token = await _storage.readAccessToken();
      } else {
        final completer = Completer<void>();
        _refreshCompleter = completer;
        try {
          token = await _refreshAccessToken();
        } finally {
          completer.complete();
          _refreshCompleter = null;
        }
      }

      if (token == null || token.isEmpty) {
        await _expireSession();
        handler.next(err);
        return;
      }

      request
        ..extra['authRetry'] = true
        ..headers['Authorization'] = 'Bearer $token';
      handler.resolve(await _dio.fetch<Object?>(request));
    } on DioException {
      await _expireSession();
      handler.next(err);
    } on ApiException {
      await _expireSession();
      handler.next(err);
    } on FormatException {
      await _expireSession();
      handler.next(err);
    } on TypeError {
      await _expireSession();
      handler.next(err);
    }
  }

  bool _isPublicAuthRequest(String path) =>
      path.endsWith(ApiEndpoints.authLogin) ||
      path.endsWith(ApiEndpoints.authRefresh) ||
      path.endsWith(ApiEndpoints.authRevoke);
}

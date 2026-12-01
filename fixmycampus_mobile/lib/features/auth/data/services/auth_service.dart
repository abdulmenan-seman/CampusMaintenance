import 'package:dio/dio.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/constants/api_endpoints.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/storage/secure_storage_service.dart';
import '../models/auth_models.dart';

class AuthService {
  AuthService({required this._dio, required this._storage});

  final Dio _dio;
  final SecureStorageService _storage;

  Future<AuthSession?> restoreSession() async {
    final session = await _storage.readSession();
    if (session == null) return null;
    if (!session.rememberMe) {
      await _storage.clearSession();
      return null;
    }
    final expiry = session.accessTokenExpiry;
    if (expiry == null || expiry.isAfter(DateTime.now().toUtc())) {
      return session;
    }
    return refreshSession();
  }

  Future<AuthSession> login(
    LoginRequest request, {
    bool rememberMe = true,
  }) async {
    final response = await _dio.post(
      ApiEndpoints.authLogin,
      data: request.toJson(),
    );
    final session = AuthSession.fromAuthResponse(
      response.data as Map<String, dynamic>,
    ).copyWith(rememberMe: rememberMe);
    await _storage.saveSession(session);
    return session;
  }

  Future<AuthSession> refreshSession() async {
    final storedSession = await _storage.readSession();
    final refreshToken = await _storage.readRefreshToken();
    if (refreshToken == null || refreshToken.isEmpty) {
      await _storage.clearSession();
      throw const ApiException(
        message: 'Your session has expired. Sign in again.',
      );
    }
    try {
      final refreshDio = Dio(
        BaseOptions(
          baseUrl: AppConfig.apiBaseUrl,
          connectTimeout: AppConfig.connectTimeout,
          receiveTimeout: AppConfig.receiveTimeout,
        ),
      );
      final response = await refreshDio.post(
        ApiEndpoints.authRefresh,
        data: {'refreshToken': refreshToken},
      );
      final session = AuthSession.fromAuthResponse(
        response.data as Map<String, dynamic>,
      ).copyWith(rememberMe: storedSession?.rememberMe ?? true);
      await _storage.saveSession(session);
      return session;
    } on DioException {
      await _storage.clearSession();
      rethrow;
    }
  }

  Future<AuthSession> changePassword({
    required AuthSession currentSession,
    required String currentPassword,
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    await _dio.put(
      ApiEndpoints.authChangePassword,
      data: {
        'currentPassword': currentPassword,
        'newPassword': newPassword,
        'confirmNewPassword': confirmNewPassword,
      },
    );
    try {
      // The API revokes refresh tokens and returns a token-free session DTO.
      // Sign in again to obtain the newly issued token pair.
      return await login(
        LoginRequest(identifier: currentSession.email, password: newPassword),
        rememberMe: currentSession.rememberMe,
      );
    } on DioException {
      await _storage.clearSession();
      rethrow;
    } on FormatException {
      await _storage.clearSession();
      rethrow;
    } on TypeError {
      await _storage.clearSession();
      rethrow;
    }
  }

  Future<bool> logout() async {
    final refreshToken = await _storage.readRefreshToken();
    var revoked = refreshToken == null;
    if (refreshToken != null) {
      try {
        await _dio.post(
          ApiEndpoints.authRevoke,
          data: {'refreshToken': refreshToken},
        );
        revoked = true;
      } on DioException {
        revoked = false;
      }
    }
    await _storage.clearSession();
    return revoked;
  }
}

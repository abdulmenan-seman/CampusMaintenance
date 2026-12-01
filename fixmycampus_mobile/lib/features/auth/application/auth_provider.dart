import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/legacy.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/network/auth_interceptor.dart';
import '../../../core/storage/secure_storage_service.dart';
import '../../notifications/data/services/notification_service.dart';
import '../../reporter/data/services/reporter_service.dart';
import '../../technician/data/services/technician_service.dart';
import '../data/models/auth_models.dart';
import '../data/services/auth_service.dart';

final authProvider = ChangeNotifierProvider<AppState>((ref) {
  final appState = AppState();
  appState.restoreSession();
  return appState;
});

class AppState extends ChangeNotifier {
  AppState() : storage = const SecureStorageService(), apiClient = ApiClient() {
    authService = AuthService(dio: apiClient.dio, storage: storage);
    reporterService = ReporterService(apiClient.dio);
    technicianService = TechnicianService(apiClient.dio, reporterService);
    notificationService = NotificationService(apiClient.dio);
    apiClient.dio.interceptors.add(
      AuthInterceptor(
        dio: apiClient.dio,
        storage: storage,
        refreshAccessToken: _refreshAccessToken,
        expireSession: _expireSession,
      ),
    );
  }

  final SecureStorageService storage;
  final ApiClient apiClient;
  late final AuthService authService;
  late final ReporterService reporterService;
  late final TechnicianService technicianService;
  late final NotificationService notificationService;

  AuthSession? session;
  bool restoring = true;
  String? restoreError;

  Dio get dio => apiClient.dio;

  Future<void> restoreSession() async {
    try {
      session = await authService.restoreSession();
    } on DioException {
      session = null;
      restoreError = 'Your session expired. Please sign in again.';
    } on ApiException catch (error) {
      session = null;
      restoreError = error.message;
    } finally {
      restoring = false;
      notifyListeners();
    }
  }

  Future<AuthSession> login({
    required String identifier,
    required String password,
    bool rememberMe = true,
  }) async {
    final authenticated = await authService.login(
      LoginRequest(identifier: identifier, password: password),
      rememberMe: rememberMe,
    );
    session = authenticated;
    restoreError = null;
    notifyListeners();
    return authenticated;
  }

  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
    required String confirmNewPassword,
  }) async {
    final current = session;
    if (current == null) {
      throw StateError('A signed-in session is required to change password.');
    }
    session = await authService.changePassword(
      currentSession: current,
      currentPassword: currentPassword,
      newPassword: newPassword,
      confirmNewPassword: confirmNewPassword,
    );
    notifyListeners();
  }

  Future<bool> logout() async {
    final revoked = await authService.logout();
    session = null;
    notifyListeners();
    return revoked;
  }

  Future<String?> _refreshAccessToken() async {
    final refreshed = await authService.refreshSession();
    session = refreshed;
    notifyListeners();
    return refreshed.accessToken;
  }

  Future<void> _expireSession() async {
    await storage.clearSession();
    session = null;
    notifyListeners();
  }

  @override
  void dispose() {
    apiClient.dio.close(force: true);
    super.dispose();
  }
}

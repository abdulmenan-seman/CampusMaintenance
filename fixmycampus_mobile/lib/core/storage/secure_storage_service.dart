import 'dart:convert';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import '../../features/auth/data/models/auth_models.dart';

class SecureStorageService {
  const SecureStorageService({
    this._storage = const FlutterSecureStorage(
      aOptions: AndroidOptions(resetOnError: true),
    ),
  });

  static const _sessionKey = 'fixmycampus_session';
  final FlutterSecureStorage _storage;

  // Fallback storage for web browsers running in non-secure HTTP contexts (e.g. local IP http://192.168.x.x)
  static final Map<String, String> _inMemoryFallback = {};

  Future<String?> _read(String key) async {
    try {
      final value = await _storage.read(key: key);
      if (value != null && value.isNotEmpty) {
        return value;
      }
    } catch (_) {
      // Ignored
    }
    return _inMemoryFallback[key];
  }

  Future<void> _write(String key, String value) async {
    _inMemoryFallback[key] = value;
    try {
      await _storage.write(key: key, value: value);
    } catch (_) {
      // Ignored when running in insecure web context
    }
  }

  Future<void> _delete(String key) async {
    _inMemoryFallback.remove(key);
    try {
      await _storage.delete(key: key);
    } catch (_) {
      // Ignored
    }
  }

  Future<AuthSession?> readSession() async {
    final value = await _read(_sessionKey);
    if (value == null) return null;
    dynamic decoded;
    try {
      decoded = jsonDecode(value);
    } on FormatException {
      await clearSession();
      return null;
    }
    if (decoded is! Map<String, dynamic>) {
      await clearSession();
      return null;
    }
    return AuthSession.fromJson(decoded);
  }

  Future<void> saveSession(AuthSession session) =>
      _write(_sessionKey, jsonEncode(session.toJson()));

  Future<String?> readAccessToken() async => (await readSession())?.accessToken;

  Future<String?> readRefreshToken() async =>
      (await readSession())?.refreshToken;

  Future<void> clearSession() => _delete(_sessionKey);
}

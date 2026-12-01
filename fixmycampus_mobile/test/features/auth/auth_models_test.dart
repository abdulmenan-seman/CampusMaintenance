import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';

import 'package:fixmycampus_mobile/features/auth/data/models/auth_models.dart';

void main() {
  test('display name comes from the signed-in user token claims', () {
    final payload = base64Url.encode(
      utf8.encode(jsonEncode({'given_name': 'Amira', 'family_name': 'Hassan'})),
    );
    final session = AuthSession(
      accessToken: 'header.$payload.signature',
      refreshToken: 'refresh',
      userId: 'user-id',
      email: 'amira.hassan@example.test',
      roles: const ['Student'],
      mustChangePassword: false,
    );

    expect(session.displayName, 'Amira Hassan');
  });

  test('display name falls back to a readable email name', () {
    const session = AuthSession(
      accessToken: 'invalid-token',
      refreshToken: 'refresh',
      userId: 'user-id',
      email: 'amira.hassan@example.test',
      roles: ['Student'],
      mustChangePassword: false,
    );

    expect(session.displayName, 'Amira Hassan');
  });

  test('remember-me preference survives secure-session serialization', () {
    const session = AuthSession(
      accessToken: 'access',
      refreshToken: 'refresh',
      userId: 'user-id',
      email: 'user@example.test',
      roles: ['Student'],
      mustChangePassword: false,
      rememberMe: false,
    );

    final restored = AuthSession.fromJson(session.toJson());

    expect(restored.rememberMe, isFalse);
    expect(restored.refreshToken, session.refreshToken);
  });

  test('remember-me is not sent as an unsupported login API field', () {
    const request = LoginRequest(
      identifier: 'student-001',
      password: 'Password1!',
    );

    expect(request.toJson(), {
      'email': null,
      'universityId': 'student-001',
      'password': 'Password1!',
    });
  });
}

import 'dart:convert';

class LoginRequest {
  const LoginRequest({required this.identifier, required this.password});

  final String identifier;
  final String password;

  Map<String, Object?> toJson() {
    final isEmail = identifier.contains('@');
    return {
      'email': isEmail ? identifier.trim() : null,
      'universityId': isEmail ? null : identifier.trim(),
      'password': password,
    };
  }
}

class AuthSession {
  const AuthSession({
    required this.accessToken,
    required this.refreshToken,
    required this.userId,
    required this.email,
    required this.roles,
    required this.mustChangePassword,
    this.accessTokenExpiry,
    this.rememberMe = true,
  });

  final String accessToken;
  final String refreshToken;
  final String userId;
  final String email;
  final List<String> roles;
  final bool mustChangePassword;
  final DateTime? accessTokenExpiry;
  final bool rememberMe;

  bool get isTechnician =>
      roles.any((role) => role.toLowerCase() == 'technician');

  bool get isReporter =>
      roles.any((role) => {'student', 'staff'}.contains(role.toLowerCase()));

  String get displayName {
    final claims = _tokenClaims;
    final firstName = _claim(claims, const [
      'given_name',
      'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname',
    ]);
    final lastName = _claim(claims, const [
      'family_name',
      'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname',
    ]);
    final fullName = [firstName, lastName]
        .where((part) => part != null && part.isNotEmpty)
        .join(' ');
    if (fullName.isNotEmpty) return fullName;

    final tokenName = _claim(claims, const ['name', 'unique_name']);
    if (tokenName != null && tokenName.isNotEmpty) return tokenName;

    final emailName = email.split('@').first.trim();
    final words = emailName
        .split(RegExp(r'[._-]+'))
        .where((word) => word.isNotEmpty)
        .toList();
    if (words.isEmpty) return 'there';
    return words
        .map((word) => '${word[0].toUpperCase()}${word.substring(1)}')
        .join(' ');
  }

  Map<String, dynamic>? get _tokenClaims {
    final parts = accessToken.split('.');
    if (parts.length != 3) return null;
    try {
      final payload = utf8.decode(base64Url.decode(base64Url.normalize(parts[1])));
      final decoded = jsonDecode(payload);
      return decoded is Map<String, dynamic> ? decoded : null;
    } on FormatException {
      return null;
    }
  }

  String? _claim(Map<String, dynamic>? claims, List<String> names) {
    for (final name in names) {
      final value = claims?[name];
      if (value is String && value.trim().isNotEmpty) return value.trim();
    }
    return null;
  }

  factory AuthSession.fromJson(Map<String, dynamic> json) => AuthSession(
    accessToken: json['accessToken'] as String,
    refreshToken: json['refreshToken'] as String,
    userId: json['userId'] as String,
    email: json['email'] as String,
    roles: (json['roles'] as List).cast<String>(),
    mustChangePassword: json['mustChangePassword'] as bool? ?? false,
    accessTokenExpiry: json['accessTokenExpiry'] is String
        ? DateTime.tryParse(json['accessTokenExpiry'] as String)
        : null,
    rememberMe: json['rememberMe'] as bool? ?? true,
  );

  Map<String, Object?> toJson() => {
    'accessToken': accessToken,
    'refreshToken': refreshToken,
    'userId': userId,
    'email': email,
    'roles': roles,
    'mustChangePassword': mustChangePassword,
    'accessTokenExpiry': accessTokenExpiry?.toIso8601String(),
    'rememberMe': rememberMe,
  };

  AuthSession copyWith({bool? rememberMe}) => AuthSession(
    accessToken: accessToken,
    refreshToken: refreshToken,
    userId: userId,
    email: email,
    roles: roles,
    mustChangePassword: mustChangePassword,
    accessTokenExpiry: accessTokenExpiry,
    rememberMe: rememberMe ?? this.rememberMe,
  );

  factory AuthSession.fromAuthResponse(Map<String, dynamic> json) =>
      AuthSession.fromJson(json);
}

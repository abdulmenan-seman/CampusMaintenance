import 'package:flutter/foundation.dart';

class AppConfig {
  const AppConfig._();

  static String get apiBaseUrl {
    const configuredUrl = String.fromEnvironment('API_BASE_URL');
    if (configuredUrl.isNotEmpty) {
      final uri = Uri.tryParse(configuredUrl);
      if (uri == null || !uri.hasScheme || !uri.hasAuthority) {
        throw const FormatException('API_BASE_URL must be an absolute URL.');
      }
      return configuredUrl;
    }

    if (kIsWeb) {
      // In web mode, dynamically use the current page's hostname (e.g. 192.168.8.146 or localhost)
      final host = Uri.base.host.isNotEmpty ? Uri.base.host : 'localhost';
      return 'http://$host:5117/api';
    }

    // For native mobile builds on physical device, default to the live cloud backend on Render
    return 'https://fixmycampus-api-6j2v.onrender.com/api';
  }

  static const connectTimeout = Duration(seconds: 15);
  static const receiveTimeout = Duration(seconds: 30);
}

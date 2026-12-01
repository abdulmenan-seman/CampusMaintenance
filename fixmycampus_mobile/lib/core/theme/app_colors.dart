import 'package:flutter/material.dart';

abstract final class AppColors {
  // Web-aligned brand palette
  static const primary = Color(0xFF2563EB); // Royal Blue
  static const primaryDark = Color(0xFF1D4ED8);
  static const secondary = Color(0xFF4F46E5); // Indigo
  static const background = Color(0xFFF8FAFC); // Slate 50
  static const surface = Color(0xFFFFFFFF); // Pure White
  static const border = Color(0xFFE2E8F0); // Slate 200
  static const text = Color(0xFF0F172A); // Slate 900
  static const secondaryText = Color(0xFF64748B); // Slate 500
  static const subtleText = Color(0xFF94A3B8); // Slate 400

  // Status & KPI colors
  static const success = Color(0xFF16A34A); // Emerald Green
  static const successBg = Color(0xFFF0FDF4);
  static const warning = Color(0xFFCA8A04); // Amber / Yellow
  static const warningBg = Color(0xFFFEFCE8);
  static const inProgress = Color(0xFF4F46E5); // Indigo
  static const inProgressBg = Color(0xFFEEF2FF);
  static const error = Color(0xFFDC2626); // Rose Red
  static const errorBg = Color(0xFFFEF2F2);

  // Priorities
  static const critical = Color(0xFFDC2626);
  static const high = Color(0xFFEA580C);
  static const medium = Color(0xFF2563EB);
  static const low = Color(0xFF64748B);
}

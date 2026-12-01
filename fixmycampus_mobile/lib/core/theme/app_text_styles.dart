import 'package:flutter/material.dart';

import 'app_colors.dart';

abstract final class AppTextStyles {
  static const title = TextStyle(
    color: AppColors.text,
    fontSize: 24,
    fontWeight: FontWeight.w800,
    letterSpacing: -0.5,
  );
  static const body = TextStyle(color: AppColors.text, fontSize: 15);
  static const secondary = TextStyle(
    color: AppColors.secondaryText,
    fontSize: 14,
  );
}

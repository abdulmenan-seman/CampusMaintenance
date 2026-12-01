import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'core/routing/app_router.dart';
import 'core/theme/app_theme.dart';
import 'features/auth/application/auth_provider.dart';

class CampusFixApp extends ConsumerStatefulWidget {
  const CampusFixApp({super.key});

  @override
  ConsumerState<CampusFixApp> createState() => _CampusFixAppState();
}

class _CampusFixAppState extends ConsumerState<CampusFixApp> {
  late final _router = createAppRouter(ref.read(authProvider));

  @override
  void dispose() {
    _router.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp.router(
      debugShowCheckedModeBanner: false,
      title: 'CampusFix',
      theme: appTheme,
      routerConfig: _router,
    );
  }
}

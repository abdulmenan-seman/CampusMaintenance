import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../features/auth/application/auth_provider.dart';
import '../../features/auth/presentation/screens/change_password_screen.dart';
import '../../features/auth/presentation/screens/login_screen.dart';
import '../../features/reporter/presentation/screens/reporter_home_screen.dart';
import '../../features/technician/presentation/screens/technician_dashboard_screen.dart';
import 'route_names.dart';

GoRouter createAppRouter(AppState state) {
  return GoRouter(
    initialLocation: '/boot',
    refreshListenable: state,
    redirect: (context, routeState) {
      if (state.restoring) return null;

      final location = routeState.uri.path;
      final session = state.session;
      if (session == null) {
        return location == RouteNames.login ? null : RouteNames.login;
      }
      if (session.mustChangePassword) {
        return location == RouteNames.changePassword
            ? null
            : RouteNames.changePassword;
      }
      if (location == RouteNames.login ||
          location == RouteNames.changePassword ||
          location == '/boot') {
        if (session.isTechnician) return RouteNames.technicianHome;
        if (session.isReporter) return RouteNames.reporterHome;
        return RouteNames.unsupported;
      }
      if (location.startsWith('/technician') && !session.isTechnician) {
        return session.isReporter
            ? RouteNames.reporterHome
            : RouteNames.unsupported;
      }
      if (location.startsWith('/reporter') && !session.isReporter) {
        return session.isTechnician
            ? RouteNames.technicianHome
            : RouteNames.unsupported;
      }
      return null;
    },
    routes: [
      GoRoute(
        path: '/boot',
        builder: (_, _) =>
            const Scaffold(body: Center(child: CircularProgressIndicator())),
      ),
      GoRoute(
        path: RouteNames.login,
        builder: (_, _) => LoginScreen(state: state),
      ),
      GoRoute(
        path: RouteNames.changePassword,
        builder: (_, _) => ChangePasswordScreen(state: state),
      ),
      GoRoute(
        path: RouteNames.reporterHome,
        builder: (_, _) => ReporterHomeScreen(state: state),
      ),
      GoRoute(
        path: RouteNames.technicianHome,
        builder: (_, _) => TechnicianDashboardScreen(state: state),
      ),
      GoRoute(
        path: RouteNames.unsupported,
        builder: (_, _) => Scaffold(
          appBar: AppBar(title: const Text('Access unavailable')),
          body: const Center(
            child: Padding(
              padding: EdgeInsets.all(24),
              child: Text(
                'This CampusFix app is for reporters and technicians. '
                'Your account does not have a supported mobile role.',
                textAlign: TextAlign.center,
              ),
            ),
          ),
        ),
      ),
    ],
  );
}

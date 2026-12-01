import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import 'package:fixmycampus_mobile/features/auth/application/auth_provider.dart';
import 'package:fixmycampus_mobile/features/auth/presentation/screens/change_password_screen.dart';
import 'package:fixmycampus_mobile/features/auth/presentation/screens/login_screen.dart';
import 'package:fixmycampus_mobile/app.dart';

void main() {
  testWidgets('App renders the CampusFix entry screen', (
    WidgetTester tester,
  ) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [authProvider.overrideWith((ref) => AppState())],
        child: const CampusFixApp(),
      ),
    );
    await tester.pump();
    expect(find.byType(CampusFixApp), findsOneWidget);
  });

  testWidgets('Login screen fits a narrow mobile viewport', (
    WidgetTester tester,
  ) async {
    tester.view.physicalSize = const Size(180, 800);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    final state = AppState();
    addTearDown(state.dispose);
    await tester.pumpWidget(MaterialApp(home: LoginScreen(state: state)));
    await tester.pumpAndSettle();

    expect(tester.takeException(), isNull);
  });

  testWidgets(
    'Password fields toggle independently and confirm the new value',
    (WidgetTester tester) async {
      final state = AppState();
      addTearDown(state.dispose);
      await tester.pumpWidget(
        MaterialApp(home: ChangePasswordScreen(state: state)),
      );

      expect(find.text('Confirm new password'), findsOneWidget);
      expect(find.byTooltip('Show password'), findsNWidgets(3));

      await tester.tap(find.byTooltip('Show password').first);
      await tester.pump();
      final fields = tester.widgetList<EditableText>(find.byType(EditableText));
      expect(fields.first.obscureText, isFalse);
      expect(fields.skip(1).every((field) => field.obscureText), isTrue);

      await tester.enterText(
        find.byType(TextFormField).at(0),
        'CurrentPassword1!',
      );
      await tester.enterText(find.byType(TextFormField).at(1), 'NewPassword1!');
      await tester.enterText(find.byType(TextFormField).at(2), 'Different1!');
      await tester.ensureVisible(find.byType(FilledButton));
      await tester.tap(find.byType(FilledButton));
      await tester.pumpAndSettle();

      expect(find.text('Passwords do not match'), findsOneWidget);
    },
  );
}

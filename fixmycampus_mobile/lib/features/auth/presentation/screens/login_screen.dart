import 'package:dio/dio.dart';
import 'package:flutter/material.dart';

import '../../application/auth_provider.dart';
import '../../../../core/theme/app_theme.dart';
import '../../../../core/utils/error_message_mapper.dart';
import '../../../../shared/widgets/app_text_field.dart';

class LoginScreen extends StatefulWidget {
  const LoginScreen({super.key, required this.state});
  final AppState state;

  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final identifier = TextEditingController();
  final password = TextEditingController();
  bool obscure = true;
  bool loading = false;
  bool rememberMe = true;

  Future<void> submit() async {
    if (identifier.text.trim().isEmpty || password.text.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter your ID or email and password')),
      );
      return;
    }
    setState(() => loading = true);
    try {
      await widget.state.login(
        identifier: identifier.text,
        password: password.text,
        rememberMe: rememberMe,
      );
    } on DioException catch (error) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(ErrorMessageMapper.fromDio(error))),
        );
      }
    } catch (error) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text('Login failed: ${error.toString()}')),
        );
      }
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  @override
  void dispose() {
    identifier.dispose();
    password.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF5F8FF),
      body: SafeArea(
        child: LayoutBuilder(
          builder: (context, constraints) {
            final compact = constraints.maxWidth < 380;
            const verticalPadding = 24.0;
            return SingleChildScrollView(
              padding: EdgeInsets.symmetric(
                horizontal: compact ? 16 : 24,
                vertical: verticalPadding,
              ),
              child: ConstrainedBox(
                constraints: BoxConstraints(
                  minHeight: constraints.maxHeight > verticalPadding * 2
                      ? constraints.maxHeight - verticalPadding * 2
                      : 0,
                ),
                child: Center(
                  child: ConstrainedBox(
                    constraints: const BoxConstraints(maxWidth: 460),
                    child: Container(
                      width: double.infinity,
                      padding: EdgeInsets.all(compact ? 24 : 36),
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(24),
                        boxShadow: const [
                          BoxShadow(
                            color: Color(0x1A183B70),
                            blurRadius: 32,
                            offset: Offset(0, 16),
                          ),
                        ],
                      ),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          _brandIcon(size: 56),
                          const SizedBox(height: 14),
                          const Text(
                            'CampusFix',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              color: campusNavy,
                              fontSize: 25,
                              fontWeight: FontWeight.w800,
                              letterSpacing: -1,
                            ),
                          ),
                          const SizedBox(height: 4),
                          const Text(
                            'Report • Track • Resolve',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              color: Color(0xFF7380A6),
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                          SizedBox(height: compact ? 24 : 32),
                          Text(
                            'Welcome Back',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              color: campusNavy,
                              fontSize: compact ? 27 : 30,
                              fontWeight: FontWeight.w800,
                              letterSpacing: -1,
                            ),
                          ),
                          const SizedBox(height: 8),
                          const Text(
                            'Sign in to continue to CampusFix',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              color: Color(0xFF7182A7),
                              fontSize: 15,
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                          if (widget.state.restoreError != null) ...[
                            const SizedBox(height: 16),
                            Container(
                              width: double.infinity,
                              padding: const EdgeInsets.all(12),
                              decoration: BoxDecoration(
                                color: const Color(0xFFFFF1F0),
                                borderRadius: BorderRadius.circular(12),
                              ),
                              child: Text(
                                widget.state.restoreError!,
                                style: const TextStyle(
                                  color: Color(0xFFB42318),
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                            ),
                          ],
                          SizedBox(height: compact ? 24 : 30),
                          CampusInput(
                            controller: identifier,
                            icon: Icons.person_outline_rounded,
                            hint: 'Student ID or Email',
                            keyboardType: TextInputType.emailAddress,
                            textInputAction: TextInputAction.next,
                          ),
                          const SizedBox(height: 16),
                          CampusInput(
                            controller: password,
                            icon: Icons.lock_outline_rounded,
                            hint: 'Password',
                            obscure: obscure,
                            textInputAction: TextInputAction.done,
                            onSubmitted: (_) => submit(),
                            suffix: IconButton(
                              onPressed: () =>
                                  setState(() => obscure = !obscure),
                              icon: Icon(
                                obscure
                                    ? Icons.visibility_off_outlined
                                    : Icons.visibility_outlined,
                                color: const Color(0xFF8190AA),
                              ),
                            ),
                          ),
                          const SizedBox(height: 8),
                          Material(
                            type: MaterialType.transparency,
                            child: CheckboxListTile(
                              contentPadding: EdgeInsets.zero,
                              controlAffinity: ListTileControlAffinity.leading,
                              title: const Text(
                                'Remember me',
                                style: TextStyle(
                                  color: Color(0xFF56617A),
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                              value: rememberMe,
                              onChanged: loading
                                  ? null
                                  : (value) => setState(
                                      () => rememberMe = value ?? false,
                                    ),
                            ),
                          ),
                          const SizedBox(height: 20),
                          SizedBox(
                            width: double.infinity,
                            height: 56,
                            child: FilledButton(
                              onPressed: loading ? null : submit,
                              style: FilledButton.styleFrom(
                                backgroundColor: campusBlue,
                                shape: RoundedRectangleBorder(
                                  borderRadius: BorderRadius.circular(16),
                                ),
                              ),
                              child: loading
                                  ? const SizedBox(
                                      width: 22,
                                      height: 22,
                                      child: CircularProgressIndicator(
                                        strokeWidth: 2.5,
                                        color: Colors.white,
                                      ),
                                    )
                                  : const Text(
                                      'Login',
                                      style: TextStyle(
                                        fontSize: 18,
                                        fontWeight: FontWeight.w800,
                                      ),
                                    ),
                            ),
                          ),
                          const SizedBox(height: 22),
                          const Text(
                            'Need help? Contact Campus Support',
                            textAlign: TextAlign.center,
                            style: TextStyle(
                              color: campusBlue,
                              fontWeight: FontWeight.w700,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
            );
          },
        ),
      ),
    );
  }

  Widget _brandIcon({double size = 48}) {
    return Container(
      width: size,
      height: size,
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        boxShadow: const [
          BoxShadow(
            color: Color(0x1A165DFF),
            blurRadius: 18,
            offset: Offset(0, 8),
          ),
        ],
      ),
      child: Icon(Icons.handyman_rounded, color: campusBlue, size: size * 0.58),
    );
  }
}

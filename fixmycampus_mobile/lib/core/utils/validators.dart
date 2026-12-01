class Validators {
  const Validators._();

  static String? required(String? value, {String label = 'This field'}) =>
      value == null || value.trim().isEmpty ? '$label is required' : null;

  static String? newPassword(String? value) {
    if (value == null || value.length < 8) {
      return 'Use at least 8 characters';
    }
    if (!RegExp('[A-Z]').hasMatch(value) ||
        !RegExp('[a-z]').hasMatch(value) ||
        !RegExp(r'\d').hasMatch(value) ||
        !RegExp(r'[^A-Za-z0-9]').hasMatch(value)) {
      return 'Include uppercase, lowercase, a number, and a symbol';
    }
    return null;
  }
}

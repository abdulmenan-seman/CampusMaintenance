import 'package:intl/intl.dart';

class DateFormatter {
  const DateFormatter._();

  static final _date = DateFormat.yMMMd();
  static final _dateTime = DateFormat.yMMMd().add_jm();

  static String date(DateTime? value) =>
      value == null ? '—' : _date.format(value.toLocal());

  static String dateTime(DateTime? value) =>
      value == null ? '—' : _dateTime.format(value.toLocal());
}

import 'package:flutter_test/flutter_test.dart';

import 'package:fixmycampus_mobile/shared/models/common_models.dart';

void main() {
  test('category option accepts the backend string priority enum', () {
    final category = CategoryOption.fromJson({
      'id': 'category-id',
      'name': 'Electrical',
      'defaultPriority': 'Medium',
      'isActive': true,
    });

    expect(category.defaultPriority, 'Medium');
    expect(category.isActive, isTrue);
  });
}

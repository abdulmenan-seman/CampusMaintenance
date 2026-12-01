class CampusOption {
  const CampusOption({
    required this.id,
    required this.name,
    required this.code,
    required this.isActive,
  });

  final String id;
  final String name;
  final String code;
  final bool isActive;

  factory CampusOption.fromJson(Map<String, dynamic> json) => CampusOption(
    id: json['id'] as String,
    name: json['name'] as String,
    code: json['code'] as String,
    isActive: json['isActive'] as bool? ?? true,
  );
}

class BuildingOption {
  const BuildingOption({
    required this.id,
    required this.campusId,
    required this.name,
    required this.code,
    required this.isActive,
  });

  final String id;
  final String campusId;
  final String name;
  final String code;
  final bool isActive;

  factory BuildingOption.fromJson(Map<String, dynamic> json) => BuildingOption(
    id: json['id'] as String,
    campusId: json['campusId'] as String,
    name: json['name'] as String,
    code: json['code'] as String,
    isActive: json['isActive'] as bool? ?? true,
  );
}

class CategoryOption {
  const CategoryOption({
    required this.id,
    required this.name,
    required this.isActive,
    this.defaultPriority,
  });

  final String id;
  final String name;
  final bool isActive;
  final String? defaultPriority;

  factory CategoryOption.fromJson(Map<String, dynamic> json) => CategoryOption(
    id: json['id'] as String,
    name: json['name'] as String,
    isActive: json['isActive'] as bool? ?? true,
    defaultPriority: json['defaultPriority']?.toString(),
  );
}

class PaginatedItems<T> {
  const PaginatedItems({
    required this.items,
    required this.totalCount,
    required this.page,
    required this.pageSize,
  });

  final List<T> items;
  final int totalCount;
  final int page;
  final int pageSize;

  factory PaginatedItems.fromJson(
    Map<String, dynamic> json,
    T Function(Map<String, dynamic>) decode,
  ) => PaginatedItems(
    items: (json['items'] as List<dynamic>? ?? const [])
        .map((item) => decode(item as Map<String, dynamic>))
        .toList(growable: false),
    totalCount: json['totalCount'] as int? ?? 0,
    page: json['page'] as int? ?? 1,
    pageSize: json['pageSize'] as int? ?? 0,
  );
}

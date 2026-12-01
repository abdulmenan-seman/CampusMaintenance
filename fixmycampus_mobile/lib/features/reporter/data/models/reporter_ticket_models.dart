enum TicketStatus {
  unknown,
  submitted,
  approved,
  assigned,
  inProgress,
  onHold,
  resolved,
  rejected,
}

enum TicketPriority { unknown, low, medium, high, critical }

TicketStatus ticketStatusFromJson(Object? value) {
  if (value is int && value > 0 && value <= 7) {
    return TicketStatus.values[value];
  }
  final normalized = value?.toString().toLowerCase();
  return TicketStatus.values.firstWhere(
    (status) => status.name.toLowerCase() == normalized,
    orElse: () => TicketStatus.unknown,
  );
}

TicketPriority ticketPriorityFromJson(Object? value) {
  if (value is int && value > 0 && value <= 4) {
    return TicketPriority.values[value];
  }
  final normalized = value?.toString().toLowerCase();
  return TicketPriority.values.firstWhere(
    (priority) => priority.name.toLowerCase() == normalized,
    orElse: () => TicketPriority.unknown,
  );
}

class ReporterTicket {
  const ReporterTicket({
    required this.id,
    required this.ticketNumber,
    required this.title,
    required this.priority,
    required this.status,
    required this.campusId,
    required this.createdAt,
    this.campusName,
    this.campusCode,
  });

  final String id;
  final String ticketNumber;
  final String title;
  final TicketPriority priority;
  final TicketStatus status;
  final String campusId;
  final DateTime? createdAt;
  final String? campusName;
  final String? campusCode;

  factory ReporterTicket.fromJson(Map<String, dynamic> json) => ReporterTicket(
    id: json['id'] as String,
    ticketNumber: json['ticketNumber'] as String,
    title: json['title'] as String,
    priority: ticketPriorityFromJson(json['priority']),
    status: ticketStatusFromJson(json['status']),
    campusId: json['campusId'] as String,
    createdAt: DateTime.tryParse(json['createdAt'] as String? ?? ''),
    campusName: json['campusName'] as String?,
    campusCode: json['campusCode'] as String?,
  );
}

class ReporterDashboardData {
  const ReporterDashboardData({
    required this.totalSubmitted,
    required this.awaitingReview,
    required this.inProgress,
    required this.resolved,
    required this.rejected,
    required this.unreadNotificationCount,
    this.recentTickets = const [],
  });

  final int totalSubmitted;
  final int awaitingReview;
  final int inProgress;
  final int resolved;
  final int rejected;
  final int unreadNotificationCount;
  final List<ReporterTicket> recentTickets;

  factory ReporterDashboardData.fromJson(Map<String, dynamic> json) =>
      ReporterDashboardData(
        totalSubmitted: (json['totalSubmitted'] as num?)?.toInt() ?? 0,
        awaitingReview: (json['awaitingReview'] as num?)?.toInt() ?? 0,
        inProgress: (json['inProgress'] as num?)?.toInt() ?? 0,
        resolved: (json['resolved'] as num?)?.toInt() ?? 0,
        rejected: (json['rejected'] as num?)?.toInt() ?? 0,
        unreadNotificationCount:
            (json['unreadNotificationCount'] as num?)?.toInt() ?? 0,
        recentTickets: (json['recentTickets'] as List<dynamic>? ?? const [])
            .whereType<Map<String, dynamic>>()
            .map(ReporterTicket.fromJson)
            .toList(growable: false),
      );
}

class TicketDetails {
  const TicketDetails({
    required this.id,
    required this.ticketNumber,
    required this.title,
    required this.description,
    required this.reporterId,
    required this.campusId,
    required this.buildingId,
    required this.categoryId,
    required this.priority,
    required this.status,
    required this.createdAt,
    this.room,
    this.resolvedAt,
  });

  final String id;
  final String ticketNumber;
  final String title;
  final String description;
  final String reporterId;
  final String campusId;
  final String buildingId;
  final String categoryId;
  final String? room;
  final TicketPriority priority;
  final TicketStatus status;
  final DateTime? createdAt;
  final DateTime? resolvedAt;

  factory TicketDetails.fromJson(Map<String, dynamic> json) => TicketDetails(
    id: json['id'] as String,
    ticketNumber: json['ticketNumber'] as String,
    title: json['title'] as String,
    description: json['description'] as String,
    reporterId: json['reporterId'] as String,
    campusId: json['campusId'] as String,
    buildingId: json['buildingId'] as String,
    categoryId: json['categoryId'] as String,
    room: json['room'] as String?,
    priority: ticketPriorityFromJson(json['priority']),
    status: ticketStatusFromJson(json['status']),
    createdAt: DateTime.tryParse(json['createdAt'] as String? ?? ''),
    resolvedAt: DateTime.tryParse(json['resolvedAtUtc'] as String? ?? ''),
  );
}

class CreateTicketRequest {
  const CreateTicketRequest({
    required this.title,
    required this.description,
    required this.campusId,
    required this.buildingId,
    required this.categoryId,
    this.room,
  });

  final String title;
  final String description;
  final String campusId;
  final String buildingId;
  final String categoryId;
  final String? room;

  Map<String, Object?> toJson() => {
    'title': title,
    'description': description,
    'campusId': campusId,
    'buildingId': buildingId,
    'room': room,
    'categoryId': categoryId,
  };
}

class TicketHistoryItem {
  const TicketHistoryItem({
    required this.id,
    required this.eventType,
    required this.description,
    required this.createdAt,
  });

  final String id;
  final String eventType;
  final String? description;
  final DateTime? createdAt;

  factory TicketHistoryItem.fromJson(Map<String, dynamic> json) =>
      TicketHistoryItem(
        id: json['id'] as String,
        eventType: json['eventType'] as String,
        description: json['description'] as String?,
        createdAt: DateTime.tryParse(json['createdAtUtc'] as String? ?? ''),
      );
}

class TicketComment {
  const TicketComment({
    required this.id,
    required this.content,
    required this.createdAt,
  });

  final String id;
  final String content;
  final DateTime? createdAt;

  factory TicketComment.fromJson(Map<String, dynamic> json) => TicketComment(
    id: json['id'] as String,
    content: json['content'] as String,
    createdAt: DateTime.tryParse(json['createdAtUtc'] as String? ?? ''),
  );
}

class TicketAttachment {
  const TicketAttachment({
    required this.id,
    required this.fileName,
    required this.contentType,
    required this.fileSize,
  });

  final String id;
  final String fileName;
  final String contentType;
  final int fileSize;

  factory TicketAttachment.fromJson(Map<String, dynamic> json) =>
      TicketAttachment(
        id: json['id'] as String,
        fileName: json['fileName'] as String,
        contentType: json['contentType'] as String,
        fileSize: json['fileSize'] as int,
      );
}

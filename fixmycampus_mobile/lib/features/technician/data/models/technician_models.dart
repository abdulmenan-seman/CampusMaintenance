import '../../../reporter/data/models/reporter_ticket_models.dart';

class TechnicianAssignment {
  const TechnicianAssignment({
    required this.assignmentId,
    required this.ticketId,
    required this.ticketNumber,
    required this.title,
    required this.priority,
    required this.ticketStatus,
    required this.assignmentStatus,
    required this.campusName,
    required this.buildingName,
    this.room,
    required this.assignedAt,
  });

  final String assignmentId;
  final String ticketId;
  final String ticketNumber;
  final String title;
  final TicketPriority priority;
  final TicketStatus ticketStatus;
  final int assignmentStatus;
  final String campusName;
  final String buildingName;
  final String? room;
  final DateTime? assignedAt;

  factory TechnicianAssignment.fromJson(Map<String, dynamic> json) =>
      TechnicianAssignment(
        assignmentId: json['assignmentId'] as String,
        ticketId: json['ticketId'] as String,
        ticketNumber: json['ticketNumber'] as String,
        title: json['title'] as String,
        priority: ticketPriorityFromJson(json['priority']),
        ticketStatus: ticketStatusFromJson(json['ticketStatus']),
        assignmentStatus: switch (json['assignmentStatus']) {
          final int value => value,
          final String value => switch (value) {
            'Active' => 1,
            'Accepted' => 2,
            'Ended' => 3,
            'CompletionSubmitted' => 4,
            _ => 0,
          },
          _ => 0,
        },
        campusName: json['campusName'] as String,
        buildingName: json['buildingName'] as String,
        room: json['room'] as String?,
        assignedAt: DateTime.tryParse(json['assignedAtUtc'] as String? ?? ''),
      );
}

class WorkLogRequest {
  const WorkLogRequest({required this.description, this.timeSpentMinutes});

  final String description;
  final int? timeSpentMinutes;

  Map<String, Object?> toJson() => {
    'description': description,
    'timeSpentMinutes': timeSpentMinutes,
  };
}

class CompletionRequest {
  const CompletionRequest({this.completionNotes, this.attachmentIds});

  final String? completionNotes;
  final List<String>? attachmentIds;

  Map<String, Object?> toJson() => {
    'completionNotes': completionNotes,
    'attachmentIds': attachmentIds,
  };
}

class TechnicianDashboardData {
  const TechnicianDashboardData({
    required this.activeAssignmentsCount,
    required this.criticalCount,
    required this.highCount,
    required this.inProgressCount,
    required this.onHoldCount,
    required this.pendingVerificationCount,
  });

  final int activeAssignmentsCount;
  final int criticalCount;
  final int highCount;
  final int inProgressCount;
  final int onHoldCount;
  final int pendingVerificationCount;

  factory TechnicianDashboardData.fromJson(Map<String, dynamic> json) =>
      TechnicianDashboardData(
        activeAssignmentsCount:
            (json['activeAssignmentsCount'] as num?)?.toInt() ?? 0,
        criticalCount: (json['criticalCount'] as num?)?.toInt() ?? 0,
        highCount: (json['highCount'] as num?)?.toInt() ?? 0,
        inProgressCount: (json['inProgressCount'] as num?)?.toInt() ?? 0,
        onHoldCount: (json['onHoldCount'] as num?)?.toInt() ?? 0,
        pendingVerificationCount:
            (json['pendingVerificationCount'] as num?)?.toInt() ?? 0,
      );
}

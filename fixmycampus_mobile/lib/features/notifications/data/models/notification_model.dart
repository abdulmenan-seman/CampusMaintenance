class CampusNotification {
  const CampusNotification({
    required this.id,
    required this.title,
    required this.message,
    required this.isRead,
    required this.createdAt,
    this.ticketId,
    this.targetUrl,
  });

  final String id;
  final String title;
  final String message;
  final bool isRead;
  final DateTime? createdAt;
  final String? ticketId;
  final String? targetUrl;

  factory CampusNotification.fromJson(Map<String, dynamic> json) =>
      CampusNotification(
        id: json['id'] as String,
        title: json['title'] as String,
        message: json['message'] as String,
        isRead: json['isRead'] as bool,
        createdAt: DateTime.tryParse(json['createdAtUtc'] as String? ?? ''),
        ticketId: json['ticketId'] as String?,
        targetUrl: json['targetUrl'] as String?,
      );
}

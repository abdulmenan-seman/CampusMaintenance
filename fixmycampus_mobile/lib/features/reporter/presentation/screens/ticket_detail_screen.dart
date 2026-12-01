import 'package:dio/dio.dart';
import 'package:flutter/material.dart';

import '../../../../core/utils/date_formatter.dart';
import '../../../../core/utils/error_message_mapper.dart';
import '../../../auth/application/auth_provider.dart';
import '../../../../core/theme/app_theme.dart';
import '../../../../shared/widgets/priority_indicator.dart';
import '../../../../shared/widgets/status_badge.dart';
import '../../data/models/reporter_ticket_models.dart';

class TicketDetailScreen extends StatefulWidget {
  const TicketDetailScreen({
    super.key,
    required this.state,
    required this.ticketId,
  });
  final AppState state;
  final String ticketId;

  @override
  State<TicketDetailScreen> createState() => _TicketDetailScreenState();
}

class _TicketDetailScreenState extends State<TicketDetailScreen> {
  TicketDetails? ticket;
  List<TicketComment> comments = [];
  List<TicketHistoryItem> history = [];
  List<TicketAttachment> attachments = [];
  final comment = TextEditingController();
  bool loading = true;
  bool sendingComment = false;

  bool get _canReopen {
    if (ticket?.status != TicketStatus.resolved) return false;
    final resolvedAt = ticket?.resolvedAt;
    if (resolvedAt == null) return true;
    final elapsed = DateTime.now().toUtc().difference(resolvedAt.toUtc());
    return elapsed.inHours < 48;
  }

  int? get _reopenHoursRemaining {
    final resolvedAt = ticket?.resolvedAt;
    if (resolvedAt == null) return null;
    final elapsed = DateTime.now().toUtc().difference(resolvedAt.toUtc());
    final remaining = 48 - elapsed.inHours;
    return remaining > 0 ? remaining : 0;
  }

  @override
  void initState() {
    super.initState();
    load();
  }

  Future<void> load() async {
    setState(() => loading = true);
    try {
      final service = widget.state.reporterService;
      final details = await service.getTicket(widget.ticketId);
      final results = await Future.wait<Object>([
        service.getComments(widget.ticketId),
        service.getHistory(widget.ticketId),
        service.getAttachments(widget.ticketId),
      ]);
      if (mounted) {
        setState(() {
          ticket = details;
          comments = results[0] as List<TicketComment>;
          history = results[1] as List<TicketHistoryItem>;
          attachments = results[2] as List<TicketAttachment>;
        });
      }
    } on DioException catch (error) {
      _showError(error);
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  Future<void> sendComment() async {
    if (comment.text.trim().isEmpty) return;
    setState(() => sendingComment = true);
    try {
      await widget.state.reporterService.addPublicComment(
        widget.ticketId,
        comment.text.trim(),
      );
      comment.clear();
      await load();
    } on DioException catch (error) {
      _showError(error);
    } finally {
      if (mounted) setState(() => sendingComment = false);
    }
  }

  Future<void> requestReopen() async {
    final reason = TextEditingController();
    try {
      final confirmed = await showDialog<bool>(
        context: context,
        builder: (_) => AlertDialog(
          title: const Text('Request reopening'),
          content: TextField(
            controller: reason,
            maxLines: 3,
            decoration: const InputDecoration(
              hintText: 'Explain why the issue is not resolved',
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(context, false),
              child: const Text('Cancel'),
            ),
            FilledButton(
              onPressed: () => Navigator.pop(context, true),
              child: const Text('Submit'),
            ),
          ],
        ),
      );
      if (confirmed != true || reason.text.trim().isEmpty) return;
      await widget.state.reporterService.requestReopen(
        widget.ticketId,
        reason.text.trim(),
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Reopening request submitted')),
      );
      await load();
    } on DioException catch (error) {
      _showError(error);
    } finally {
      reason.dispose();
    }
  }

  void _showError(DioException error) {
    if (!mounted) return;
    ScaffoldMessenger.of(
      context,
    ).showSnackBar(SnackBar(content: Text(ErrorMessageMapper.fromDio(error))));
  }

  @override
  void dispose() {
    comment.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: const Color(0xFFF8FAFC),
      appBar: AppBar(
        title: Text(
          ticket != null ? '#${ticket!.ticketNumber}' : 'Ticket Details',
          style: const TextStyle(
            color: Color(0xFF0F172A),
            fontWeight: FontWeight.w700,
            fontSize: 17,
            fontFamily: 'monospace',
          ),
        ),
        foregroundColor: const Color(0xFF0F172A),
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(1),
          child: Container(color: const Color(0xFFE2E8F0), height: 1),
        ),
      ),
      body: loading
          ? const Center(child: CircularProgressIndicator())
          : ticket == null
          ? const Center(child: Text('Ticket unavailable'))
          : RefreshIndicator(
              onRefresh: load,
              child: ListView(
                padding: const EdgeInsets.fromLTRB(18, 20, 18, 36),
                children: [
                  Container(
                    padding: const EdgeInsets.all(22),
                    decoration: BoxDecoration(
                      gradient: const LinearGradient(
                        begin: Alignment.topLeft,
                        end: Alignment.bottomRight,
                        colors: [
                          Color(0xFF155EEF),
                          Color(0xFF3446B5),
                          Color(0xFF312E81),
                        ],
                      ),
                      borderRadius: BorderRadius.circular(24),
                      boxShadow: const [
                        BoxShadow(
                          color: Color(0x33155EEF),
                          blurRadius: 22,
                          offset: Offset(0, 10),
                        ),
                      ],
                    ),
                    child: Stack(
                      clipBehavior: Clip.hardEdge,
                      children: [
                        Positioned(
                          right: -40,
                          top: -60,
                          child: _detailOrb(size: 150),
                        ),
                        Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Row(
                              children: [
                                const Icon(
                                  Icons.confirmation_number_outlined,
                                  color: Colors.white,
                                  size: 17,
                                ),
                                const SizedBox(width: 8),
                                Text(
                                  ticket!.ticketNumber,
                                  style: TextStyle(
                                    color: Colors.white.withValues(alpha: 0.88),
                                    fontSize: 13,
                                    fontWeight: FontWeight.w700,
                                    letterSpacing: 0.4,
                                  ),
                                ),
                              ],
                            ),
                            const SizedBox(height: 14),
                            Text(
                              ticket!.title,
                              style: const TextStyle(
                                color: Colors.white,
                                fontSize: 24,
                                fontWeight: FontWeight.w800,
                                height: 1.2,
                              ),
                            ),
                            const SizedBox(height: 16),
                            Row(
                              children: [
                                Icon(
                                  Icons.schedule_rounded,
                                  size: 16,
                                  color: Colors.white.withValues(alpha: 0.8),
                                ),
                                const SizedBox(width: 7),
                                Text(
                                  'Reported ${DateFormatter.date(ticket!.createdAt)}',
                                  style: TextStyle(
                                    color: Colors.white.withValues(alpha: 0.84),
                                    fontSize: 12,
                                    fontWeight: FontWeight.w600,
                                  ),
                                ),
                              ],
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 14),
                  _sectionCard(
                    child: Wrap(
                      spacing: 10,
                      runSpacing: 10,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        StatusBadge(status: ticket!.status),
                        PriorityIndicator(priority: ticket!.priority),
                      ],
                    ),
                  ),
                  if (ticket!.status == TicketStatus.resolved) ...[
                    const SizedBox(height: 12),
                    if (_canReopen)
                      OutlinedButton.icon(
                        onPressed: requestReopen,
                        icon: const Icon(Icons.replay_rounded),
                        label: Text(
                          _reopenHoursRemaining != null
                              ? 'Request reopening ($_reopenHoursRemaining h left)'
                              : 'Request reopening',
                        ),
                        style: OutlinedButton.styleFrom(
                          foregroundColor: campusBlue,
                          backgroundColor: Colors.white,
                          minimumSize: const Size.fromHeight(52),
                          side: const BorderSide(color: Color(0xFFD8E4FF)),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(16),
                          ),
                        ),
                      )
                    else
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 16,
                          vertical: 12,
                        ),
                        decoration: BoxDecoration(
                          color: const Color(0xFFF3F4F6),
                          borderRadius: BorderRadius.circular(14),
                          border: Border.all(color: const Color(0xFFE5E7EB)),
                        ),
                        child: const Row(
                          children: [
                            Icon(
                              Icons.lock_clock_outlined,
                              size: 18,
                              color: Color(0xFF6B7280),
                            ),
                            SizedBox(width: 10),
                            Expanded(
                              child: Text(
                                '48-hour reopen warranty period has ended.',
                                style: TextStyle(
                                  color: Color(0xFF4B5563),
                                  fontSize: 12,
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                            ),
                          ],
                        ),
                      ),
                  ],
                  const SizedBox(height: 14),
                  _sectionCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _sectionTitle(
                          Icons.subject_rounded,
                          'Issue description',
                        ),
                        const SizedBox(height: 12),
                        Text(
                          ticket!.description,
                          style: const TextStyle(
                            color: Color(0xFF56617A),
                            height: 1.55,
                            fontSize: 14,
                          ),
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 14),
                  _sectionCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _sectionTitle(
                          Icons.timeline_rounded,
                          'Activity timeline',
                        ),
                        const SizedBox(height: 14),
                        if (history.isEmpty)
                          const Text(
                            'Updates to your report will appear here.',
                            style: TextStyle(
                              color: Color(0xFF7182A7),
                              fontSize: 13,
                            ),
                          )
                        else
                          ...history.map(_timelineItem),
                      ],
                    ),
                  ),
                  if (attachments.isNotEmpty) ...[
                    const SizedBox(height: 14),
                    _sectionCard(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          _sectionTitle(
                            Icons.attach_file_rounded,
                            'Attachments',
                          ),
                          const SizedBox(height: 12),
                          ...attachments.map(
                            (attachment) => Container(
                              margin: const EdgeInsets.only(bottom: 8),
                              padding: const EdgeInsets.all(12),
                              decoration: BoxDecoration(
                                color: const Color(0xFFF5F8FF),
                                borderRadius: BorderRadius.circular(14),
                              ),
                              child: Row(
                                children: [
                                  const Icon(
                                    Icons.insert_drive_file_outlined,
                                    color: campusBlue,
                                  ),
                                  const SizedBox(width: 10),
                                  Expanded(
                                    child: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.start,
                                      children: [
                                        Text(
                                          attachment.fileName,
                                          maxLines: 1,
                                          overflow: TextOverflow.ellipsis,
                                          style: const TextStyle(
                                            color: campusNavy,
                                            fontWeight: FontWeight.w700,
                                          ),
                                        ),
                                        const SizedBox(height: 3),
                                        Text(
                                          attachment.contentType,
                                          style: const TextStyle(
                                            color: Color(0xFF7182A7),
                                            fontSize: 11,
                                          ),
                                        ),
                                      ],
                                    ),
                                  ),
                                ],
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                  const SizedBox(height: 14),
                  _sectionCard(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        _sectionTitle(
                          Icons.chat_bubble_outline_rounded,
                          'Conversation',
                        ),
                        const SizedBox(height: 12),
                        if (comments.isEmpty)
                          const Padding(
                            padding: EdgeInsets.only(bottom: 12),
                            child: Text(
                              'No comments yet. Add a message if you have more details to share.',
                              style: TextStyle(
                                color: Color(0xFF7182A7),
                                fontSize: 13,
                                height: 1.4,
                              ),
                            ),
                          ),
                        ...comments.map(_commentCard),
                        Row(
                          crossAxisAlignment: CrossAxisAlignment.end,
                          children: [
                            Expanded(
                              child: TextField(
                                controller: comment,
                                minLines: 1,
                                maxLines: 4,
                                decoration: InputDecoration(
                                  hintText: 'Write a comment...',
                                  filled: true,
                                  fillColor: const Color(0xFFF5F8FF),
                                  contentPadding: const EdgeInsets.symmetric(
                                    horizontal: 14,
                                    vertical: 12,
                                  ),
                                  border: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(16),
                                    borderSide: BorderSide.none,
                                  ),
                                ),
                              ),
                            ),
                            const SizedBox(width: 8),
                            SizedBox(
                              width: 48,
                              height: 48,
                              child: FilledButton(
                                onPressed: sendingComment ? null : sendComment,
                                style: FilledButton.styleFrom(
                                  padding: EdgeInsets.zero,
                                  backgroundColor: campusBlue,
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(15),
                                  ),
                                ),
                                child: sendingComment
                                    ? const SizedBox.square(
                                        dimension: 18,
                                        child: CircularProgressIndicator(
                                          strokeWidth: 2,
                                          color: Colors.white,
                                        ),
                                      )
                                    : const Icon(Icons.send_rounded, size: 20),
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
    );
  }

  Widget _sectionCard({required Widget child}) => Container(
    width: double.infinity,
    padding: const EdgeInsets.all(18),
    decoration: BoxDecoration(
      color: Colors.white,
      borderRadius: BorderRadius.circular(20),
      border: Border.all(color: const Color(0xFFE8EDFA)),
      boxShadow: const [
        BoxShadow(
          color: Color(0x0D183B70),
          blurRadius: 16,
          offset: Offset(0, 6),
        ),
      ],
    ),
    child: child,
  );

  Widget _sectionTitle(IconData icon, String title) => Row(
    children: [
      Container(
        width: 34,
        height: 34,
        decoration: BoxDecoration(
          color: const Color(0xFFEAF1FF),
          borderRadius: BorderRadius.circular(11),
        ),
        child: Icon(icon, color: campusBlue, size: 19),
      ),
      const SizedBox(width: 10),
      Text(
        title,
        style: const TextStyle(
          color: campusNavy,
          fontSize: 16,
          fontWeight: FontWeight.w800,
        ),
      ),
    ],
  );

  Widget _timelineItem(TicketHistoryItem item) => Padding(
    padding: const EdgeInsets.only(bottom: 14),
    child: Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Container(
          margin: const EdgeInsets.only(top: 4),
          width: 10,
          height: 10,
          decoration: const BoxDecoration(
            color: campusBlue,
            shape: BoxShape.circle,
          ),
        ),
        const SizedBox(width: 12),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                item.description ?? item.eventType,
                style: const TextStyle(
                  color: campusNavy,
                  fontSize: 13,
                  fontWeight: FontWeight.w700,
                ),
              ),
              const SizedBox(height: 4),
              Text(
                DateFormatter.dateTime(item.createdAt),
                style: const TextStyle(
                  color: Color(0xFF7182A7),
                  fontSize: 11,
                ),
              ),
            ],
          ),
        ),
      ],
    ),
  );

  Widget _commentCard(TicketComment item) => Container(
    width: double.infinity,
    margin: const EdgeInsets.only(bottom: 10),
    padding: const EdgeInsets.all(13),
    decoration: BoxDecoration(
      color: const Color(0xFFF5F8FF),
      borderRadius: BorderRadius.circular(15),
    ),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          item.content,
          style: const TextStyle(
            color: Color(0xFF344054),
            fontSize: 13,
            height: 1.4,
          ),
        ),
        const SizedBox(height: 7),
        Text(
          DateFormatter.dateTime(item.createdAt),
          style: const TextStyle(
            color: Color(0xFF7182A7),
            fontSize: 11,
          ),
        ),
      ],
    ),
  );
}

Widget _detailOrb({required double size}) => Container(
  width: size,
  height: size,
  decoration: BoxDecoration(
    shape: BoxShape.circle,
    color: Colors.white.withValues(alpha: 0.06),
  ),
);

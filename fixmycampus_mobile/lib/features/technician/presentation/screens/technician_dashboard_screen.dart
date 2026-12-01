import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/utils/date_formatter.dart';
import '../../../../core/utils/error_message_mapper.dart';
import '../../../auth/application/auth_provider.dart';
import '../../../../shared/widgets/confirmation_dialog.dart';
import '../../../../shared/widgets/empty_state_view.dart';
import '../../../../shared/widgets/error_state_view.dart';
import '../../../../shared/widgets/location_card.dart';
import '../../../../shared/widgets/priority_indicator.dart';
import '../../../../shared/widgets/status_badge.dart';
import '../../../notifications/presentation/notifications_screen.dart';
import '../../../reporter/data/models/reporter_ticket_models.dart';
import '../../../reporter/presentation/screens/reporter_profile_screen.dart';
import '../../data/models/technician_models.dart';

class TechnicianDashboardScreen extends StatefulWidget {
  const TechnicianDashboardScreen({super.key, required this.state});
  final AppState state;

  @override
  State<TechnicianDashboardScreen> createState() =>
      _TechnicianDashboardScreenState();
}

class _TechnicianDashboardScreenState extends State<TechnicianDashboardScreen> {
  int tab = 0;
  int unreadNotificationCount = 0;
  final jobsKey = GlobalKey<_TechnicianJobsState>();

  @override
  void initState() {
    super.initState();
    _loadUnreadNotificationCount();
  }

  Future<void> _loadUnreadNotificationCount() async {
    try {
      final count = await widget.state.notificationService.getUnreadCount();
      if (mounted) setState(() => unreadNotificationCount = count);
    } catch (_) {
      // Notification count fails silently without disrupting the dashboard
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(1),
          child: Container(color: AppColors.border, height: 1),
        ),
        title: Row(
          children: [
            Container(
              width: 34,
              height: 34,
              decoration: BoxDecoration(
                color: const Color(0xFFEEF2FF),
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: const Color(0xFFE0E7FF)),
              ),
              child: const Icon(
                Icons.build_rounded,
                color: AppColors.secondary,
                size: 20,
              ),
            ),
            const SizedBox(width: 10),
            Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                const Text(
                  'FixMyCampus',
                  style: TextStyle(
                    color: AppColors.text,
                    fontWeight: FontWeight.w800,
                    fontSize: 17,
                    letterSpacing: -0.3,
                  ),
                ),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
                  decoration: BoxDecoration(
                    color: const Color(0xFFEEF2FF),
                    borderRadius: BorderRadius.circular(4),
                  ),
                  child: const Text(
                    'TECHNICIAN',
                    style: TextStyle(
                      color: AppColors.secondary,
                      fontSize: 8.5,
                      fontWeight: FontWeight.w700,
                      letterSpacing: 0.8,
                    ),
                  ),
                ),
              ],
            ),
          ],
        ),
        actions: [
          IconButton(
            tooltip: 'Notifications',
            onPressed: () async {
              await Navigator.of(context).push(
                MaterialPageRoute(
                  builder: (_) => NotificationsScreen(state: widget.state),
                ),
              );
              await _loadUnreadNotificationCount();
            },
            icon: Stack(
              clipBehavior: Clip.none,
              children: [
                const Icon(
                  Icons.notifications_none_rounded,
                  color: AppColors.secondaryText,
                  size: 22,
                ),
                if (unreadNotificationCount > 0)
                  Positioned(
                    top: -5,
                    right: -7,
                    child: Container(
                      constraints: const BoxConstraints(
                        minWidth: 16,
                        minHeight: 16,
                      ),
                      padding: const EdgeInsets.symmetric(horizontal: 4),
                      decoration: BoxDecoration(
                        color: AppColors.error,
                        borderRadius: BorderRadius.circular(10),
                        border: Border.all(color: Colors.white, width: 1.5),
                      ),
                      child: Center(
                        child: Text(
                          unreadNotificationCount > 99
                              ? '99+'
                              : '$unreadNotificationCount',
                          style: const TextStyle(
                            color: Colors.white,
                            fontSize: 9,
                            fontWeight: FontWeight.w800,
                          ),
                        ),
                      ),
                    ),
                  ),
              ],
            ),
            style: IconButton.styleFrom(
              backgroundColor: const Color(0xFFF1F5F9),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(8),
              ),
            ),
          ),
          const SizedBox(width: 6),
          IconButton(
            tooltip: 'Sign out',
            onPressed: () async {
              final confirmed = await showConfirmationDialog(
                context,
                title: 'Sign out',
                message: 'Are you sure you want to sign out of FixMyCampus?',
                confirmLabel: 'Sign out',
              );
              if (confirmed) widget.state.logout();
            },
            icon: const Icon(
              Icons.logout_rounded,
              color: AppColors.secondaryText,
              size: 20,
            ),
            style: IconButton.styleFrom(
              backgroundColor: const Color(0xFFF1F5F9),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(8),
              ),
            ),
          ),
          const SizedBox(width: 14),
        ],
      ),
      body: tab == 0
          ? TechnicianJobs(key: jobsKey, state: widget.state)
          : ReporterProfileScreen(state: widget.state),
      bottomNavigationBar: Container(
        decoration: const BoxDecoration(
          color: Colors.white,
          border: Border(top: BorderSide(color: AppColors.border)),
        ),
        child: NavigationBar(
          selectedIndex: tab,
          onDestinationSelected: (value) => setState(() => tab = value),
          backgroundColor: Colors.white,
          elevation: 0,
          indicatorColor: const Color(0xFFEEF2FF),
          destinations: const [
            NavigationDestination(
              icon: Icon(Icons.handyman_outlined, color: AppColors.secondaryText),
              selectedIcon: Icon(Icons.handyman_rounded, color: AppColors.secondary),
              label: 'Workboard',
            ),
            NavigationDestination(
              icon: Icon(Icons.person_outline_rounded, color: AppColors.secondaryText),
              selectedIcon: Icon(Icons.person_rounded, color: AppColors.secondary),
              label: 'Profile',
            ),
          ],
        ),
      ),
    );
  }
}

class TechnicianJobs extends StatefulWidget {
  const TechnicianJobs({super.key, required this.state});
  final AppState state;

  @override
  State<TechnicianJobs> createState() => _TechnicianJobsState();
}

class _TechnicianJobsState extends State<TechnicianJobs> {
  List<TechnicianAssignment> jobs = [];
  TechnicianDashboardData? dashboardData;
  bool loading = true;
  String? error;
  int activeFilterIndex = 0; // 0: All, 1: Assigned, 2: In Progress, 3: On Hold

  @override
  void initState() {
    super.initState();
    load();
  }

  Future<void> load() async {
    setState(() {
      loading = true;
      error = null;
    });
    try {
      final results = await Future.wait([
        widget.state.technicianService.getAssignments(),
        widget.state.technicianService.getDashboard().catchError((_) => const TechnicianDashboardData(
              activeAssignmentsCount: 0,
              criticalCount: 0,
              highCount: 0,
              inProgressCount: 0,
              onHoldCount: 0,
              pendingVerificationCount: 0,
            )),
      ]);

      if (mounted) {
        final assignments = results[0] as List<TechnicianAssignment>;
        final sorted = assignments.toList()
          ..sort(
            (left, right) => right.priority.index.compareTo(left.priority.index),
          );
        setState(() {
          jobs = sorted;
          dashboardData = results[1] as TechnicianDashboardData;
        });
      }
    } on DioException catch (exception) {
      if (mounted) error = ErrorMessageMapper.fromDio(exception);
    } catch (e) {
      if (mounted) error = 'Could not load technician jobs: $e';
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  List<TechnicianAssignment> get filteredJobs {
    if (activeFilterIndex == 0) return jobs;
    if (activeFilterIndex == 1) {
      return jobs.where((j) => j.ticketStatus == TicketStatus.assigned).toList();
    }
    if (activeFilterIndex == 2) {
      return jobs.where((j) => j.ticketStatus == TicketStatus.inProgress).toList();
    }
    if (activeFilterIndex == 3) {
      return jobs.where((j) => j.ticketStatus == TicketStatus.onHold).toList();
    }
    return jobs;
  }

  @override
  Widget build(BuildContext context) {
    final displayName = widget.state.session?.displayName ?? 'there';
    final firstName = displayName.split(' ').first;

    // Derive metrics if dashboard API counts are zero
    final activeCount = dashboardData != null && dashboardData!.activeAssignmentsCount > 0
        ? dashboardData!.activeAssignmentsCount
        : jobs.length;
    final inProgressCount = dashboardData != null && dashboardData!.inProgressCount > 0
        ? dashboardData!.inProgressCount
        : jobs.where((j) => j.ticketStatus == TicketStatus.inProgress).length;
    final onHoldCount = dashboardData != null && dashboardData!.onHoldCount > 0
        ? dashboardData!.onHoldCount
        : jobs.where((j) => j.ticketStatus == TicketStatus.onHold).length;
    final urgentCount = dashboardData != null && (dashboardData!.criticalCount + dashboardData!.highCount) > 0
        ? dashboardData!.criticalCount + dashboardData!.highCount
        : jobs.where((j) => j.priority == TicketPriority.critical || j.priority == TicketPriority.high).length;

    return RefreshIndicator(
      onRefresh: load,
      color: AppColors.secondary,
      backgroundColor: Colors.white,
      child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 20, 16, 100),
        children: [
          // ── Web-Style Welcome Header ──────────────────────────────────────
          Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Field Workboard — $firstName',
                style: const TextStyle(
                  color: AppColors.text,
                  fontSize: 22,
                  fontWeight: FontWeight.w700,
                  letterSpacing: -0.4,
                ),
              ),
              const SizedBox(height: 3),
              const Text(
                'Inspect active dispatches, log repair hours, and submit completion reports.',
                style: TextStyle(
                  color: AppColors.secondaryText,
                  fontSize: 13,
                  height: 1.4,
                ),
              ),
            ],
          ),
          const SizedBox(height: 18),

          // ── Web-Style KPI Metric Grid (2x2) ──────────────────────────────
          Row(
            children: [
              Expanded(
                child: _metricCard(
                  title: 'ACTIVE WORK',
                  value: '$activeCount',
                  hint: 'In your queue',
                  icon: Icons.assignment_outlined,
                  iconColor: const Color(0xFF2563EB),
                  iconBg: const Color(0xFFEFF6FF),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _metricCard(
                  title: 'IN PROGRESS',
                  value: '$inProgressCount',
                  hint: 'Active on-site',
                  icon: Icons.play_arrow_outlined,
                  iconColor: const Color(0xFF4F46E5),
                  iconBg: const Color(0xFFEEF2FF),
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: _metricCard(
                  title: 'ON HOLD',
                  value: '$onHoldCount',
                  hint: 'Awaiting parts',
                  icon: Icons.pause_circle_outline_rounded,
                  iconColor: const Color(0xFFCA8A04),
                  iconBg: const Color(0xFFFEFCE8),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _metricCard(
                  title: 'URGENT DISPATCH',
                  value: '$urgentCount',
                  hint: 'Critical & High',
                  icon: Icons.warning_amber_rounded,
                  iconColor: const Color(0xFFDC2626),
                  iconBg: const Color(0xFFFEF2F2),
                ),
              ),
            ],
          ),
          const SizedBox(height: 24),

          // ── Status Filter Bar ─────────────────────────────────────────────
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            crossAxisAlignment: CrossAxisAlignment.center,
            children: [
              const Text(
                'Work Queue',
                style: TextStyle(
                  color: AppColors.text,
                  fontSize: 18,
                  fontWeight: FontWeight.w700,
                  letterSpacing: -0.3,
                ),
              ),
              if (!loading && error == null)
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 3),
                  decoration: BoxDecoration(
                    color: const Color(0xFFEEF2FF),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: const Color(0xFFE0E7FF)),
                  ),
                  child: Text(
                    '${filteredJobs.length} of ${jobs.length}',
                    style: const TextStyle(
                      color: AppColors.secondary,
                      fontSize: 11,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
            ],
          ),
          const SizedBox(height: 12),

          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            clipBehavior: Clip.none,
            child: Row(
              children: [
                _filterChip(label: 'All', index: 0, count: jobs.length),
                const SizedBox(width: 8),
                _filterChip(
                  label: 'Assigned',
                  index: 1,
                  count: jobs.where((j) => j.ticketStatus == TicketStatus.assigned).length,
                ),
                const SizedBox(width: 8),
                _filterChip(
                  label: 'In Progress',
                  index: 2,
                  count: inProgressCount,
                ),
                const SizedBox(width: 8),
                _filterChip(
                  label: 'On Hold',
                  index: 3,
                  count: onHoldCount,
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),

          // ── Job Cards / Empty / Error State ──────────────────────────────
          if (loading)
            const Padding(
              padding: EdgeInsets.symmetric(vertical: 48),
              child: Center(
                child: CircularProgressIndicator(
                  strokeWidth: 2.5,
                  color: AppColors.secondary,
                ),
              ),
            )
          else if (error != null)
            ErrorStateView(
              message: error!,
              onRetry: load,
            )
          else if (filteredJobs.isEmpty)
            EmptyStateView(
              icon: Icons.check_circle_outline_rounded,
              title: activeFilterIndex == 0 ? 'Queue Clear' : 'No jobs in this status',
              message: activeFilterIndex == 0
                  ? 'All dispatches have been resolved. Great job!'
                  : 'Try selecting a different status filter above.',
            )
          else
            ...filteredJobs.map((job) => _webStyleJobCard(context, job)),
        ],
      ),
    );
  }

  Widget _metricCard({
    required String title,
    required String value,
    required String hint,
    required IconData icon,
    required Color iconColor,
    required Color iconBg,
  }) {
    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: AppColors.border),
        boxShadow: const [
          BoxShadow(
            color: Color(0x0A000000),
            blurRadius: 4,
            offset: Offset(0, 1),
          ),
        ],
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(
                title,
                style: const TextStyle(
                  color: AppColors.secondaryText,
                  fontSize: 10,
                  fontWeight: FontWeight.w700,
                  letterSpacing: 0.5,
                ),
              ),
              Container(
                width: 28,
                height: 28,
                decoration: BoxDecoration(
                  color: iconBg,
                  borderRadius: BorderRadius.circular(6),
                ),
                child: Icon(icon, color: iconColor, size: 16),
              ),
            ],
          ),
          const SizedBox(height: 8),
          Text(
            value,
            style: const TextStyle(
              color: AppColors.text,
              fontSize: 22,
              fontWeight: FontWeight.w800,
              letterSpacing: -0.5,
            ),
          ),
          const SizedBox(height: 2),
          Text(
            hint,
            style: const TextStyle(
              color: AppColors.subtleText,
              fontSize: 11,
              fontWeight: FontWeight.w500,
            ),
          ),
        ],
      ),
    );
  }

  Widget _filterChip({
    required String label,
    required int index,
    required int count,
  }) {
    final isSelected = activeFilterIndex == index;
    return GestureDetector(
      onTap: () => setState(() => activeFilterIndex = index),
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 150),
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
        decoration: BoxDecoration(
          color: isSelected ? AppColors.secondary : Colors.white,
          borderRadius: BorderRadius.circular(20),
          border: Border.all(
            color: isSelected ? AppColors.secondary : AppColors.border,
          ),
          boxShadow: isSelected
              ? const [
                  BoxShadow(
                    color: Color(0x334F46E5),
                    blurRadius: 6,
                    offset: Offset(0, 2),
                  ),
                ]
              : null,
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(
              label,
              style: TextStyle(
                color: isSelected ? Colors.white : AppColors.secondaryText,
                fontSize: 12,
                fontWeight: isSelected ? FontWeight.w700 : FontWeight.w600,
              ),
            ),
            if (count > 0) ...[
              const SizedBox(width: 6),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 1),
                decoration: BoxDecoration(
                  color: isSelected
                      ? Colors.white.withValues(alpha: 0.22)
                      : const Color(0xFFF1F5F9),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Text(
                  '$count',
                  style: TextStyle(
                    color: isSelected ? Colors.white : AppColors.secondaryText,
                    fontSize: 10,
                    fontWeight: FontWeight.w700,
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _webStyleJobCard(BuildContext context, TechnicianAssignment job) {
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        border: Border.all(color: AppColors.border),
        boxShadow: const [
          BoxShadow(
            color: Color(0x08000000),
            blurRadius: 4,
            offset: Offset(0, 1),
          ),
        ],
      ),
      child: Material(
        color: Colors.transparent,
        borderRadius: BorderRadius.circular(12),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          onTap: () async {
            await Navigator.of(context).push(
              MaterialPageRoute(
                builder: (_) => TechnicianJobDetail(state: widget.state, job: job),
              ),
            );
            load();
          },
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // ── Top Row: Monospace Ticket # + Date ─────────────────────
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    Text(
                      '#${job.ticketNumber}',
                      style: const TextStyle(
                        fontFamily: 'monospace',
                        color: AppColors.primary,
                        fontSize: 12,
                        fontWeight: FontWeight.w700,
                        letterSpacing: 0.3,
                      ),
                    ),
                    Row(
                      children: [
                        const Icon(
                          Icons.calendar_today_rounded,
                          size: 13,
                          color: AppColors.subtleText,
                        ),
                        const SizedBox(width: 4),
                        Text(
                          DateFormatter.date(job.assignedAt),
                          style: const TextStyle(
                            color: AppColors.secondaryText,
                            fontSize: 11,
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
                const SizedBox(height: 8),

                // ── Title ──────────────────────────────────────────────────
                Text(
                  job.title,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    color: AppColors.text,
                    fontSize: 15,
                    fontWeight: FontWeight.w700,
                    letterSpacing: -0.2,
                    height: 1.3,
                  ),
                ),
                const SizedBox(height: 8),

                // ── Location Tag ───────────────────────────────────────────
                Row(
                  children: [
                    const Icon(
                      Icons.location_on_outlined,
                      size: 14,
                      color: AppColors.secondaryText,
                    ),
                    const SizedBox(width: 4),
                    Expanded(
                      child: Text(
                        '${job.campusName} • ${job.buildingName} • Room ${job.room ?? 'N/A'}',
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                          color: AppColors.secondaryText,
                          fontSize: 12,
                          fontWeight: FontWeight.w500,
                        ),
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 12),

                // ── Divider ────────────────────────────────────────────────
                Container(height: 1, color: const Color(0xFFF1F5F9)),
                const SizedBox(height: 10),

                // ── Bottom Row: Status Badge + Priority Tag + Chevron ──────
                Row(
                  children: [
                    StatusBadge(status: job.ticketStatus),
                    const SizedBox(width: 8),
                    PriorityIndicator(priority: job.priority),
                    const Spacer(),
                    const Icon(
                      Icons.arrow_forward_ios_rounded,
                      size: 13,
                      color: AppColors.subtleText,
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class TechnicianJobDetail extends StatefulWidget {
  const TechnicianJobDetail({
    super.key,
    required this.state,
    required this.job,
  });
  final AppState state;
  final TechnicianAssignment job;

  @override
  State<TechnicianJobDetail> createState() => _TechnicianJobDetailState();
}

class _TechnicianJobDetailState extends State<TechnicianJobDetail> {
  bool loading = false;
  String? error;
  TicketDetails? ticketDetails;
  bool loadingDetails = true;

  @override
  void initState() {
    super.initState();
    _loadDetails();
  }

  Future<void> _loadDetails() async {
    try {
      final details =
          await widget.state.reporterService.getTicket(widget.job.ticketId);
      if (mounted) setState(() => ticketDetails = details);
    } catch (_) {
      // Non-critical fallback
    } finally {
      if (mounted) setState(() => loadingDetails = false);
    }
  }

  Future<void> action(Future<void> Function() operation) async {
    setState(() {
      loading = true;
      error = null;
    });
    try {
      await operation();
      if (mounted) Navigator.pop(context);
    } on DioException catch (exception) {
      setState(() {
        error = ErrorMessageMapper.fromDio(exception);
      });
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  Future<void> hold() async {
    final reason = TextEditingController();
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Put Work On Hold'),
        content: TextField(
          controller: reason,
          maxLines: 3,
          decoration: const InputDecoration(hintText: 'Reason for hold (e.g. awaiting parts, access)'),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            style: FilledButton.styleFrom(backgroundColor: AppColors.warning),
            child: const Text('Confirm Hold'),
          ),
        ],
      ),
    );
    if (confirmed == true && reason.text.trim().isNotEmpty) {
      await action(() async {
        await widget.state.technicianService.putOnHold(
          widget.job.ticketId,
          reason.text.trim(),
        );
      });
    }
  }

  Future<void> workLog() async {
    final description = TextEditingController();
    final minutes = TextEditingController();
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Log Repair Work & Materials'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(
              controller: description,
              maxLines: 3,
              decoration: const InputDecoration(hintText: 'Work performed, parts used'),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: minutes,
              keyboardType: TextInputType.number,
              decoration: const InputDecoration(
                hintText: 'Time spent in minutes',
              ),
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            style: FilledButton.styleFrom(backgroundColor: AppColors.primary),
            child: const Text('Save Work Log'),
          ),
        ],
      ),
    );
    if (!mounted) return;
    if (confirmed == true && description.text.trim().isNotEmpty) {
      final spentMinutes = minutes.text.trim().isEmpty
          ? null
          : int.tryParse(minutes.text.trim());
      if (minutes.text.trim().isNotEmpty &&
          (spentMinutes == null || spentMinutes <= 0)) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Enter a valid number of minutes')),
        );
        return;
      }
      await action(
        () => widget.state.technicianService.addWorkLog(
          widget.job.ticketId,
          WorkLogRequest(
            description: description.text.trim(),
            timeSpentMinutes: spentMinutes,
          ),
        ),
      );
    }
  }

  Future<void> complete() async {
    final notes = TextEditingController();
    XFile? photo;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => StatefulBuilder(
        builder: (_, setDialogState) => AlertDialog(
          title: const Text('Submit Work Order Completion'),
          content: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextField(
                controller: notes,
                maxLines: 4,
                decoration: const InputDecoration(
                  hintText: 'Resolution summary & notes',
                ),
              ),
              const SizedBox(height: 12),
              OutlinedButton.icon(
                onPressed: () async {
                  final source = await showModalBottomSheet<ImageSource>(
                    context: context,
                    builder: (sheetContext) => SafeArea(
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          ListTile(
                            leading: const Icon(Icons.camera_alt_outlined, color: AppColors.primary),
                            title: const Text('Take photo with camera'),
                            onTap: () =>
                                Navigator.pop(sheetContext, ImageSource.camera),
                          ),
                          ListTile(
                            leading: const Icon(Icons.photo_library_outlined, color: AppColors.primary),
                            title: const Text('Choose from gallery'),
                            onTap: () => Navigator.pop(
                              sheetContext,
                              ImageSource.gallery,
                            ),
                          ),
                        ],
                      ),
                    ),
                  );
                  if (source != null) {
                    final file = await ImagePicker().pickImage(
                      source: source,
                      imageQuality: 75,
                    );
                    if (file != null) setDialogState(() => photo = file);
                  }
                },
                icon: const Icon(Icons.photo_camera_outlined),
                label: Text(photo == null ? 'Add Repair Evidence Photo' : photo!.name),
              ),
            ],
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(dialogContext, false),
              child: const Text('Cancel'),
            ),
            FilledButton(
              onPressed: () => Navigator.pop(dialogContext, true),
              style: FilledButton.styleFrom(backgroundColor: AppColors.success),
              child: const Text('Submit Completion'),
            ),
          ],
        ),
      ),
    );
    if (confirmed != true) return;
    await action(() async {
      List<String> attachmentIds = [];
      if (photo != null) {
        final bytes = await photo!.readAsBytes();
        final attachment = await widget.state.technicianService
            .uploadCompletionEvidence(
              widget.job.ticketId,
              bytes,
              fileName: photo!.name,
              contentType: _contentType(photo!.name),
            );
        attachmentIds.add(attachment.id);
      }
      await widget.state.technicianService.submitCompletion(
        widget.job.ticketId,
        CompletionRequest(
          completionNotes: notes.text.trim().isEmpty ? null : notes.text.trim(),
          attachmentIds: attachmentIds,
        ),
      );
    });
  }

  String _contentType(String fileName) {
    final extension = fileName.split('.').last.toLowerCase();
    return switch (extension) {
      'png' => 'image/png',
      'webp' => 'image/webp',
      _ => 'image/jpeg',
    };
  }

  @override
  Widget build(BuildContext context) {
    final job = widget.job;
    return Scaffold(
      backgroundColor: AppColors.background,
      appBar: AppBar(
        title: Text(
          '#${job.ticketNumber}',
          style: const TextStyle(
            color: AppColors.text,
            fontWeight: FontWeight.w700,
            fontSize: 17,
            fontFamily: 'monospace',
          ),
        ),
        foregroundColor: AppColors.text,
        backgroundColor: Colors.white,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(1),
          child: Container(color: AppColors.border, height: 1),
        ),
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // ── Status & Priority Header Card ─────────────────────────────────
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(12),
              border: Border.all(color: AppColors.border),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  mainAxisAlignment: MainAxisAlignment.spaceBetween,
                  children: [
                    StatusBadge(status: job.ticketStatus),
                    PriorityIndicator(priority: job.priority),
                  ],
                ),
                const SizedBox(height: 12),
                Text(
                  job.title,
                  style: const TextStyle(
                    color: AppColors.text,
                    fontSize: 20,
                    fontWeight: FontWeight.w800,
                    letterSpacing: -0.3,
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 14),

          // ── Location Details ──────────────────────────────────────────────
          LocationCard(
            campus: job.campusName,
            building: job.buildingName,
            room: job.room,
          ),
          const SizedBox(height: 14),

          // ── Problem Description ───────────────────────────────────────────
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(12),
              border: Border.all(color: AppColors.border),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Row(
                  children: [
                    Icon(
                      Icons.description_outlined,
                      size: 18,
                      color: AppColors.primary,
                    ),
                    SizedBox(width: 8),
                    Text(
                      'Issue Description',
                      style: TextStyle(
                        color: AppColors.text,
                        fontWeight: FontWeight.w700,
                        fontSize: 15,
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),
                loadingDetails
                    ? const Padding(
                        padding: EdgeInsets.symmetric(vertical: 8),
                        child: Center(
                          child: SizedBox(
                            width: 18,
                            height: 18,
                            child: CircularProgressIndicator(strokeWidth: 2),
                          ),
                        ),
                      )
                    : Text(
                        ticketDetails?.description ??
                            'No description provided.',
                        style: const TextStyle(
                          color: AppColors.secondaryText,
                          height: 1.45,
                          fontSize: 14,
                        ),
                      ),
              ],
            ),
          ),
          if (error != null) ...[
            const SizedBox(height: 12),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: AppColors.errorBg,
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: const Color(0xFFFECACA)),
              ),
              child: Text(
                error!,
                style: const TextStyle(
                  color: AppColors.error,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ),
          ],
          const SizedBox(height: 20),

          // ── Action Buttons matching Web ───────────────────────────────────
          Wrap(
            spacing: 10,
            runSpacing: 10,
            children: [
              if (job.ticketStatus == TicketStatus.assigned)
                FilledButton.icon(
                  onPressed: loading
                      ? null
                      : () => action(
                            () => widget.state.technicianService.startWork(
                              job.ticketId,
                            ),
                          ),
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.primary,
                    padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
                  ),
                  icon: const Icon(Icons.play_arrow_rounded),
                  label: const Text('Start Work Order'),
                ),
              if (job.ticketStatus == TicketStatus.inProgress) ...[
                OutlinedButton.icon(
                  onPressed: loading ? null : hold,
                  style: OutlinedButton.styleFrom(
                    foregroundColor: AppColors.warning,
                    side: const BorderSide(color: AppColors.warning),
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                  ),
                  icon: const Icon(Icons.pause_rounded),
                  label: const Text('Place On Hold'),
                ),
                OutlinedButton.icon(
                  onPressed: loading ? null : workLog,
                  style: OutlinedButton.styleFrom(
                    foregroundColor: AppColors.text,
                    side: const BorderSide(color: AppColors.border),
                    padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                  ),
                  icon: const Icon(Icons.timer_outlined),
                  label: const Text('Log Hours'),
                ),
                FilledButton.icon(
                  onPressed: loading ? null : complete,
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.success,
                    padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
                  ),
                  icon: const Icon(Icons.check_circle_outline_rounded),
                  label: const Text('Submit Completion'),
                ),
              ],
              if (job.ticketStatus == TicketStatus.onHold)
                FilledButton.icon(
                  onPressed: loading
                      ? null
                      : () => action(
                            () => widget.state.technicianService.resumeWork(
                              job.ticketId,
                            ),
                          ),
                  style: FilledButton.styleFrom(
                    backgroundColor: AppColors.secondary,
                    padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
                  ),
                  icon: const Icon(Icons.replay_rounded),
                  label: const Text('Resume Work Order'),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

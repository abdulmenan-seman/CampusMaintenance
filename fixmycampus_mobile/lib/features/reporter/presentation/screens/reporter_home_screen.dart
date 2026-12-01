import 'package:dio/dio.dart';
import 'package:flutter/material.dart';

import '../../../auth/application/auth_provider.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/utils/date_formatter.dart';
import '../../../../core/utils/error_message_mapper.dart';
import '../../../../shared/widgets/confirmation_dialog.dart';
import '../../../../shared/widgets/empty_state_view.dart';
import '../../../../shared/widgets/error_state_view.dart';
import '../../../../shared/widgets/priority_indicator.dart';
import '../../../../shared/widgets/status_badge.dart';
import '../../data/models/reporter_ticket_models.dart';
import '../../../notifications/presentation/notifications_screen.dart';
import 'reporter_profile_screen.dart';
import 'submit_ticket_screen.dart';
import 'ticket_detail_screen.dart';

class ReporterHomeScreen extends StatefulWidget {
  const ReporterHomeScreen({super.key, required this.state});
  final AppState state;

  @override
  State<ReporterHomeScreen> createState() => _ReporterHomeScreenState();
}

class _ReporterHomeScreenState extends State<ReporterHomeScreen> {
  int tab = 0;
  int unreadNotificationCount = 0;
  final homeKey = GlobalKey<_ReporterHomeState>();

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
                color: const Color(0xFFEFF6FF),
                borderRadius: BorderRadius.circular(8),
                border: Border.all(color: const Color(0xFFDBEAFE)),
              ),
              child: const Icon(
                Icons.handyman_rounded,
                color: AppColors.primary,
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
                    color: const Color(0xFFF1F5F9),
                    borderRadius: BorderRadius.circular(4),
                  ),
                  child: const Text(
                    'REPORTER',
                    style: TextStyle(
                      color: AppColors.secondaryText,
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
          ? ReporterHome(key: homeKey, state: widget.state)
          : ReporterProfileScreen(state: widget.state),
      floatingActionButton: tab == 0
          ? FloatingActionButton.extended(
              onPressed: () async {
                final created = await Navigator.of(context).push<bool>(
                  MaterialPageRoute(
                    builder: (_) => SubmitTicketScreen(state: widget.state),
                  ),
                );
                if (created == true) {
                  homeKey.currentState?.load();
                }
              },
              backgroundColor: AppColors.primary,
              foregroundColor: Colors.white,
              elevation: 3,
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(12),
              ),
              icon: const Icon(Icons.add_rounded, size: 22),
              label: const Text(
                'Report Issue',
                style: TextStyle(
                  fontWeight: FontWeight.w700,
                  fontSize: 14,
                  letterSpacing: 0.1,
                ),
              ),
            )
          : null,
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
          indicatorColor: const Color(0xFFEFF6FF),
          destinations: const [
            NavigationDestination(
              icon: Icon(Icons.dashboard_outlined, color: AppColors.secondaryText),
              selectedIcon: Icon(Icons.dashboard_rounded, color: AppColors.primary),
              label: 'Dashboard',
            ),
            NavigationDestination(
              icon: Icon(Icons.person_outline_rounded, color: AppColors.secondaryText),
              selectedIcon: Icon(Icons.person_rounded, color: AppColors.primary),
              label: 'Profile',
            ),
          ],
        ),
      ),
    );
  }
}

class ReporterHome extends StatefulWidget {
  const ReporterHome({super.key, required this.state});
  final AppState state;

  @override
  State<ReporterHome> createState() => _ReporterHomeState();
}

class _ReporterHomeState extends State<ReporterHome> {
  List<ReporterTicket> tickets = [];
  ReporterDashboardData? dashboardData;
  bool loading = true;
  String? error;
  int activeFilterIndex = 0; // 0: All, 1: Under Review, 2: In Progress, 3: Resolved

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
      // Concurrently load dashboard metrics and full ticket list
      final results = await Future.wait([
        widget.state.reporterService.getMyTickets(),
        widget.state.reporterService.getDashboard().catchError((_) => const ReporterDashboardData(
              totalSubmitted: 0,
              awaitingReview: 0,
              inProgress: 0,
              resolved: 0,
              rejected: 0,
              unreadNotificationCount: 0,
            )),
      ]);

      if (mounted) {
        setState(() {
          tickets = results[0] as List<ReporterTicket>;
          dashboardData = results[1] as ReporterDashboardData;
        });
      }
    } on DioException catch (exception) {
      if (mounted) error = ErrorMessageMapper.fromDio(exception);
    } catch (e) {
      if (mounted) error = 'Could not load campus tickets: $e';
    } finally {
      if (mounted) setState(() => loading = false);
    }
  }

  List<ReporterTicket> get filteredTickets {
    if (activeFilterIndex == 0) return tickets;
    if (activeFilterIndex == 1) {
      return tickets
          .where((t) => t.status == TicketStatus.submitted || t.status == TicketStatus.approved)
          .toList();
    }
    if (activeFilterIndex == 2) {
      return tickets
          .where((t) =>
              t.status == TicketStatus.assigned ||
              t.status == TicketStatus.inProgress ||
              t.status == TicketStatus.onHold)
          .toList();
    }
    if (activeFilterIndex == 3) {
      return tickets.where((t) => t.status == TicketStatus.resolved).toList();
    }
    return tickets;
  }

  @override
  Widget build(BuildContext context) {
    final displayName = widget.state.session?.displayName ?? 'there';
    final firstName = displayName.split(' ').first;

    // Derive metrics directly if API dashboard numbers are empty
    final totalSubmitted = dashboardData != null && dashboardData!.totalSubmitted > 0
        ? dashboardData!.totalSubmitted
        : tickets.length;
    final awaitingReview = dashboardData != null && dashboardData!.awaitingReview > 0
        ? dashboardData!.awaitingReview
        : tickets.where((t) => t.status == TicketStatus.submitted || t.status == TicketStatus.approved).length;
    final inProgress = dashboardData != null && dashboardData!.inProgress > 0
        ? dashboardData!.inProgress
        : tickets
            .where((t) =>
                t.status == TicketStatus.assigned ||
                t.status == TicketStatus.inProgress ||
                t.status == TicketStatus.onHold)
            .length;
    final resolved = dashboardData != null && dashboardData!.resolved > 0
        ? dashboardData!.resolved
        : tickets.where((t) => t.status == TicketStatus.resolved).length;

    return RefreshIndicator(
      color: AppColors.primary,
      backgroundColor: Colors.white,
      onRefresh: load,
      child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 20, 16, 100),
        children: [
          // ── Web-Style Welcome Header ──────────────────────────────────────
          Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Welcome, $firstName',
                style: const TextStyle(
                  color: AppColors.text,
                  fontSize: 22,
                  fontWeight: FontWeight.w700,
                  letterSpacing: -0.4,
                ),
              ),
              const SizedBox(height: 3),
              const Text(
                'Track, report, and monitor university maintenance requests.',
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
                  title: 'TOTAL SUBMITTED',
                  value: '$totalSubmitted',
                  hint: 'Lifetime reported',
                  icon: Icons.assignment_outlined,
                  iconColor: const Color(0xFF2563EB),
                  iconBg: const Color(0xFFEFF6FF),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _metricCard(
                  title: 'UNDER REVIEW',
                  value: '$awaitingReview',
                  hint: 'Awaiting triage',
                  icon: Icons.hourglass_top_rounded,
                  iconColor: const Color(0xFFCA8A04),
                  iconBg: const Color(0xFFFEFCE8),
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: _metricCard(
                  title: 'IN PROGRESS',
                  value: '$inProgress',
                  hint: 'Active repairs',
                  icon: Icons.handyman_outlined,
                  iconColor: const Color(0xFF4F46E5),
                  iconBg: const Color(0xFFEEF2FF),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _metricCard(
                  title: 'RESOLVED',
                  value: '$resolved',
                  hint: 'Verified & closed',
                  icon: Icons.check_circle_outline_rounded,
                  iconColor: const Color(0xFF16A34A),
                  iconBg: const Color(0xFFF0FDF4),
                ),
              ),
            ],
          ),
          const SizedBox(height: 24),

          // ── Status Filter Pills (Matching Web Tabs) ────────────────────────
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            crossAxisAlignment: CrossAxisAlignment.center,
            children: [
              const Text(
                'My Reports',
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
                    color: const Color(0xFFEFF6FF),
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: const Color(0xFFDBEAFE)),
                  ),
                  child: Text(
                    '${filteredTickets.length} of ${tickets.length}',
                    style: const TextStyle(
                      color: AppColors.primary,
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
                _filterChip(label: 'All', index: 0, count: tickets.length),
                const SizedBox(width: 8),
                _filterChip(label: 'Under Review', index: 1, count: awaitingReview),
                const SizedBox(width: 8),
                _filterChip(label: 'In Progress', index: 2, count: inProgress),
                const SizedBox(width: 8),
                _filterChip(label: 'Resolved', index: 3, count: resolved),
              ],
            ),
          ),
          const SizedBox(height: 16),

          // ── Ticket List / Empty / Error State ─────────────────────────────
          if (loading)
            const Padding(
              padding: EdgeInsets.symmetric(vertical: 48),
              child: Center(
                child: CircularProgressIndicator(
                  strokeWidth: 2.5,
                  color: AppColors.primary,
                ),
              ),
            )
          else if (error != null)
            ErrorStateView(
              message: error!,
              onRetry: load,
            )
          else if (filteredTickets.isEmpty)
            EmptyStateView(
              icon: Icons.inbox_outlined,
              title: activeFilterIndex == 0 ? 'No tickets reported' : 'No tickets in this status',
              message: activeFilterIndex == 0
                  ? 'Tap "Report Issue" below to submit your first campus maintenance request.'
                  : 'Try selecting a different status filter above.',
            )
          else
            ...filteredTickets.map((ticket) => _webStyleTicketCard(context, ticket)),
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
          color: isSelected ? AppColors.primary : Colors.white,
          borderRadius: BorderRadius.circular(20),
          border: Border.all(
            color: isSelected ? AppColors.primary : AppColors.border,
          ),
          boxShadow: isSelected
              ? const [
                  BoxShadow(
                    color: Color(0x332563EB),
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

  Widget _webStyleTicketCard(BuildContext context, ReporterTicket ticket) {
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
                builder: (_) => TicketDetailScreen(
                  state: widget.state,
                  ticketId: ticket.id,
                ),
              ),
            );
            await load();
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
                      '#${ticket.ticketNumber}',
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
                          Icons.access_time_rounded,
                          size: 13,
                          color: AppColors.subtleText,
                        ),
                        const SizedBox(width: 4),
                        Text(
                          DateFormatter.date(ticket.createdAt),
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
                  ticket.title,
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
                if (ticket.campusName != null && ticket.campusName!.isNotEmpty) ...[
                  const SizedBox(height: 8),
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
                          ticket.campusName!,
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
                ],
                const SizedBox(height: 12),

                // ── Divider ────────────────────────────────────────────────
                Container(height: 1, color: const Color(0xFFF1F5F9)),
                const SizedBox(height: 10),

                // ── Bottom Row: Status Badge + Priority Tag + Chevron ──────
                Row(
                  children: [
                    StatusBadge(status: ticket.status),
                    const SizedBox(width: 8),
                    PriorityIndicator(priority: ticket.priority),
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

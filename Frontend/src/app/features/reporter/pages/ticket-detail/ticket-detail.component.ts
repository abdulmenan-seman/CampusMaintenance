import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import {
  RecommendedTechnicianItem,
} from '../../../../core/campus-admin/campus-admin.models';
import { CampusAdminService } from '../../../../core/campus-admin/campus-admin.service';
import {
  HoldTicketRequest,
  SubmitCompletionRequest,
  TicketCompletionItem,
} from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';
import {
  BuildingItem,
  CampusItem,
  CategoryItem,
  TicketAttachment,
  TicketComment,
  TicketDetails,
  TicketHistoryItem,
  TicketPriority,
  TicketStatus,
} from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';
import { StatusTimelineComponent } from '../../../../shared/components/status-timeline/status-timeline.component';

@Component({
  selector: 'app-ticket-detail',
  standalone: true,
  imports: [RouterLink, DatePipe, FormsModule, StatusTimelineComponent],
  templateUrl: './ticket-detail.component.html',
  styleUrl: './ticket-detail.component.scss',
})
export class TicketDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly ticketService = inject(TicketService);
  private readonly technicianService = inject(TechnicianService);
  private readonly campusAdminService = inject(CampusAdminService);
  private readonly auth = inject(AuthService);

  // Role Checks
  readonly isReporter = computed(() => {
    const u = this.auth.user();
    const t = this.ticket();
    return !!(u && t && u.userId === t.reporterId);
  });

  readonly isTechnician = computed(() => this.auth.hasAnyRole(['Technician']));

  readonly isAdmin = computed(() =>
    this.auth.hasAnyRole(['CampusAdmin', 'CentralAdmin', 'SystemAdmin'])
  );

  readonly canViewInternal = computed(() =>
    this.auth.hasAnyRole(['CampusAdmin', 'CentralAdmin', 'SystemAdmin', 'Technician'])
  );

  readonly canEdit = computed(() => {
    const t = this.ticket();
    return !!(this.isReporter() && t && t.status === 'Submitted');
  });

  // Dynamic Back Navigation
  readonly backLink = computed(() => {
    if (this.isAdmin()) return '/campus-admin/triage';
    if (this.isTechnician()) return '/technician/assignments';
    return '/reporter/tickets';
  });

  readonly backLabel = computed(() => {
    if (this.isAdmin()) return '← Back to Triage Queue';
    if (this.isTechnician()) return '← Back to My Assignments';
    return '← Back to My Tickets';
  });

  // Ticket Data Signals
  readonly ticketId = signal<string>('');
  readonly ticket = signal<TicketDetails | null>(null);
  readonly history = signal<TicketHistoryItem[]>([]);
  readonly comments = signal<TicketComment[]>([]);
  readonly attachments = signal<TicketAttachment[]>([]);
  readonly completions = signal<TicketCompletionItem[]>([]);

  // Async States
  readonly isLoading = signal<boolean>(true);
  readonly isSubmittingAction = signal<boolean>(false);
  readonly isAddingComment = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Comment Box State
  readonly newCommentContent = signal<string>('');
  readonly isInternalNote = signal<boolean>(false);

  // SLA Telemetry Signals
  readonly slaTargetHours = computed(() => {
    const t = this.ticket();
    if (!t) return 48;
    switch (t.priority) {
      case 'Critical': return 4;
      case 'High': return 24;
      case 'Medium': return 48;
      case 'Low': return 72;
      default: return 48;
    }
  });

  readonly slaDeadline = computed(() => {
    const t = this.ticket();
    if (!t || !t.createdAt) return null;
    const created = new Date(t.createdAt).getTime();
    return new Date(created + this.slaTargetHours() * 3600 * 1000);
  });

  readonly isSlaBreached = computed(() => {
    const t = this.ticket();
    const deadline = this.slaDeadline();
    if (!t || !deadline) return false;
    if (t.resolvedAtUtc) {
      return new Date(t.resolvedAtUtc).getTime() > deadline.getTime();
    }
    return Date.now() > deadline.getTime();
  });

  readonly latestAssignedTechnician = computed(() => {
    const comps = this.completions();
    if (comps.length > 0) {
      return comps[comps.length - 1].technicianName;
    }
    const assignEvent = [...this.history()]
      .reverse()
      .find((h) => h.eventType === 'Assigned' || h.eventType === 'Reassigned');
    return assignEvent?.changedByName ?? assignEvent?.description ?? null;
  });

  readonly hasPendingVerification = computed(() =>
    this.completions().some((c) => c.verificationStatus === 'Pending')
  );

  readonly hasDeclinedReopen = computed(() => {
    const hist = this.history();
    const t = this.ticket();
    if (!t || t.status !== 'Resolved') return null;
    const reopenEvents = hist.filter((h) =>
      ['ReopenRequested', 'ReopenRejected', 'Reopened'].includes(h.eventType)
    );
    if (reopenEvents.length === 0) return null;
    const latest = reopenEvents[reopenEvents.length - 1];
    return latest.eventType === 'ReopenRejected' ? latest : null;
  });

  // --- Modals: Reporter & Reopen ---
  readonly reopenModalOpen = signal<boolean>(false);
  readonly reopenReason = signal<string>('');
  readonly isSubmittingReopen = signal<boolean>(false);

  readonly isRejectReopenModalOpen = signal<boolean>(false);
  readonly rejectReopenReason = signal<string>(
    'The verified work fulfills resolution requirements. Please submit a new ticket for separate issues.'
  );
  readonly isSubmittingRejectReopen = signal<boolean>(false);

  readonly requestSupportModalOpen = signal<boolean>(false);
  readonly supportReason = signal<string>('');
  readonly isSubmittingSupport = signal<boolean>(false);

  // Edit ticket modal state (Spec §4.6)
  readonly editModalOpen = signal<boolean>(false);
  readonly isSubmittingEdit = signal<boolean>(false);
  readonly editCampuses = signal<CampusItem[]>([]);
  readonly editBuildings = signal<BuildingItem[]>([]);
  readonly editCategories = signal<CategoryItem[]>([]);
  readonly editTitle = signal<string>('');
  readonly editDescription = signal<string>('');
  readonly editCampusId = signal<string>('');
  readonly editBuildingId = signal<string>('');
  readonly editRoom = signal<string>('');
  readonly editCategoryId = signal<string>('');
  readonly editError = signal<string>('');

  // --- Modals: Technician Actions ---
  readonly holdModalOpen = signal<boolean>(false);
  readonly holdReason = signal<string>('');
  readonly completionModalOpen = signal<boolean>(false);
  readonly completionNotes = signal<string>('');

  // --- Modals: Administrator Triage & Verification Actions ---
  readonly adminRejectModalOpen = signal<boolean>(false);
  readonly adminRejectReason = signal<string>('');
  readonly dispatchModalOpen = signal<boolean>(false);
  readonly isReassignMode = signal<boolean>(false);
  readonly recommendedTechs = signal<RecommendedTechnicianItem[]>([]);
  readonly selectedTechId = signal<string>('');
  readonly currentAssigneeProfileId = signal<string>('');
  readonly dispatchReason = signal<string>('');
  readonly isLoadingTechs = signal<boolean>(false);
  readonly verifyModalOpen = signal<boolean>(false);
  readonly verifyNotes = signal<string>('');
  readonly reworkReason = signal<string>('');
  readonly isReworkMode = signal<boolean>(false);

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.errorMessage.set('Ticket ID not specified.');
      this.isLoading.set(false);
      return;
    }

    this.ticketId.set(id);
    await this.loadAllTicketData(id);
  }

  async loadAllTicketData(id: string): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const [ticket, history, comments, attachments, completions] = await Promise.all([
        this.ticketService.getTicketById(id),
        this.ticketService.getHistory(id).catch(() => []),
        this.ticketService.getComments(id).catch(() => []),
        this.ticketService.getAttachments(id).catch(() => []),
        this.technicianService.getCompletions(id).catch(() => []),
      ]);

      this.ticket.set(ticket);
      this.history.set(history);
      this.completions.set(completions);

      // Reporters only see public comments (INV-6.3), staff/admin see all
      if (this.canViewInternal()) {
        this.comments.set(comments);
      } else {
        this.comments.set(comments.filter((c) => !c.isInternal));
      }
      this.attachments.set(attachments);
    } catch {
      this.errorMessage.set('Could not load ticket details. Please verify the ID or try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  // --- Discussion & Comments ---
  async addComment(): Promise<void> {
    const content = this.newCommentContent().trim();
    if (!content || this.isAddingComment()) return;

    this.isAddingComment.set(true);
    try {
      const isInternal = this.canViewInternal() && this.isInternalNote();
      const created = await this.ticketService.addComment(this.ticketId(), content, isInternal);
      this.comments.update((list) => [...list, created]);
      this.newCommentContent.set('');
      this.isInternalNote.set(false);
    } catch {
      this.errorMessage.set('Failed to post comment. Please try again.');
    } finally {
      this.isAddingComment.set(false);
    }
  }

  // --- Technician Workflow Actions ---
  async startWorkAsTech(): Promise<void> {
    const t = this.ticket();
    if (!t || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    this.errorMessage.set('');
    try {
      await this.technicianService.startWork(t.id);
      this.successMessage.set('Work started! Work order moved to In Progress.');
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to start work order.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  openHoldModal(): void {
    this.holdReason.set('');
    this.holdModalOpen.set(true);
  }

  closeHoldModal(): void {
    this.holdModalOpen.set(false);
    this.holdReason.set('');
  }

  async confirmHoldAsTech(): Promise<void> {
    const t = this.ticket();
    const reason = this.holdReason().trim();
    if (!t || !reason || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.technicianService.placeOnHold(t.id, reason);
      this.closeHoldModal();
      this.successMessage.set('Ticket placed on hold. Reason documented in audit log.');
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to place ticket on hold.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  async resumeWorkAsTech(): Promise<void> {
    const t = this.ticket();
    if (!t || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.technicianService.resumeWork(t.id);
      this.successMessage.set('Work resumed! Ticket status moved back to In Progress.');
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to resume work.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  openCompletionModal(): void {
    this.completionNotes.set('');
    this.completionModalOpen.set(true);
  }

  closeCompletionModal(): void {
    this.completionModalOpen.set(false);
    this.completionNotes.set('');
  }

  async confirmCompletionAsTech(): Promise<void> {
    const t = this.ticket();
    const notes = this.completionNotes().trim();
    if (!t || !notes || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.technicianService.submitCompletion(t.id, {
        completionNotes: notes,
      });
      this.closeCompletionModal();
      this.successMessage.set(
        'Work order completion submitted! Awaiting independent administrative verification (INV-5.4).'
      );
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to submit work completion.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  // --- Administrator Triage & Verification Actions ---
  async approveAsAdmin(): Promise<void> {
    const t = this.ticket();
    if (!t || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.campusAdminService.approveTicket(t.id);
      this.successMessage.set(`Ticket #${t.ticketNumber} approved! Ready for technician dispatch.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to approve ticket.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  openAdminRejectModal(): void {
    this.adminRejectReason.set('');
    this.adminRejectModalOpen.set(true);
  }

  closeAdminRejectModal(): void {
    this.adminRejectModalOpen.set(false);
    this.adminRejectReason.set('');
  }

  async confirmAdminReject(): Promise<void> {
    const t = this.ticket();
    const reason = this.adminRejectReason().trim();
    if (!t || !reason || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.campusAdminService.rejectTicket(t.id, reason);
      this.closeAdminRejectModal();
      this.successMessage.set(`Ticket #${t.ticketNumber} rejected per documented reason.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to reject ticket.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  async openDispatchModal(isReassign = false): Promise<void> {
    const t = this.ticket();
    if (!t) return;

    this.isReassignMode.set(isReassign);
    this.dispatchReason.set('');
    this.selectedTechId.set('');
    this.currentAssigneeProfileId.set('');
    this.dispatchModalOpen.set(true);
    this.isLoadingTechs.set(true);

    try {
      const [techs, assignments] = await Promise.all([
        this.campusAdminService.getRecommendedTechnicians(t.id),
        isReassign
          ? this.campusAdminService.getTicketAssignments(t.id).catch(() => [])
          : Promise.resolve([]),
      ]);

      let currentId = '';
      if (isReassign && assignments && assignments.length > 0) {
        const active = assignments.find(
          (a: any) => a.status === 'Active' || a.status === 0 || !a.endedAtUtc
        );
        if (active) {
          currentId = active.technicianProfileId;
          this.currentAssigneeProfileId.set(currentId);
        }
      }

      this.recommendedTechs.set(techs || []);

      const eligible = (techs || []).filter(
        (tech) => !isReassign || tech.technicianProfileId !== currentId
      );
      if (eligible.length > 0) {
        this.selectedTechId.set(eligible[0].technicianProfileId);
      }
    } catch {
      this.recommendedTechs.set([]);
    } finally {
      this.isLoadingTechs.set(false);
    }
  }

  closeDispatchModal(): void {
    this.dispatchModalOpen.set(false);
    this.selectedTechId.set('');
    this.currentAssigneeProfileId.set('');
  }

  async confirmDispatchAsAdmin(): Promise<void> {
    const t = this.ticket();
    const techId = this.selectedTechId();
    if (!t || !techId || this.isSubmittingAction()) return;

    if (this.isReassignMode() && techId === this.currentAssigneeProfileId()) {
      this.errorMessage.set(
        'The ticket is already assigned to this technician. Please select a different specialist for reassignment.'
      );
      return;
    }

    const reason = this.dispatchReason().trim();
    if (this.isReassignMode() && !reason) {
      this.errorMessage.set('A reason is required when reassigning a ticket.');
      return;
    }

    this.isSubmittingAction.set(true);
    try {
      if (this.isReassignMode()) {
        await this.campusAdminService.reassignTechnician(t.id, techId, reason);
        this.successMessage.set(`Ticket #${t.ticketNumber} reassigned to new technician.`);
      } else {
        await this.campusAdminService.assignTechnician(t.id, techId, reason || undefined);
        this.successMessage.set(`Technician dispatched to #${t.ticketNumber}. Status moved to Assigned.`);
      }
      this.closeDispatchModal();
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to dispatch technician.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  openVerifyModal(): void {
    this.verifyNotes.set('');
    this.reworkReason.set('');
    this.isReworkMode.set(false);
    this.verifyModalOpen.set(true);
  }

  closeVerifyModal(): void {
    this.verifyModalOpen.set(false);
  }

  async confirmVerifyAsAdmin(completionId: string): Promise<void> {
    const t = this.ticket();
    if (!t || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.campusAdminService.verifyCompletion(
        t.id,
        completionId,
        this.verifyNotes().trim() || 'Work inspected and approved by administrator.'
      );
      this.closeVerifyModal();
      this.successMessage.set(`Repair independently verified! Ticket #${t.ticketNumber} is now Resolved.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to verify completion.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  async confirmReworkAsAdmin(completionId: string): Promise<void> {
    const t = this.ticket();
    const reason = this.reworkReason().trim();
    if (!t || !reason || this.isSubmittingAction()) return;

    this.isSubmittingAction.set(true);
    try {
      await this.campusAdminService.returnForRework(t.id, completionId, reason);
      this.closeVerifyModal();
      this.successMessage.set(`Ticket #${t.ticketNumber} returned to technician for rework.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to return for rework.');
    } finally {
      this.isSubmittingAction.set(false);
    }
  }

  // --- Reporter / Edit Actions ---
  openReopenModal(): void {
    this.reopenReason.set('');
    this.reopenModalOpen.set(true);
  }

  closeReopenModal(): void {
    this.reopenModalOpen.set(false);
  }

  async submitReopenRequest(): Promise<void> {
    const reason = this.reopenReason().trim();
    if (!reason || this.isSubmittingReopen()) return;

    this.isSubmittingReopen.set(true);
    try {
      await this.ticketService.submitReopenRequest(this.ticketId(), reason);
      this.closeReopenModal();
      this.successMessage.set('Reopen request submitted successfully. A supervisor will review it shortly.');
      await this.loadAllTicketData(this.ticketId());
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to submit reopen request.'
      );
    } finally {
      this.isSubmittingReopen.set(false);
    }
  }

  async reopenAsAdmin(): Promise<void> {
    const t = this.ticket();
    if (!t || this.isSubmittingReopen()) return;

    this.isSubmittingReopen.set(true);
    try {
      const reason = t.reopenReason
        ? `Reopened per reporter request: ${t.reopenReason}`
        : 'Reopened by administrator';
      await this.ticketService.reopenTicket(t.id, reason);
      this.successMessage.set(`Ticket #${t.ticketNumber} reopened successfully! Status moved to Approved.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? err?.error?.title ?? 'Failed to reopen ticket.');
    } finally {
      this.isSubmittingReopen.set(false);
    }
  }

  openRejectReopenModal(): void {
    this.isRejectReopenModalOpen.set(true);
  }

  closeRejectReopenModal(): void {
    this.isRejectReopenModalOpen.set(false);
  }

  async submitRejectReopen(): Promise<void> {
    const t = this.ticket();
    const reason = this.rejectReopenReason().trim();
    if (!t || !reason || this.isSubmittingRejectReopen()) return;

    this.isSubmittingRejectReopen.set(true);
    try {
      await this.ticketService.rejectReopenRequest(t.id, reason);
      this.closeRejectReopenModal();
      this.successMessage.set(`Reopen request declined. Ticket #${t.ticketNumber} remains Resolved.`);
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to decline reopen request.'
      );
    } finally {
      this.isSubmittingRejectReopen.set(false);
    }
  }

  openRequestSupportModal(): void {
    this.supportReason.set('');
    this.requestSupportModalOpen.set(true);
  }

  closeRequestSupportModal(): void {
    this.requestSupportModalOpen.set(false);
    this.supportReason.set('');
  }

  async submitSupportRequest(): Promise<void> {
    const t = this.ticket();
    const reason = this.supportReason().trim();
    if (!t || !reason || this.isSubmittingSupport()) return;

    this.isSubmittingSupport.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      await this.ticketService.requestCentralSupport(t.id, reason);
      this.successMessage.set('Central Support requested. Central Administration has been notified.');
      this.closeRequestSupportModal();
      await this.loadAllTicketData(t.id);
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.message ?? 'Failed to request Central Support.'
      );
    } finally {
      this.isSubmittingSupport.set(false);
    }
  }

  // --- Reporter Edit Modal ---
  async openEditModal(): Promise<void> {
    const t = this.ticket();
    if (!t) return;

    this.editError.set('');
    this.editTitle.set(t.title);
    this.editDescription.set(t.description);
    this.editCampusId.set(t.campusId);
    this.editBuildingId.set(t.buildingId);
    this.editRoom.set(t.room ?? '');
    this.editCategoryId.set(t.categoryId);

    this.editModalOpen.set(true);

    try {
      const [campuses, categories, buildings] = await Promise.all([
        this.ticketService.getCampuses(),
        this.ticketService.getCategories(),
        this.ticketService.getBuildings(t.campusId),
      ]);
      this.editCampuses.set(campuses);
      this.editCategories.set(categories);
      this.editBuildings.set(buildings);
    } catch {
      this.editError.set('Could not load facilities data. Please try again.');
    }
  }

  closeEditModal(): void {
    this.editModalOpen.set(false);
    this.editError.set('');
  }

  async onEditCampusChange(campusId: string): Promise<void> {
    this.editCampusId.set(campusId);
    this.editBuildingId.set('');
    try {
      const buildings = await this.ticketService.getBuildings(campusId);
      this.editBuildings.set(buildings);
      if (buildings.length > 0) {
        this.editBuildingId.set(buildings[0].id);
      }
    } catch {
      this.editBuildings.set([]);
    }
  }

  async submitEdit(): Promise<void> {
    const title = this.editTitle().trim();
    const description = this.editDescription().trim();
    const campusId = this.editCampusId();
    const buildingId = this.editBuildingId();
    const categoryId = this.editCategoryId();

    if (!title || title.length < 5 || title.length > 100) {
      this.editError.set('Title must be between 5 and 100 characters.');
      return;
    }
    if (!description || description.length < 10 || description.length > 2000) {
      this.editError.set('Description must be between 10 and 2000 characters.');
      return;
    }
    if (!campusId || !buildingId || !categoryId) {
      this.editError.set('Campus, Building, and Category are required.');
      return;
    }

    this.isSubmittingEdit.set(true);
    this.editError.set('');
    try {
      const updated = await this.ticketService.updateTicket(this.ticketId(), {
        title,
        description,
        campusId,
        buildingId,
        room: this.editRoom().trim() || undefined,
        categoryId,
      });

      this.closeEditModal();
      this.successMessage.set('Ticket updated successfully.');
      this.ticket.set(updated);
      await this.loadAllTicketData(this.ticketId());
    } catch (err: any) {
      this.editError.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to update ticket. Please verify inputs.'
      );
    } finally {
      this.isSubmittingEdit.set(false);
    }
  }

  getStatusClass(status: string): string {
    switch (status) {
      case 'Submitted': return 'badge-submitted';
      case 'Approved': return 'badge-approved';
      case 'Assigned': return 'badge-assigned';
      case 'InProgress': return 'badge-progress';
      case 'OnHold': return 'badge-hold';
      case 'Resolved': return 'badge-resolved';
      case 'Rejected': return 'badge-rejected';
      case 'Closed': return 'badge-closed';
      default: return 'badge-default';
    }
  }

  getPriorityClass(priority: string): string {
    switch (priority) {
      case 'Critical': return 'priority-critical';
      case 'High': return 'priority-high';
      case 'Medium': return 'priority-medium';
      case 'Low': return 'priority-low';
      default: return '';
    }
  }

  formatHistoryTitle(item: TicketHistoryItem): string {
    switch (item.eventType) {
      case 'CentralSupportRequested':
        return '🤝 Central Support Requested';
      case 'ReopenRequested':
        return '⚠️ Reopen Requested by Reporter';
      case 'Reopened':
        return '🔄 Ticket Reopened by Administration';
      case 'ReopenRejected':
        return '❌ Reopen Request Declined';
      case 'Submitted':
        return 'Ticket Submitted';
      case 'Approved':
        return 'Ticket Approved for Dispatch';
      case 'Rejected':
        return 'Ticket Rejected';
      case 'Assigned':
        return 'Technician Assigned';
      case 'Reassigned':
        return 'Technician Reassigned';
      case 'Started':
        return 'Work In Progress';
      case 'OnHold':
        return 'Work Placed On Hold';
      case 'Resumed':
        return 'Work Resumed';
      case 'Completed':
        return 'Completion Submitted for Verification';
      case 'Verified':
        return 'Work Verified & Resolved';
      case 'ReturnedForRework':
        return 'Returned for Rework';
      default:
        return item.newStatus || item.eventType || 'Status Update';
    }
  }
}

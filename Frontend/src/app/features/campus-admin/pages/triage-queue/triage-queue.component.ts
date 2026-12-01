import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import {
  AdminTicketItem,
  PossibleDuplicateItem,
  RecommendedTechnicianItem,
} from '../../../../core/campus-admin/campus-admin.models';
import { CampusAdminService } from '../../../../core/campus-admin/campus-admin.service';
import { TicketPriority, TicketStatus } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';
import { TechnicianService } from '../../../../core/technicians/technician.service';
import { TicketCompletionItem } from '../../../../core/technicians/technician.models';

function normalizeStatus(status: any): TicketStatus {
  if (typeof status === 'number') {
    switch (status) {
      case 1: return 'Submitted';
      case 2: return 'Approved';
      case 3: return 'Assigned';
      case 4: return 'InProgress';
      case 5: return 'OnHold';
      case 6: return 'Resolved';
      case 7: return 'Rejected';
    }
  }
  return (status as TicketStatus) || 'Submitted';
}

function normalizePriority(priority: any): TicketPriority {
  if (typeof priority === 'number') {
    switch (priority) {
      case 1: return 'Low';
      case 2: return 'Medium';
      case 3: return 'High';
      case 4: return 'Critical';
    }
  }
  return (priority as TicketPriority) || 'Medium';
}

@Component({
  selector: 'app-triage-queue',
  standalone: true,
  imports: [DatePipe, FormsModule, RouterLink],
  templateUrl: './triage-queue.component.html',
  styleUrl: './triage-queue.component.scss',
})
export class TicketTriageQueueComponent implements OnInit {
  private readonly campusAdminService = inject(CampusAdminService);
  private readonly technicianService = inject(TechnicianService);
  private readonly ticketService = inject(TicketService);
  private readonly route = inject(ActivatedRoute);

  readonly tickets = signal<AdminTicketItem[]>([]);
  readonly pendingReopenTickets = signal<AdminTicketItem[]>([]);
  readonly selectedStatus = signal<string>('Submitted');
  readonly selectedPriority = signal<string>('');
  readonly searchQuery = signal<string>('');

  readonly currentPage = signal<number>(1);
  readonly pageSize = signal<number>(15);
  readonly totalPages = signal<number>(1);
  readonly totalCount = signal<number>(0);
  readonly hasNext = signal<boolean>(false);
  readonly hasPrev = signal<boolean>(false);

  readonly isLoading = signal<boolean>(true);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Active Ticket Selection
  readonly selectedTicket = signal<AdminTicketItem | null>(null);

  // Modals
  readonly rejectModalOpen = signal<boolean>(false);
  readonly rejectReason = signal<string>('');

  readonly reopenModalOpen = signal<boolean>(false);
  readonly reopenReason = signal<string>('');

  readonly rejectReopenModalOpen = signal<boolean>(false);
  readonly rejectReopenReason = signal<string>('');

  readonly priorityModalOpen = signal<boolean>(false);
  readonly targetPriority = signal<TicketPriority>('High');
  readonly priorityReason = signal<string>('');

  readonly duplicatePanelOpen = signal<boolean>(false);
  readonly candidateDuplicates = signal<PossibleDuplicateItem[]>([]);
  readonly isLoadingDuplicates = signal<boolean>(false);

  readonly dispatchModalOpen = signal<boolean>(false);
  readonly isReassignMode = signal<boolean>(false);
  readonly recommendedTechs = signal<RecommendedTechnicianItem[]>([]);
  readonly isLoadingTechs = signal<boolean>(false);
  readonly selectedTechId = signal<string>('');
  readonly currentAssigneeProfileId = signal<string>('');
  readonly dispatchReason = signal<string>('');

  readonly requestSupportModalOpen = signal<boolean>(false);
  readonly supportReason = signal<string>('');

  readonly verifyModalOpen = signal<boolean>(false);
  readonly ticketCompletions = signal<TicketCompletionItem[]>([]);
  readonly verifyNotes = signal<string>('');
  readonly reworkReason = signal<string>('');
  readonly isReworkMode = signal<boolean>(false);

  async ngOnInit(): Promise<void> {
    const statusParam = this.route.snapshot.queryParamMap.get('status');
    if (statusParam) {
      this.selectedStatus.set(statusParam);
    }
    const priorityParam = this.route.snapshot.queryParamMap.get('priority');
    if (priorityParam) {
      this.selectedPriority.set(priorityParam);
    }
    await this.loadQueue();
  }

  async loadQueue(page = 1): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.currentPage.set(page);

    try {
      const isReopenFilter = this.selectedStatus() === 'ReopenRequested';
      const isSupportFilter = this.selectedStatus() === 'SupportRequested';
      const statusParam = (isReopenFilter || isSupportFilter) ? undefined : (this.selectedStatus() || undefined);

      const [res, reopensRes] = await Promise.all([
        this.campusAdminService.getAdminQueue(
          statusParam,
          this.selectedPriority() || undefined,
          page,
          this.pageSize(),
          isReopenFilter ? true : undefined,
          undefined,
          isSupportFilter ? true : undefined
        ),
        this.campusAdminService
          .getAdminQueue('Resolved', undefined, 1, 20, true)
          .catch(() => ({ items: [] as AdminTicketItem[], totalCount: 0, page: 1, pageSize: 20, totalPages: 1, hasNextPage: false, hasPrevPage: false }))
      ]);

      const items = (res.items || []).map((t: AdminTicketItem) => ({
        ...t,
        status: normalizeStatus(t.status),
        priority: normalizePriority(t.priority),
      }));

      const reopenItems = (reopensRes.items || []).map((t: AdminTicketItem) => ({
        ...t,
        status: normalizeStatus(t.status),
        priority: normalizePriority(t.priority),
      }));

      this.tickets.set(items);
      this.pendingReopenTickets.set(reopenItems);
      this.totalCount.set(res.totalCount);
      this.totalPages.set(res.totalPages || 1);
      this.hasNext.set(res.hasNextPage);
      this.hasPrev.set(res.hasPrevPage);
    } catch {
      this.errorMessage.set('Failed to load tickets queue.');
    } finally {
      this.isLoading.set(false);
    }
  }

  onFilterStatus(status: string): void {
    this.selectedStatus.set(status);
    this.loadQueue(1);
  }

  filteredTickets(): AdminTicketItem[] {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.tickets();

    return this.tickets().filter(
      (t) =>
        t.title.toLowerCase().includes(q) ||
        t.ticketNumber.toLowerCase().includes(q) ||
        t.buildingName.toLowerCase().includes(q)
    );
  }

  // Triage Action: Approve
  async approveTicket(ticket: AdminTicketItem): Promise<void> {
    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.approveTicket(ticket.id);
      this.successMessage.set(`Ticket #${ticket.ticketNumber} approved! Ready for technician dispatch.`);
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to approve ticket.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Triage Action: Reject
  openRejectModal(ticket: AdminTicketItem): void {
    this.selectedTicket.set(ticket);
    this.rejectReason.set('');
    this.rejectModalOpen.set(true);
  }

  closeRejectModal(): void {
    this.rejectModalOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmReject(): Promise<void> {
    const ticket = this.selectedTicket();
    const reason = this.rejectReason().trim();
    if (!ticket || !reason || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.rejectTicket(ticket.id, reason);
      this.closeRejectModal();
      this.successMessage.set(`Ticket #${ticket.ticketNumber} rejected.`);
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to reject ticket.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Triage Action: Reopen (Spec §4.18, §13.6)
  openReopenModal(ticket: AdminTicketItem): void {
    this.selectedTicket.set(ticket);
    const initialReason = ticket.reopenReason
      ? `Approved reporter reopen request: ${ticket.reopenReason}`
      : 'Reopened due to recurring maintenance fault';
    this.reopenReason.set(initialReason);
    this.reopenModalOpen.set(true);
  }

  closeReopenModal(): void {
    this.reopenModalOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmReopen(): Promise<void> {
    const ticket = this.selectedTicket();
    const reason = this.reopenReason().trim();
    if (!ticket || !reason || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.reopenTicket(ticket.id, reason);
      this.closeReopenModal();
      this.successMessage.set(
        `Ticket #${ticket.ticketNumber} reopened! Status moved back to Approved for dispatch.`
      );
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to reopen ticket.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  openRejectReopenModal(ticket: AdminTicketItem): void {
    this.selectedTicket.set(ticket);
    this.rejectReopenReason.set('The verified work fulfills resolution requirements. Please submit a new ticket for separate issues.');
    this.rejectReopenModalOpen.set(true);
  }

  closeRejectReopenModal(): void {
    this.rejectReopenModalOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmRejectReopen(): Promise<void> {
    const ticket = this.selectedTicket();
    const reason = this.rejectReopenReason().trim();
    if (!ticket || !reason || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.ticketService.rejectReopenRequest(ticket.id, reason);
      this.closeRejectReopenModal();
      this.successMessage.set(
        `Reopen request for ticket #${ticket.ticketNumber} was rejected. Ticket remains Resolved.`
      );
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to reject reopen request.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Triage Action: Change Priority
  openPriorityModal(ticket: AdminTicketItem): void {
    this.selectedTicket.set(ticket);
    this.targetPriority.set(normalizePriority(ticket.priority));
    this.priorityReason.set('Triage adjustment');
    this.priorityModalOpen.set(true);
  }

  closePriorityModal(): void {
    this.priorityModalOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmPriorityChange(): Promise<void> {
    const ticket = this.selectedTicket();
    if (!ticket || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.changePriority(
        ticket.id,
        this.targetPriority(),
        this.priorityReason().trim()
      );
      this.closePriorityModal();
      this.successMessage.set(`Ticket #${ticket.ticketNumber} priority changed to ${this.targetPriority()}.`);
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to change priority.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Duplicate Inspection Panel
  async openDuplicatePanel(ticket: AdminTicketItem): Promise<void> {
    this.selectedTicket.set(ticket);
    this.duplicatePanelOpen.set(true);
    this.isLoadingDuplicates.set(true);
    try {
      const candidates = await this.campusAdminService.getPossibleDuplicates(ticket.id);
      this.candidateDuplicates.set(
        (candidates || []).map((c) => ({
          ...c,
          status: normalizeStatus(c.status),
          priority: normalizePriority(c.priority),
        }))
      );
    } catch {
      this.candidateDuplicates.set([]);
    } finally {
      this.isLoadingDuplicates.set(false);
    }
  }

  closeDuplicatePanel(): void {
    this.duplicatePanelOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmDuplicate(canonicalId: string): Promise<void> {
    const ticket = this.selectedTicket();
    if (!ticket) return;

    try {
      await this.campusAdminService.confirmDuplicate(ticket.id, canonicalId, 'Confirmed duplicate by Campus Admin');
      this.closeDuplicatePanel();
      this.successMessage.set(`Ticket #${ticket.ticketNumber} linked as duplicate.`);
      await this.loadQueue(this.currentPage());
    } catch {
      this.errorMessage.set('Failed to confirm duplicate.');
    }
  }

  async dismissDuplicate(candidateId: string): Promise<void> {
    const ticket = this.selectedTicket();
    if (!ticket) return;

    try {
      await this.campusAdminService.dismissDuplicate(ticket.id, candidateId, 'Dismissed duplicate flag');
      this.candidateDuplicates.update((list) => list.filter((c) => c.ticketId !== candidateId));
      this.successMessage.set('Candidate duplicate dismissed.');
    } catch {
      this.errorMessage.set('Failed to dismiss duplicate.');
    }
  }

  // Technician Dispatch & Reassign Modal
  async openDispatchModal(ticket: AdminTicketItem): Promise<void> {
    this.selectedTicket.set(ticket);
    const isReassign =
      ticket.status === 'Assigned' ||
      ticket.status === 'InProgress' ||
      ticket.status === 'OnHold';
    this.isReassignMode.set(isReassign);
    this.dispatchModalOpen.set(true);
    this.isLoadingTechs.set(true);
    this.selectedTechId.set('');
    this.dispatchReason.set('');
    this.currentAssigneeProfileId.set('');

    try {
      const [techs, assignments] = await Promise.all([
        this.campusAdminService.getRecommendedTechnicians(ticket.id),
        isReassign
          ? this.campusAdminService.getTicketAssignments(ticket.id).catch(() => [])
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

      // Auto-select the first candidate who is NOT the currently assigned technician
      const eligible = (techs || []).filter(
        (t) => !isReassign || t.technicianProfileId !== currentId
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
    this.selectedTicket.set(null);
    this.currentAssigneeProfileId.set('');
  }

  async confirmDispatch(): Promise<void> {
    const ticket = this.selectedTicket();
    const techId = this.selectedTechId();
    if (!ticket || !techId || this.isSubmitting()) return;

    if (this.isReassignMode() && techId === this.currentAssigneeProfileId()) {
      this.errorMessage.set('The ticket is already assigned to this technician. Please select a different specialist for reassignment.');
      return;
    }

    const reason = this.dispatchReason().trim();
    if (this.isReassignMode() && !reason) {
      this.errorMessage.set('A reason is required when reassigning a ticket.');
      return;
    }

    this.isSubmitting.set(true);
    try {
      if (this.isReassignMode()) {
        await this.campusAdminService.reassignTechnician(ticket.id, techId, reason);
        this.successMessage.set(`Ticket #${ticket.ticketNumber} successfully reassigned to new technician.`);
      } else {
        await this.campusAdminService.assignTechnician(
          ticket.id,
          techId,
          reason || undefined
        );
        this.successMessage.set(`Technician assigned to #${ticket.ticketNumber}. Status moved to Assigned.`);
      }
      this.closeDispatchModal();
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ??
        err?.error?.message ??
        (this.isReassignMode() ? 'Failed to reassign technician.' : 'Failed to assign technician.')
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Central Support Request Modal (§2.5)
  openRequestSupportModal(ticket?: AdminTicketItem | null): void {
    if (ticket) {
      this.selectedTicket.set(ticket);
    }
    this.supportReason.set('');
    this.requestSupportModalOpen.set(true);
  }

  closeRequestSupportModal(): void {
    this.requestSupportModalOpen.set(false);
    this.supportReason.set('');
  }

  async confirmRequestSupport(): Promise<void> {
    const ticket = this.selectedTicket();
    const reason = this.supportReason().trim();
    if (!ticket || !reason || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      await this.ticketService.requestCentralSupport(ticket.id, reason);
      this.successMessage.set(
        `Central Support requested for ticket #${ticket.ticketNumber}. Central Administration has been notified.`
      );
      this.closeRequestSupportModal();
      this.closeDispatchModal();
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ??
        err?.error?.message ??
        'Failed to request Central Support.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }

  // Two-Person Verification Modal (INV-5.4)
  async openVerifyModal(ticket: AdminTicketItem): Promise<void> {
    this.selectedTicket.set(ticket);
    this.verifyModalOpen.set(true);
    this.verifyNotes.set('');
    this.reworkReason.set('');
    this.isReworkMode.set(false);
    try {
      const comps = await this.technicianService.getCompletions(ticket.id);
      this.ticketCompletions.set(comps || []);
    } catch {
      this.ticketCompletions.set([]);
    }
  }

  closeVerifyModal(): void {
    this.verifyModalOpen.set(false);
    this.selectedTicket.set(null);
  }

  async confirmVerify(completionId: string): Promise<void> {
    const ticket = this.selectedTicket();
    if (!ticket || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.verifyCompletion(
        ticket.id,
        completionId,
        this.verifyNotes().trim() || 'Work inspected and approved.'
      );
      this.closeVerifyModal();
      this.successMessage.set(`Work independently verified! Ticket #${ticket.ticketNumber} is now Resolved.`);
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to verify completion.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  async confirmRework(completionId: string): Promise<void> {
    const ticket = this.selectedTicket();
    const reason = this.reworkReason().trim();
    if (!ticket || !reason || this.isSubmitting()) return;

    this.isSubmitting.set(true);
    try {
      await this.campusAdminService.returnForRework(ticket.id, completionId, reason);
      this.closeVerifyModal();
      this.successMessage.set(`Ticket #${ticket.ticketNumber} returned to technician for rework.`);
      await this.loadQueue(this.currentPage());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to return for rework.');
    } finally {
      this.isSubmitting.set(false);
    }
  }

  getStatusClass(status: any): string {
    const s = normalizeStatus(status);
    switch (s) {
      case 'Submitted': return 'badge-submitted';
      case 'Approved': return 'badge-approved';
      case 'Assigned': return 'badge-assigned';
      case 'InProgress': return 'badge-progress';
      case 'OnHold': return 'badge-hold';
      case 'Resolved': return 'badge-resolved';
      case 'Rejected': return 'badge-rejected';
      default: return 'badge-default';
    }
  }

  getPriorityClass(priority: any): string {
    const p = normalizePriority(priority);
    switch (p) {
      case 'Critical': return 'priority-critical';
      case 'High': return 'priority-high';
      case 'Medium': return 'priority-medium';
      case 'Low': return 'priority-low';
      default: return '';
    }
  }
}

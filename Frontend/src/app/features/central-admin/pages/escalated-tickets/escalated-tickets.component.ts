import { DatePipe, LowerCasePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { CampusAdminService } from '../../../../core/campus-admin/campus-admin.service';
import { RecommendedTechnicianItem } from '../../../../core/campus-admin/campus-admin.models';
import { CentralAdminService } from '../../../../core/central-admin/central-admin.service';
import { CampusItem, TicketListItem, TicketPriority } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-escalated-tickets',
  standalone: true,
  imports: [RouterLink, DatePipe, LowerCasePipe, FormsModule],
  templateUrl: './escalated-tickets.component.html',
  styleUrl: './escalated-tickets.component.scss',
})
export class EscalatedTicketsComponent implements OnInit {
  private readonly centralAdminService = inject(CentralAdminService);
  private readonly campusAdminService = inject(CampusAdminService);
  private readonly ticketService = inject(TicketService);
  private readonly route = inject(ActivatedRoute);

  readonly isAllTicketsMode = signal<boolean>(false);
  readonly tickets = signal<TicketListItem[]>([]);
  readonly campuses = signal<CampusItem[]>([]);
  readonly selectedCampusId = signal<string>('');
  readonly searchQuery = signal<string>('');
  readonly isLoading = signal<boolean>(true);
  readonly isApproving = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');
  readonly selectedPriority = signal<string>('Critical');

  readonly filteredTickets = computed(() => {
    const q = this.searchQuery().trim().toLowerCase();
    const list = this.tickets();
    if (!q) return list;
    return list.filter((t) =>
      t.ticketNumber.toLowerCase().includes(q) ||
      t.title.toLowerCase().includes(q) ||
      (t.campusName && t.campusName.toLowerCase().includes(q)) ||
      (t.campusCode && t.campusCode.toLowerCase().includes(q)) ||
      (t.status && t.status.toLowerCase().includes(q))
    );
  });

  // Priority Override Modal (§2.5)
  readonly priorityModalOpen = signal<boolean>(false);
  readonly selectedTicketForPriority = signal<TicketListItem | null>(null);
  readonly newPriority = signal<TicketPriority>('Critical');
  readonly priorityReason = signal<string>('');
  readonly isUpdatingPriority = signal<boolean>(false);

  // Cross-Campus Dispatch Modal (§2.5, §4.14)
  readonly dispatchModalOpen = signal<boolean>(false);
  readonly selectedTicketForDispatch = signal<TicketListItem | null>(null);
  readonly recommendedTechs = signal<RecommendedTechnicianItem[]>([]);
  readonly selectedTechId = signal<string>('');
  readonly dispatchReason = signal<string>('');
  readonly isLoadingTechs = signal<boolean>(false);
  readonly isDispatching = signal<boolean>(false);

  async ngOnInit(): Promise<void> {
    const isAllMode = this.route.snapshot.data['isAllTicketsMode'] || this.route.snapshot.url.some(s => s.path === 'tickets');
    if (isAllMode) {
      this.isAllTicketsMode.set(true);
      this.selectedPriority.set('');
    }

    const campusParam = this.route.snapshot.queryParamMap.get('campusId');
    if (campusParam) {
      this.selectedCampusId.set(campusParam);
    }

    try {
      const campList = await this.ticketService.getCampuses();
      this.campuses.set(campList);
    } catch {
      // ignore
    }

    await this.loadEscalations();
  }

  async filterByPriority(priority: string): Promise<void> {
    this.selectedPriority.set(priority);
    await this.loadEscalations();
  }

  async onCampusFilterChange(campusId: string): Promise<void> {
    this.selectedCampusId.set(campusId);
    await this.loadEscalations();
  }

  async loadEscalations(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const p = this.selectedPriority();
      const campusId = this.selectedCampusId() || undefined;
      let data: TicketListItem[];
      if (p === 'SlaBreaches') {
        data = await this.centralAdminService.getEscalatedTickets(undefined, true, false, campusId);
      } else if (p === 'SupportRequests') {
        data = await this.centralAdminService.getEscalatedTickets(undefined, false, true, campusId);
      } else {
        data = await this.centralAdminService.getEscalatedTickets(p || undefined, false, false, campusId);
      }
      this.tickets.set(data);
    } catch {
      this.errorMessage.set('Failed to load tickets. Please try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  // Priority Actions
  async approveTicket(ticket: TicketListItem): Promise<void> {
    this.isApproving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    try {
      await this.campusAdminService.approveTicket(ticket.id);
      this.successMessage.set(`Ticket #${ticket.ticketNumber} approved successfully.`);
      await this.loadEscalations();
    } catch {
      this.errorMessage.set(`Failed to approve ticket #${ticket.ticketNumber}.`);
    } finally {
      this.isApproving.set(false);
    }
  }

  openPriorityModal(ticket: TicketListItem): void {
    this.selectedTicketForPriority.set(ticket);
    this.newPriority.set(ticket.priority);
    this.priorityReason.set('Institutional escalation intervention');
    this.priorityModalOpen.set(true);
  }

  closePriorityModal(): void {
    this.priorityModalOpen.set(false);
    this.selectedTicketForPriority.set(null);
  }

  async submitPriorityChange(): Promise<void> {
    const t = this.selectedTicketForPriority();
    if (!t) return;

    this.isUpdatingPriority.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      await this.campusAdminService.changePriority(
        t.id,
        this.newPriority(),
        this.priorityReason()
      );
      this.successMessage.set(`Priority for #${t.ticketNumber} updated to ${this.newPriority()}.`);
      this.closePriorityModal();
      await this.loadEscalations();
    } catch {
      this.errorMessage.set(`Failed to update priority for ticket #${t.ticketNumber}.`);
    } finally {
      this.isUpdatingPriority.set(false);
    }
  }

  // Cross-Campus Dispatch Actions
  async openDispatchModal(ticket: TicketListItem): Promise<void> {
    this.selectedTicketForDispatch.set(ticket);
    this.dispatchReason.set('Central Admin cross-campus emergency dispatch');
    this.selectedTechId.set('');
    this.dispatchModalOpen.set(true);
    this.isLoadingTechs.set(true);

    try {
      const techs = await this.campusAdminService.getRecommendedTechnicians(ticket.id, true);
      this.recommendedTechs.set(techs);
      if (techs.length > 0) {
        this.selectedTechId.set(techs[0].technicianProfileId);
      }
    } catch {
      this.recommendedTechs.set([]);
    } finally {
      this.isLoadingTechs.set(false);
    }
  }

  closeDispatchModal(): void {
    this.dispatchModalOpen.set(false);
    this.selectedTicketForDispatch.set(null);
  }

  async submitDispatch(): Promise<void> {
    const t = this.selectedTicketForDispatch();
    const techId = this.selectedTechId();
    if (!t || !techId) return;

    this.isDispatching.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    try {
      if (t.status === 'Assigned' || t.status === 'InProgress') {
        await this.campusAdminService.reassignTechnician(
          t.id,
          techId,
          this.dispatchReason() || 'Central Admin cross-campus reallocation'
        );
        this.successMessage.set(`Ticket #${t.ticketNumber} successfully reassigned across campus.`);
      } else {
        await this.campusAdminService.assignTechnician(
          t.id,
          techId,
          this.dispatchReason() || 'Central Admin cross-campus expedited dispatch'
        );
        this.successMessage.set(`Technician successfully dispatched to ticket #${t.ticketNumber}.`);
      }
      this.closeDispatchModal();
      await this.loadEscalations();
    } catch {
      this.errorMessage.set(`Failed to dispatch technician to ticket #${t.ticketNumber}.`);
    } finally {
      this.isDispatching.set(false);
    }
  }
}

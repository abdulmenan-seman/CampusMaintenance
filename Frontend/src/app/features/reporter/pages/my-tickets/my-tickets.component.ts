import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { PaginatedTickets, TicketListItem, TicketStatus } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-my-tickets',
  standalone: true,
  imports: [RouterLink, DatePipe, FormsModule],
  templateUrl: './my-tickets.component.html',
  styleUrl: './my-tickets.component.scss',
})
export class MyTicketsComponent implements OnInit {
  private readonly ticketService = inject(TicketService);

  readonly tickets = signal<TicketListItem[]>([]);
  readonly totalCount = signal<number>(0);
  readonly currentPage = signal<number>(1);
  readonly pageSize = signal<number>(10);
  readonly totalPages = signal<number>(1);
  readonly hasNext = signal<boolean>(false);
  readonly hasPrev = signal<boolean>(false);

  readonly selectedStatus = signal<string>('');
  readonly searchQuery = signal<string>('');
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');

  async ngOnInit(): Promise<void> {
    await this.loadTickets();
  }

  async loadTickets(page = 1): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    this.currentPage.set(page);

    try {
      const res: PaginatedTickets = await this.ticketService.getMyTickets(
        page,
        this.pageSize(),
        this.selectedStatus() || undefined
      );

      this.tickets.set(res.items);
      this.totalCount.set(res.totalCount);
      this.totalPages.set(res.totalPages || 1);
      this.hasNext.set(res.hasNextPage);
      this.hasPrev.set(res.hasPrevPage);
    } catch {
      this.errorMessage.set('Failed to load tickets. Please try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  onStatusFilterChange(status: string): void {
    this.selectedStatus.set(status);
    this.loadTickets(1);
  }

  filteredTickets(): TicketListItem[] {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.tickets();

    return this.tickets().filter(
      (t) =>
        t.title.toLowerCase().includes(q) ||
        t.ticketNumber.toLowerCase().includes(q)
    );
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
}

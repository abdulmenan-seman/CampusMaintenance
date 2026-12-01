import { DecimalPipe, LowerCasePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CentralAdminDashboardData } from '../../../../core/central-admin/central-admin.models';
import { CentralAdminService } from '../../../../core/central-admin/central-admin.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-central-dashboard',
  standalone: true,
  imports: [RouterLink, DecimalPipe, LowerCasePipe],
  templateUrl: './central-dashboard.component.html',
  styleUrl: './central-dashboard.component.scss',
})
export class CentralDashboardComponent implements OnInit {
  private readonly centralAdminService = inject(CentralAdminService);
  private readonly ticketService = inject(TicketService);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly dashboard = signal<CentralAdminDashboardData | null>(null);
  readonly campuses = signal<CampusItem[]>([]);

  async ngOnInit(): Promise<void> {
    await this.loadDashboard();
  }

  async loadDashboard(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const [data, campList] = await Promise.all([
        this.centralAdminService.getDashboard(),
        this.ticketService.getCampuses().catch(() => [] as CampusItem[]),
      ]);
      this.dashboard.set(data);
      this.campuses.set(campList);
    } catch {
      this.errorMessage.set('Failed to load institutional dashboard data. Please try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  getCampusId(campusName: string): string | null {
    const found = this.campuses().find(
      (c) => c.name.toLowerCase() === campusName.toLowerCase()
    );
    return found ? found.id : null;
  }

  get campusEntries(): { name: string; count: number }[] {
    const d = this.dashboard();
    if (!d || !d.ticketsByCampus) return [];
    return Object.entries(d.ticketsByCampus).map(([name, count]) => ({ name, count }));
  }

  get priorityEntries(): { priority: string; count: number }[] {
    const d = this.dashboard();
    if (!d || !d.ticketsByPriority) return [];
    return Object.entries(d.ticketsByPriority).map(([priority, count]) => ({ priority, count }));
  }

  get statusEntries(): { status: string; count: number }[] {
    const d = this.dashboard();
    if (!d || !d.ticketsByStatus) return [];
    return Object.entries(d.ticketsByStatus).map(([status, count]) => ({ status, count }));
  }
}

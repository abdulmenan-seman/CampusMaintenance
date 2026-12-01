import { DecimalPipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CampusAdminDashboardData } from '../../../../core/campus-admin/campus-admin.models';
import { CampusAdminService } from '../../../../core/campus-admin/campus-admin.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-campus-admin-dashboard',
  standalone: true,
  imports: [RouterLink, FormsModule, DecimalPipe],
  templateUrl: './campus-admin-dashboard.component.html',
  styleUrl: './campus-admin-dashboard.component.scss',
})
export class CampusAdminDashboardComponent implements OnInit {
  private readonly campusAdminService = inject(CampusAdminService);
  private readonly ticketService = inject(TicketService);

  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');
  readonly dashboard = signal<CampusAdminDashboardData | null>(null);
  readonly campuses = signal<CampusItem[]>([]);
  readonly selectedCampusId = signal<string>('');
  readonly pendingReopenCount = signal<number>(0);

  async ngOnInit(): Promise<void> {
    try {
      const campList = await this.ticketService.getMyCampuses();
      this.campuses.set(campList);
      if (campList.length === 1) {
        this.selectedCampusId.set(campList[0].id);
      }
    } catch {
      // Non-blocking fallback
    }
    await this.loadDashboard(this.selectedCampusId() || undefined);
  }

  async onCampusChange(campusId: string): Promise<void> {
    this.selectedCampusId.set(campusId);
    await this.loadDashboard(campusId || undefined);
  }

  async loadDashboard(campusId?: string): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const [data, reopenRes] = await Promise.all([
        this.campusAdminService.getDashboard(campusId),
        this.campusAdminService.getAdminQueue('Resolved', undefined, 1, 1, true, campusId).catch(() => null)
      ]);
      this.dashboard.set(data);
      if (reopenRes) {
        this.pendingReopenCount.set(reopenRes.totalCount || 0);
      }
      if (!this.selectedCampusId() && data?.campusId) {
        this.selectedCampusId.set(data.campusId);
      }
    } catch {
      this.errorMessage.set('Could not load campus operations dashboard.');
    } finally {
      this.isLoading.set(false);
    }
  }

  getStatusEntries(): [string, number][] {
    const d = this.dashboard();
    if (!d || !d.ticketsByStatus) return [];
    return Object.entries(d.ticketsByStatus);
  }

  getPriorityEntries(): [string, number][] {
    const d = this.dashboard();
    if (!d || !d.ticketsByPriority) return [];
    return Object.entries(d.ticketsByPriority);
  }
}

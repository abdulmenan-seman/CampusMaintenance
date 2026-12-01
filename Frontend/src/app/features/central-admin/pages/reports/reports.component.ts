import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import {
  CampusComparisonReportData,
  SlaComplianceReportData,
  TechnicianPerformanceReportData,
  TicketReportData,
} from '../../../../core/central-admin/central-admin.models';
import { CentralAdminService } from '../../../../core/central-admin/central-admin.service';
import { CampusItem } from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

type ReportTab = 'summary' | 'sla' | 'technicians' | 'campuses';

@Component({
  selector: 'app-central-reports',
  standalone: true,
  imports: [RouterLink, FormsModule, DecimalPipe],
  templateUrl: './reports.component.html',
  styleUrl: './reports.component.scss',
})
export class CentralReportsComponent implements OnInit {
  private readonly centralAdminService = inject(CentralAdminService);
  private readonly ticketService = inject(TicketService);
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);

  readonly isCampusAdmin = computed(() => this.authService.hasAnyRole(['CampusAdmin']));
  readonly canViewCampusBenchmark = computed(() => this.authService.hasAnyRole(['CentralAdmin', 'SystemAdmin']));

  readonly activeTab = signal<ReportTab>('summary');
  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string>('');

  // Filters
  readonly campuses = signal<CampusItem[]>([]);
  readonly selectedCampusId = signal<string>('');
  readonly fromDate = signal<string>('');
  readonly toDate = signal<string>('');

  // Data sets
  readonly ticketReport = signal<TicketReportData | null>(null);
  readonly slaReport = signal<SlaComplianceReportData | null>(null);
  readonly technicianReports = signal<TechnicianPerformanceReportData[]>([]);
  readonly campusReports = signal<CampusComparisonReportData[]>([]);

  async ngOnInit(): Promise<void> {
    const tabParam = this.route.snapshot.queryParamMap.get('tab') as ReportTab | null;
    if (tabParam && ['summary', 'sla', 'technicians', 'campuses'].includes(tabParam)) {
      if (tabParam === 'campuses' && !this.canViewCampusBenchmark()) {
        this.activeTab.set('summary');
      } else {
        this.activeTab.set(tabParam);
      }
    }

    try {
      let campList: CampusItem[] = [];
      if (this.isCampusAdmin()) {
        campList = await this.ticketService.getMyCampuses();
      } else {
        campList = await this.ticketService.getCampuses();
      }
      this.campuses.set(campList);

      if (this.isCampusAdmin() && campList.length > 0 && !this.selectedCampusId()) {
        this.selectedCampusId.set(campList[0].id);
      }
    } catch {
      // ignore
    }
    await this.loadActiveReport();
  }

  setTab(tab: ReportTab): void {
    this.activeTab.set(tab);
    this.loadActiveReport();
  }

  async loadActiveReport(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');

    const from = this.fromDate() ? new Date(this.fromDate()).toISOString() : undefined;
    const to = this.toDate() ? new Date(this.toDate()).toISOString() : undefined;
    const campus = this.selectedCampusId() || undefined;

    try {
      switch (this.activeTab()) {
        case 'summary': {
          const res = await this.centralAdminService.getTicketReport({
            fromDate: from,
            toDate: to,
            campusId: campus,
          });
          this.ticketReport.set(res);
          break;
        }
        case 'sla': {
          const res = await this.centralAdminService.getSlaReport({
            fromDate: from,
            toDate: to,
            campusId: campus,
          });
          this.slaReport.set(res);
          break;
        }
        case 'technicians': {
          const res = await this.centralAdminService.getTechnicianReport(from, to, campus);
          this.technicianReports.set(res);
          break;
        }
        case 'campuses': {
          const res = await this.centralAdminService.getCampusComparisonReport(from, to);
          this.campusReports.set(res);
          break;
        }
      }
    } catch {
      this.errorMessage.set('Failed to generate report data. Please adjust your filters or try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  get byStatusEntries(): { name: string; count: number }[] {
    const tr = this.ticketReport();
    if (!tr || !tr.byStatus) return [];
    return Object.entries(tr.byStatus).map(([name, count]) => ({ name, count }));
  }

  get byPriorityEntries(): { name: string; count: number }[] {
    const tr = this.ticketReport();
    if (!tr || !tr.byPriority) return [];
    return Object.entries(tr.byPriority).map(([name, count]) => ({ name, count }));
  }

  get byCategoryEntries(): { name: string; count: number }[] {
    const tr = this.ticketReport();
    if (!tr || !tr.byCategory) return [];
    return Object.entries(tr.byCategory).map(([name, count]) => ({ name, count }));
  }
}

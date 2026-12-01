import { DatePipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuditEventItem } from '../../../../core/system-admin/system-admin.models';
import { SystemAdminService } from '../../../../core/system-admin/system-admin.service';

@Component({
  selector: 'app-security-audit',
  standalone: true,
  imports: [RouterLink, FormsModule, DatePipe],
  templateUrl: './security-audit.component.html',
  styleUrl: './security-audit.component.scss',
})
export class SecurityAuditRecordsComponent implements OnInit {
  private readonly adminService = inject(SystemAdminService);

  readonly events = signal<AuditEventItem[]>([]);
  readonly searchQuery = signal<string>('');
  readonly selectedType = signal<string>('');
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');

  readonly totalCount = computed(() => this.events().length);

  readonly eventTypes = computed(() => {
    const set = new Set(this.events().map((e) => e.eventType));
    return Array.from(set).sort();
  });

  readonly filteredEvents = computed(() => {
    let list = this.events();
    const query = this.searchQuery().trim().toLowerCase();
    const type = this.selectedType();
    const tokens = query.split(/\s+/).filter(Boolean);

    if (type) {
      list = list.filter((e) => e.eventType === type);
    }

    if (tokens.length > 0) {
      list = list.filter((e) => {
        const haystack = `${e.eventType || ''} ${e.details || ''} ${e.ipAddress || ''} ${e.resourceType || ''} ${e.resourceId || ''}`.toLowerCase();
        return tokens.every((t) => haystack.includes(t));
      });
    }

    return list;
  });

  async ngOnInit(): Promise<void> {
    await this.loadAuditLogs();
  }

  async loadAuditLogs(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.adminService.getDashboard();
      this.events.set(data.recentAuditEvents || []);
    } catch {
      this.errorMessage.set('Failed to load security audit records.');
    } finally {
      this.isLoading.set(false);
    }
  }

  clearSearch(): void {
    this.searchQuery.set('');
    this.selectedType.set('');
  }
}

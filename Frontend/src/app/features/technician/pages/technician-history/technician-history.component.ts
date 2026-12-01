import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TechnicianAssignmentSummary } from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';

@Component({
  selector: 'app-technician-history',
  standalone: true,
  imports: [RouterLink, DatePipe, FormsModule],
  templateUrl: './technician-history.component.html',
  styleUrl: './technician-history.component.scss',
})
export class TechnicianHistoryComponent implements OnInit {
  private readonly technicianService = inject(TechnicianService);

  readonly historyItems = signal<TechnicianAssignmentSummary[]>([]);
  readonly searchQuery = signal<string>('');
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');

  async ngOnInit(): Promise<void> {
    await this.loadHistory();
  }

  async loadHistory(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const all = await this.technicianService.getMyAssignments();
      // Past / verified assignments
      this.historyItems.set(
        all.filter(
          (a) =>
            a.assignmentStatus === 'Verified' ||
            a.assignmentStatus === 'CompletionSubmitted' ||
            a.ticketStatus === 'Resolved' ||
            a.ticketStatus === 'Closed'
        )
      );
    } catch {
      this.errorMessage.set('Could not load assignment history.');
    } finally {
      this.isLoading.set(false);
    }
  }

  filteredHistory(): TechnicianAssignmentSummary[] {
    const q = this.searchQuery().toLowerCase().trim();
    if (!q) return this.historyItems();

    return this.historyItems().filter(
      (h) =>
        h.title.toLowerCase().includes(q) ||
        h.ticketNumber.toLowerCase().includes(q) ||
        h.buildingName.toLowerCase().includes(q)
    );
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

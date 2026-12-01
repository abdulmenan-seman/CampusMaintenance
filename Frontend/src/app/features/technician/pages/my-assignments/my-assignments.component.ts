import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { TechnicianAssignmentSummary } from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';

@Component({
  selector: 'app-my-assignments',
  standalone: true,
  imports: [RouterLink, DatePipe, FormsModule],
  templateUrl: './my-assignments.component.html',
  styleUrl: './my-assignments.component.scss',
})
export class MyAssignmentsComponent implements OnInit {
  private readonly technicianService = inject(TechnicianService);

  readonly assignments = signal<TechnicianAssignmentSummary[]>([]);
  readonly selectedFilter = signal<string>('All');
  readonly searchQuery = signal<string>('');
  readonly isLoading = signal<boolean>(true);
  readonly errorMessage = signal<string>('');

  async ngOnInit(): Promise<void> {
    await this.loadAssignments();
  }

  async loadAssignments(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const data = await this.technicianService.getMyAssignments();
      this.assignments.set(data);
    } catch {
      this.errorMessage.set('Could not load assigned jobs. Please try again.');
    } finally {
      this.isLoading.set(false);
    }
  }

  filteredAssignments(): TechnicianAssignmentSummary[] {
    let list = this.assignments();

    if (this.selectedFilter() !== 'All') {
      list = list.filter((a) => a.assignmentStatus === this.selectedFilter());
    }

    const q = this.searchQuery().toLowerCase().trim();
    if (q) {
      list = list.filter(
        (a) =>
          a.title.toLowerCase().includes(q) ||
          a.ticketNumber.toLowerCase().includes(q) ||
          a.buildingName.toLowerCase().includes(q)
      );
    }

    return list;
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

  getAssignmentStatusClass(status: string): string {
    switch (status) {
      case 'Active': return 'badge-active';
      case 'CompletionSubmitted': return 'badge-pending-verify';
      case 'ReturnedForRework': return 'badge-rework';
      case 'Verified': return 'badge-verified';
      default: return 'badge-default';
    }
  }
}

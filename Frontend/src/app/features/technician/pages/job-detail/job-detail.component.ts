import { DatePipe } from '@angular/common';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { API_BASE_URL } from '../../../../core/auth/api-base-url.token';
import {
  TicketCompletionItem,
  WorkLogItem,
} from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';
import {
  TicketAttachment,
  TicketComment,
  TicketDetails,
  TicketHistoryItem,
} from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';
import { StatusTimelineComponent } from '../../../../shared/components/status-timeline/status-timeline.component';

@Component({
  selector: 'app-technician-job-detail',
  standalone: true,
  imports: [RouterLink, DatePipe, FormsModule, ReactiveFormsModule, StatusTimelineComponent],
  templateUrl: './job-detail.component.html',
  styleUrl: './job-detail.component.scss',
})
export class TechnicianJobDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly technicianService = inject(TechnicianService);
  private readonly ticketService = inject(TicketService);
  private readonly fb = inject(FormBuilder);
  readonly apiBaseUrl = inject(API_BASE_URL);

  readonly ticketId = signal<string>('');
  readonly ticket = signal<TicketDetails | null>(null);
  readonly workLogs = signal<WorkLogItem[]>([]);
  readonly completions = signal<TicketCompletionItem[]>([]);
  readonly attachments = signal<TicketAttachment[]>([]);
  readonly comments = signal<TicketComment[]>([]);
  readonly history = signal<TicketHistoryItem[]>([]);

  readonly isLoading = signal<boolean>(true);
  readonly isActionSubmitting = signal<boolean>(false);
  readonly isUploadingEvidence = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  // Modals
  readonly holdModalOpen = signal<boolean>(false);
  readonly holdReason = signal<string>('');

  readonly workLogModalOpen = signal<boolean>(false);
  readonly workLogForm = this.fb.nonNullable.group({
    description: ['', [Validators.required, Validators.minLength(5)]],
    timeSpentMinutes: [30, [Validators.required, Validators.min(1)]],
  });

  readonly completionModalOpen = signal<boolean>(false);
  readonly completionNotes = signal<string>('');
  readonly completionFile = signal<File | null>(null);

  // New Comment
  readonly newCommentContent = signal<string>('');
  readonly isInternalNote = signal<boolean>(false);

  async ngOnInit(): Promise<void> {
    const id = this.route.snapshot.paramMap.get('ticketId');
    if (!id) {
      this.errorMessage.set('Work order ticket ID not found.');
      this.isLoading.set(false);
      return;
    }

    this.ticketId.set(id);
    await this.loadAllJobData(id);
  }

  async loadAllJobData(id: string): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const [ticket, logs, comps, atts, comms, hist] = await Promise.all([
        this.ticketService.getTicketById(id),
        this.technicianService.getWorkLogs(id).catch(() => []),
        this.technicianService.getCompletions(id).catch(() => []),
        this.ticketService.getAttachments(id).catch(() => []),
        this.ticketService.getComments(id).catch(() => []),
        this.ticketService.getHistory(id).catch(() => []),
      ]);

      this.ticket.set(ticket);
      this.workLogs.set(logs);
      this.completions.set(comps);
      this.attachments.set(atts);
      this.comments.set(comms);
      this.history.set(hist);
    } catch {
      this.errorMessage.set('Could not load work order details.');
    } finally {
      this.isLoading.set(false);
    }
  }

  // Action Bar Methods
  async startWork(): Promise<void> {
    this.isActionSubmitting.set(true);
    this.errorMessage.set('');
    try {
      const updated = await this.technicianService.startWork(this.ticketId());
      this.ticket.set(updated);
      this.successMessage.set('Work started! Status moved to InProgress.');
      await this.loadAllJobData(this.ticketId());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to start work.');
    } finally {
      this.isActionSubmitting.set(false);
    }
  }

  openHoldModal(): void {
    this.holdReason.set('');
    this.holdModalOpen.set(true);
  }

  closeHoldModal(): void {
    this.holdModalOpen.set(false);
  }

  async confirmHold(): Promise<void> {
    const reason = this.holdReason().trim();
    if (!reason || this.isActionSubmitting()) return;

    this.isActionSubmitting.set(true);
    try {
      const updated = await this.technicianService.placeOnHold(this.ticketId(), reason);
      this.ticket.set(updated);
      this.closeHoldModal();
      this.successMessage.set('Work placed on hold.');
      await this.loadAllJobData(this.ticketId());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to place on hold.');
    } finally {
      this.isActionSubmitting.set(false);
    }
  }

  async resumeWork(): Promise<void> {
    this.isActionSubmitting.set(true);
    this.errorMessage.set('');
    try {
      const updated = await this.technicianService.resumeWork(this.ticketId());
      this.ticket.set(updated);
      this.successMessage.set('Work resumed! Status is InProgress.');
      await this.loadAllJobData(this.ticketId());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to resume work.');
    } finally {
      this.isActionSubmitting.set(false);
    }
  }

  openWorkLogModal(): void {
    this.workLogForm.reset({ description: '', timeSpentMinutes: 30 });
    this.workLogModalOpen.set(true);
  }

  closeWorkLogModal(): void {
    this.workLogModalOpen.set(false);
  }

  async submitWorkLog(): Promise<void> {
    if (this.workLogForm.invalid || this.isActionSubmitting()) return;

    this.isActionSubmitting.set(true);
    const { description, timeSpentMinutes } = this.workLogForm.getRawValue();

    try {
      const log = await this.technicianService.addWorkLog(this.ticketId(), {
        description,
        timeSpentMinutes,
      });
      this.workLogs.update((logs) => [log, ...logs]);
      this.closeWorkLogModal();
      this.successMessage.set('Labor hours and diagnostic log added.');
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to add work log.');
    } finally {
      this.isActionSubmitting.set(false);
    }
  }

  openCompletionModal(): void {
    this.completionNotes.set('');
    this.completionFile.set(null);
    this.completionModalOpen.set(true);
  }

  closeCompletionModal(): void {
    this.completionModalOpen.set(false);
  }

  onCompletionFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.completionFile.set(input.files[0]);
    }
  }

  async submitCompletion(): Promise<void> {
    if (this.isActionSubmitting()) return;

    this.isActionSubmitting.set(true);
    this.errorMessage.set('');
    const attachmentIds: string[] = [];

    try {
      const file = this.completionFile();
      if (file) {
        const att = await this.ticketService.uploadAttachment(this.ticketId(), file);
        attachmentIds.push(att.id);
      }

      await this.technicianService.submitCompletion(this.ticketId(), {
        completionNotes: this.completionNotes().trim() || undefined,
        attachmentIds: attachmentIds.length > 0 ? attachmentIds : undefined,
      });

      this.closeCompletionModal();
      this.successMessage.set(
        'Completion report submitted! Work order is now queued for independent supervisor verification.'
      );
      await this.loadAllJobData(this.ticketId());
    } catch (err: any) {
      this.errorMessage.set(err?.error?.detail ?? 'Failed to submit completion report.');
    } finally {
      this.isActionSubmitting.set(false);
    }
  }

  async uploadIntermediateEvidence(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    if (!input.files || input.files.length === 0 || this.isUploadingEvidence()) return;

    const file = input.files[0];
    if (file.size > 10 * 1024 * 1024) {
      this.errorMessage.set('Attachment file must be less than 10MB.');
      input.value = '';
      return;
    }

    this.isUploadingEvidence.set(true);
    this.errorMessage.set('');
    try {
      const att = await this.ticketService.uploadAttachment(this.ticketId(), file);
      this.attachments.update((list) => [...list, att]);
      this.successMessage.set('Field evidence uploaded successfully.');
    } catch {
      this.errorMessage.set('Failed to upload evidence.');
    } finally {
      this.isUploadingEvidence.set(false);
      input.value = '';
    }
  }

  async addComment(): Promise<void> {
    const content = this.newCommentContent().trim();
    if (!content) return;

    try {
      const isInternal = this.isInternalNote();
      const created = await this.ticketService.addComment(this.ticketId(), content, isInternal);
      this.comments.update((list) => [...list, created]);
      this.newCommentContent.set('');
      this.isInternalNote.set(false);
    } catch {
      this.errorMessage.set('Failed to post comment.');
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

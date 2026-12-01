import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NotificationService } from '../../../../core/notifications/notification.service';

interface PreferenceRow {
  type: string;
  label: string;
  description: string;
  inApp: boolean;
  email: boolean;
}

const EVENT_METADATA: { type: string; label: string; description: string }[] = [
  { type: 'TicketSubmitted', label: 'Ticket Submitted', description: 'When a new ticket is submitted and queued for review' },
  { type: 'TicketApproved', label: 'Ticket Approved', description: 'When a submitted ticket is approved for campus maintenance' },
  { type: 'TicketRejected', label: 'Ticket Rejected', description: 'When a ticket is rejected during triage review' },
  { type: 'PriorityChanged', label: 'Priority Changed', description: 'When a ticket priority is upgraded or adjusted' },
  { type: 'DuplicateConfirmed', label: 'Duplicate Linked', description: 'When a ticket is flagged and merged as a duplicate' },
  { type: 'TechnicianAssigned', label: 'Technician Assigned', description: 'When a technician is dispatched to handle the repair' },
  { type: 'TechnicianReassigned', label: 'Technician Reassigned', description: 'When a work assignment is transferred to another specialist' },
  { type: 'WorkStarted', label: 'Work Started', description: 'When field diagnostics and maintenance officially begin' },
  { type: 'WorkPlacedOnHold', label: 'Work Placed on Hold', description: 'When repairs pause due to parts, access, or schedule' },
  { type: 'WorkResumed', label: 'Work Resumed', description: 'When a paused job resumes on-site work' },
  { type: 'CompletionSubmitted', label: 'Completion Submitted', description: 'When technician submits repair photos for supervisor review' },
  { type: 'ReturnedForRework', label: 'Returned for Rework', description: 'When supervisor flags repair deficiency requiring rework' },
  { type: 'TicketResolved', label: 'Ticket Resolved', description: 'When work is independently verified and ticket resolved' },
  { type: 'ReopenRequestSubmitted', label: 'Reopen Requested', description: 'When a reporter requests to reopen a resolved ticket' },
  { type: 'TicketReopened', label: 'Ticket Reopened', description: 'When an administrator re-activates a resolved ticket' },
  { type: 'SlaWarning', label: 'SLA Warning', description: 'When a ticket resolution nears the policy SLA threshold' },
  { type: 'SlaBreached', label: 'SLA Breached', description: 'When a ticket exceeds the mandated resolution deadline' },
];

@Component({
  selector: 'app-notification-preferences',
  standalone: true,
  imports: [],
  templateUrl: './notification-preferences.component.html',
  styleUrl: './notification-preferences.component.scss',
})
export class NotificationPreferencesComponent implements OnInit {
  private readonly notificationService = inject(NotificationService);

  readonly rows = signal<PreferenceRow[]>([]);
  readonly isLoading = signal<boolean>(true);
  readonly isSaving = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  async ngOnInit(): Promise<void> {
    await this.loadPreferences();
  }

  async loadPreferences(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set('');
    try {
      const serverPrefs = await this.notificationService.getPreferences();

      const mapped: PreferenceRow[] = EVENT_METADATA.map((meta) => {
        const inAppPref = serverPrefs.find((p: any) => p.type === meta.type && p.channel === 1);
        const emailPref = serverPrefs.find((p: any) => p.type === meta.type && p.channel === 2);

        return {
          type: meta.type,
          label: meta.label,
          description: meta.description,
          inApp: inAppPref ? inAppPref.isEnabled : true,
          email: emailPref ? emailPref.isEnabled : true,
        };
      });

      this.rows.set(mapped);
    } catch {
      // Default fallback
      this.rows.set(
        EVENT_METADATA.map((m) => ({
          type: m.type,
          label: m.label,
          description: m.description,
          inApp: true,
          email: true,
        }))
      );
    } finally {
      this.isLoading.set(false);
    }
  }

  toggle(row: PreferenceRow, channel: 'inApp' | 'email'): void {
    row[channel] = !row[channel];
  }

  async save(): Promise<void> {
    this.isSaving.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');

    const payload: any[] = [];
    for (const r of this.rows()) {
      payload.push({ channel: 1, type: r.type, isEnabled: r.inApp });
      payload.push({ channel: 2, type: r.type, isEnabled: r.email });
    }

    try {
      await this.notificationService.updatePreferences(payload);
      this.successMessage.set('Preferences saved successfully.');
    } catch {
      this.errorMessage.set('Failed to save notification preferences. Please try again.');
    } finally {
      this.isSaving.set(false);
    }
  }
}

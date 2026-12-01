import { CommonModule, DatePipe } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import { TicketHistoryItem, TicketStatus } from '../../../core/tickets/ticket.models';

export interface StepperStage {
  id: string;
  label: string;
  isCompleted: boolean;
  isActive: boolean;
  isPending: boolean;
  isSpecial?: 'on-hold' | 'rejected';
}

export interface FormattedEventItem {
  id: string;
  icon: string;
  title: string;
  timestamp: string;
  note?: string | null;
  actor?: string | null;
  badgeClass: string;
}

@Component({
  selector: 'app-status-timeline',
  standalone: true,
  imports: [CommonModule, DatePipe],
  templateUrl: './status-timeline.component.html',
  styleUrl: './status-timeline.component.scss',
})
export class StatusTimelineComponent {
  readonly currentStatus = input.required<TicketStatus | string>();
  readonly createdAt = input<string | null | undefined>();
  readonly resolvedAt = input<string | null | undefined>();
  readonly history = input<TicketHistoryItem[]>([]);
  readonly supportReason = input<string | null | undefined>();
  readonly reopenReason = input<string | null | undefined>();

  // Canonical milestones (Spec §5.1 & §5.2)
  private readonly CANONICAL_STAGES = [
    { id: 'Submitted', label: 'Submitted' },
    { id: 'Approved', label: 'Approved' },
    { id: 'Assigned', label: 'Assigned' },
    { id: 'InProgress', label: 'In Progress' },
    { id: 'Resolved', label: 'Resolved' },
  ];

  readonly isOnHold = computed(() => this.currentStatus() === 'OnHold');
  readonly isRejected = computed(() => this.currentStatus() === 'Rejected');

  readonly currentStageIndex = computed(() => {
    const s = this.currentStatus();
    switch (s) {
      case 'Submitted':
        return 0;
      case 'Approved':
        return 1;
      case 'Assigned':
        return 2;
      case 'InProgress':
      case 'OnHold':
        return 3;
      case 'Resolved':
        return 4;
      case 'Rejected':
        return 0;
      default:
        return 0;
    }
  });

  readonly stages = computed<StepperStage[]>(() => {
    const activeIdx = this.currentStageIndex();
    const onHold = this.isOnHold();
    const rejected = this.isRejected();

    return this.CANONICAL_STAGES.map((stage, idx) => {
      let isCompleted = false;
      let isActive = false;
      let isPending = false;
      let special: 'on-hold' | 'rejected' | undefined = undefined;

      if (rejected) {
        if (idx === 0) isCompleted = true;
        else if (idx === 1) {
          isActive = true;
          special = 'rejected';
        } else {
          isPending = true;
        }
      } else {
        if (idx < activeIdx) {
          isCompleted = true;
        } else if (idx === activeIdx) {
          isActive = true;
          if (onHold && stage.id === 'InProgress') {
            special = 'on-hold';
          }
        } else {
          isPending = true;
        }
      }

      return {
        id: stage.id,
        label: stage.label,
        isCompleted,
        isActive,
        isPending,
        isSpecial: special,
      };
    });
  });

  readonly formattedEvents = computed<FormattedEventItem[]>(() => {
    const hist = this.history();
    const created = this.createdAt();
    const status = this.currentStatus();

    if (!hist || hist.length === 0) {
      return [
        {
          id: 'initial-creation',
          icon: '📝',
          title: `Ticket Submitted (${status})`,
          timestamp: created || new Date().toISOString(),
          note: 'Work order logged into campus facilities triage queue.',
          actor: 'Reporter',
          badgeClass: 'event--submitted',
        },
      ];
    }

    return hist.map((item, index) => {
      const type = item.eventType || item.newStatus || '';
      const { icon, title, badgeClass } = this.resolveEventMeta(type, item);
      const time = item.createdAtUtc || item.createdAt || created || new Date().toISOString();

      return {
        id: item.id || `hist-${index}`,
        icon,
        title,
        timestamp: time,
        note: item.description || item.reason || null,
        actor: item.changedByName || (item.actorUserId ? 'Authorized User' : null),
        badgeClass,
      };
    });
  });

  private resolveEventMeta(eventType: string, item: TicketHistoryItem): { icon: string; title: string; badgeClass: string } {
    switch (eventType) {
      case 'CentralSupportRequested':
        return { icon: '🤝', title: 'Central Support Requested', badgeClass: 'event--support' };
      case 'ReopenRequested':
        return { icon: '⚠️', title: 'Reopen Requested by Reporter', badgeClass: 'event--warning' };
      case 'Reopened':
        return { icon: '🔄', title: 'Ticket Reopened by Administration', badgeClass: 'event--info' };
      case 'ReopenRejected':
        return { icon: '❌', title: 'Reopen Request Declined', badgeClass: 'event--danger' };
      case 'Submitted':
        return { icon: '📝', title: 'Ticket Submitted', badgeClass: 'event--submitted' };
      case 'UnderReview':
        return { icon: '🔍', title: 'Under Administrative Review', badgeClass: 'event--info' };
      case 'Approved':
        return { icon: '✅', title: 'Approved for Dispatch', badgeClass: 'event--approved' };
      case 'Rejected':
        return { icon: '❌', title: 'Ticket Rejected', badgeClass: 'event--danger' };
      case 'Assigned':
        return { icon: '👤', title: 'Technician Assigned', badgeClass: 'event--dispatch' };
      case 'Reassigned':
        return { icon: '🔁', title: 'Technician Reassigned', badgeClass: 'event--dispatch' };
      case 'Started':
      case 'InProgress':
        return { icon: '🛠️', title: 'Work In Progress', badgeClass: 'event--progress' };
      case 'OnHold':
        return { icon: '⏸️', title: 'Work Placed On Hold', badgeClass: 'event--on-hold' };
      case 'Resumed':
        return { icon: '▶️', title: 'Work Resumed', badgeClass: 'event--progress' };
      case 'Completed':
        return { icon: '📋', title: 'Completed (Pending Verification)', badgeClass: 'event--completed' };
      case 'Verified':
        return { icon: '🎯', title: 'Work Verified & Resolved', badgeClass: 'event--resolved' };
      case 'Closed':
        return { icon: '🔒', title: 'Ticket Closed', badgeClass: 'event--closed' };
      case 'ReturnedForRework':
        return { icon: '↩️', title: 'Returned for Rework', badgeClass: 'event--warning' };
      case 'PriorityChanged':
        return { icon: '⚡', title: `Priority Updated to ${item.newValue || 'New Level'}`, badgeClass: 'event--info' };
      default:
        return {
          icon: '📌',
          title: item.newStatus ? `Status: ${item.newStatus}` : item.eventType || 'Status Update',
          badgeClass: 'event--default',
        };
    }
  }
}

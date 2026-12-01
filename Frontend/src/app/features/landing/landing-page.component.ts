import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

export interface CampusTelemetry {
  id: string;
  name: string;
  status: 'Operational' | 'Active Dispatch' | 'Scheduled Maintenance';
  statusType: 'success' | 'warning' | 'info';
  activeOrders: number;
  completedToday: number;
  slaCompliance: string;
  dutyTeam: string;
  currentAdvisory: string;
}

export interface TradeModule {
  id: string;
  name: string;
  code: string;
  slaTarget: string;
  description: string;
  scope: string[];
}

export interface FaqItem {
  question: string;
  answer: string;
}

@Component({
  selector: 'app-landing-page',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './landing-page.component.html',
  styleUrl: './landing-page.component.scss',
})
export class LandingPageComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly user = this.auth.user;
  readonly isAuthenticated = this.auth.isAuthenticated;

  readonly mobileNavOpen = signal<boolean>(false);
  readonly selectedCampusId = signal<string>('north');
  readonly selectedTradeId = signal<string>('hvac');
  readonly activeFaqIndex = signal<number | null>(0);

  readonly dashboardUrl = computed(() => {
    const user = this.user();
    if (!user) return '/auth/login';
    const roles = user.roles;
    if (roles.includes('SystemAdmin')) return '/system-admin/dashboard';
    if (roles.includes('CentralAdmin')) return '/central-admin/dashboard';
    if (roles.includes('CampusAdmin')) return '/campus-admin/dashboard';
    if (roles.includes('Technician')) return '/technician/dashboard';
    return '/reporter/dashboard';
  });

  readonly campuses: CampusTelemetry[] = [
    {
      id: 'north',
      name: 'North Campus',
      status: 'Operational',
      statusType: 'success',
      activeOrders: 8,
      completedToday: 14,
      slaCompliance: '99.4%',
      dutyTeam: 'Physical Sciences & Engineering Trades Guild',
      currentAdvisory: 'Science Hall Passenger Elevator #2 preventive routine concluded at 07:30 AM. Air handling pressure normalized.',
    },
    {
      id: 'south',
      name: 'South Campus',
      status: 'Operational',
      statusType: 'success',
      activeOrders: 5,
      completedToday: 11,
      slaCompliance: '98.8%',
      dutyTeam: 'Humanities & Student Center Plant Team',
      currentAdvisory: 'Fine Arts complex chiller cycle calibrated to standard 21.5°C operating threshold. Standard filtration sweep active.',
    },
    {
      id: 'downtown',
      name: 'Downtown Medical Annex',
      status: 'Operational',
      statusType: 'success',
      activeOrders: 3,
      completedToday: 9,
      slaCompliance: '99.8%',
      dutyTeam: 'Clinical & Bio-Safety Operations Team',
      currentAdvisory: 'Cleanroom positive-air pressure certified compliant. Clinic autoclaves and medical utility backups verified.',
    },
  ];

  readonly trades: TradeModule[] = [
    {
      id: 'hvac',
      name: 'HVAC & Climate Control',
      code: 'TRD-HVAC',
      slaTarget: '< 45m Emergency',
      description: 'Chilled water lines, variable air volume (VAV) controllers, classroom climate regulation, and lab ventilation hoods.',
      scope: ['Lecture hall temperature extremes', 'Lab fume hood airflow sensors', 'Compressor & chiller servicing', 'Air filtration replacement'],
    },
    {
      id: 'electrical',
      name: 'Electrical & Power Systems',
      code: 'TRD-ELEC',
      slaTarget: '< 45m Emergency',
      description: 'Primary power distribution panels, classroom illumination, floor power boxes, emergency egress signage, and circuit breakers.',
      scope: ['Dead receptacles & bench power', 'Flickering LED arrays & ballasts', 'Tripped distribution breakers', 'Emergency exit light testing'],
    },
    {
      id: 'plumbing',
      name: 'Hydraulics & Plumbing',
      code: 'TRD-PLMB',
      slaTarget: '< 45m Emergency',
      description: 'Potable water feeds, sanitary drainage mains, lab neutralization basins, eyewash safety stations, and restroom fixtures.',
      scope: ['Overflowing restroom fixtures', 'Drinking fountain pressure loss', 'Lab drainage clogs & traps', 'Pipe burst & leak containment'],
    },
    {
      id: 'elevators',
      name: 'Vertical Transportation',
      code: 'TRD-ELEV',
      slaTarget: '< 30m Priority',
      description: 'Traction and hydraulic passenger elevators, freight hoists, wheelchair platform lifts, and automated ADA access doorways.',
      scope: ['Elevator cab out-of-service', 'ADA door operator sensor faults', 'Stairway wheelchair lift stops', 'Call button & chime repairs'],
    },
    {
      id: 'structural',
      name: 'Hardware & Structural',
      code: 'TRD-STRC',
      slaTarget: '24h Standard',
      description: 'Electronic access control hardware, fire barrier doors, auditorium tiered seating, windows, and perimeter safety barriers.',
      scope: ['Electronic latch failure', 'Fire door closer malfunction', 'Damaged classroom seating', 'Window latching mechanisms'],
    },
  ];

  readonly faqs: FaqItem[] = [
    {
      question: 'Who can submit a maintenance ticket on FixMyCampus?',
      answer:
        'All active university students, faculty members, researchers, and campus staff authenticate using standard University Single Sign-On (SSO). No external account or registration is required.',
    },
    {
      question: 'How does the platform guarantee prompt technician response?',
      answer:
        'Tickets are automatically triaged by building location and certified trade. Life-safety hazards and class disruptions trigger urgent dispatch protocols under 45 minutes (§8.6), while routine cosmetic repairs follow 24–48 hour resolution targets.',
    },
    {
      question: 'What is the Two-Person Verification Rule (§4.17)?',
      answer:
        'A field technician cannot unilaterally close a ticket. Once physical labor and replacement parts are logged, an independent campus facilities supervisor must inspect and approve the repair before the ticket is officially closed in the ledger.',
    },
    {
      question: 'What happens if multiple people report the same issue?',
      answer:
        'Our deduplication engine links secondary reports to the active master ticket. You remain subscribed and receive real-time notification updates when the repair is completed, avoiding duplicate technician dispatches.',
    },
    {
      question: 'Where should I report laptop, printer, or Wi-Fi connectivity problems?',
      answer:
        'FixMyCampus manages physical building infrastructure only. For personal computers, staff workstations, campus printers, or Wi-Fi drops, please contact the University IT Helpdesk at Ext. 4357 (it.university.edu).',
    },
  ];

  readonly activeCampus = computed(() => {
    return this.campuses.find((c) => c.id === this.selectedCampusId()) ?? this.campuses[0];
  });

  readonly activeTrade = computed(() => {
    return this.trades.find((t) => t.id === this.selectedTradeId()) ?? this.trades[0];
  });

  async ngOnInit(): Promise<void> {
    try {
      await this.auth.restoreSession();
    } catch {
      // Unauthenticated visitor
    }
  }

  selectCampus(id: string): void {
    this.selectedCampusId.set(id);
  }

  selectTrade(id: string): void {
    this.selectedTradeId.set(id);
  }

  toggleFaq(index: number): void {
    this.activeFaqIndex.update((curr) => (curr === index ? null : index));
  }

  toggleMobileNav(): void {
    this.mobileNavOpen.update((open) => !open);
  }

  closeMobileNav(): void {
    this.mobileNavOpen.set(false);
  }

  scrollTo(sectionId: string): void {
    this.closeMobileNav();
    const element = document.getElementById(sectionId);
    if (element) {
      element.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
  }

  async goToAuthOrDashboard(): Promise<void> {
    this.closeMobileNav();
    if (this.isAuthenticated()) {
      await this.router.navigateByUrl(this.dashboardUrl());
    } else {
      await this.router.navigateByUrl('/auth/login');
    }
  }
}

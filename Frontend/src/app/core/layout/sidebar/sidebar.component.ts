import { Component, computed, inject, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../auth/auth.service';

interface NavItem {
  label: string;
  path: string;
  icon: string;
  badge?: number;
}

interface NavSection {
  title: string;
  items: NavItem[];
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
})
export class SidebarComponent {
  private readonly auth = inject(AuthService);

  readonly isOpen = input<boolean>(true);
  readonly isMobileOpen = input<boolean>(false);
  readonly closeMobile = output<void>();

  readonly user = this.auth.user;

  readonly isStudentOrStaff = computed(() => {
    return this.auth.hasAnyRole(['Student', 'Staff']);
  });

  readonly isTechnician = computed(() => {
    return this.auth.hasAnyRole(['Technician']);
  });

  readonly isCampusAdmin = computed(() => {
    return this.auth.hasAnyRole(['CampusAdmin']);
  });

  readonly isCentralAdmin = computed(() => {
    return this.auth.hasAnyRole(['CentralAdmin']);
  });

  readonly isSystemAdmin = computed(() => {
    return this.auth.hasAnyRole(['SystemAdmin']);
  });

  onLinkClick(): void {
    this.closeMobile.emit();
  }
}

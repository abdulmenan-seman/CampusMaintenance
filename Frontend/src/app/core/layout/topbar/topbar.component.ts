import { DatePipe } from '@angular/common';
import { Component, computed, inject, output, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../auth/auth.service';
import { NotificationService } from '../../notifications/notification.service';
import { NotificationItem } from '../../notifications/notification.models';

@Component({
  selector: 'app-topbar',
  standalone: true,
  imports: [RouterLink, DatePipe],
  templateUrl: './topbar.component.html',
  styleUrl: './topbar.component.scss',
})
export class TopbarComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly notifications = inject(NotificationService);

  readonly toggleMenu = output<void>();

  readonly currentUser = this.auth.user;
  readonly accountMenuOpen = signal<boolean>(false);
  readonly notificationMenuOpen = signal<boolean>(false);

  readonly userInitial = computed(() => {
    const user = this.currentUser();
    if (!user || !user.email) return 'U';
    return user.email.slice(0, 1).toUpperCase();
  });

  readonly primaryRole = computed(() => {
    const user = this.currentUser();
    if (!user || !user.roles || user.roles.length === 0) return 'User';
    return user.roles[0];
  });

  readonly roleContextTitle = computed(() => {
    const role = this.primaryRole();
    switch (role) {
      case 'SystemAdmin': return 'System Administrator';
      case 'CentralAdmin': return 'Central Oversight';
      case 'CampusAdmin': return 'Campus Operations';
      case 'Technician': return 'Maintenance Specialist';
      case 'Student': return 'Student Portal';
      case 'Staff': return 'Staff Portal';
      default: return 'FixMyCampus';
    }
  });

  onToggleSidebar(): void {
    this.toggleMenu.emit();
  }

  toggleAccountMenu(): void {
    this.accountMenuOpen.update((open) => !open);
    if (this.accountMenuOpen()) {
      this.notificationMenuOpen.set(false);
    }
  }

  toggleNotificationMenu(): void {
    this.notificationMenuOpen.update((open) => !open);
    if (this.notificationMenuOpen()) {
      this.accountMenuOpen.set(false);
    }
  }

  closeMenus(): void {
    this.accountMenuOpen.set(false);
    this.notificationMenuOpen.set(false);
  }

  async onNotificationClick(item: NotificationItem): Promise<void> {
    if (!item.isRead) {
      await this.notifications.markAsRead(item.id);
    }
    this.closeMenus();
    if (item.targetUrl) {
      await this.router.navigateByUrl(item.targetUrl);
    }
  }

  async markAllRead(): Promise<void> {
    await this.notifications.markAllAsRead();
  }

  getProfileRoute(): string {
    const role = this.primaryRole();
    if (role === 'Technician') return '/technician/profile';
    return '/reporter/profile';
  }

  async logout(): Promise<void> {
    this.closeMenus();
    await this.auth.logout();
    await this.router.navigate(['/auth/login']);
  }
}

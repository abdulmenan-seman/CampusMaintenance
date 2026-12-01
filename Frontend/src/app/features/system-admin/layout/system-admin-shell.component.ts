import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-system-admin-shell',
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './system-admin-shell.component.html',
  styleUrl: './system-admin-shell.component.scss',
})
export class SystemAdminShellComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly currentUser = this.auth.user;
  readonly sidebarOpen = signal(true);
  readonly mobileSidebarOpen = signal(false);
  readonly accountMenuOpen = signal(false);
  readonly logoutError = signal('');

  toggleSidebar(): void {
    if (window.matchMedia('(max-width: 760px)').matches) {
      this.mobileSidebarOpen.update((open) => !open);
      return;
    }

    this.sidebarOpen.update((open) => !open);
  }

  closeMobileSidebar(): void {
    this.mobileSidebarOpen.set(false);
  }

  toggleAccountMenu(): void {
    this.accountMenuOpen.update((open) => !open);
  }

  async logout(): Promise<void> {
    this.logoutError.set('');
    try {
      await this.auth.logout();
    } catch {
      this.logoutError.set('Could not confirm sign-out with the server. Your local session was cleared.');
    } finally {
      await this.router.navigate(['/auth/login']);
    }
  }
}

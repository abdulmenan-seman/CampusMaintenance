import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'app-role-demo-page',
  imports: [RouterLink, RouterLinkActive],
  template: `
    <main class="demo-page">
      <header>
        <p class="eyebrow">TEMPORARY AUTHORIZATION CHECK</p>
        <h1>Role-protected route</h1>
        <p>
          @if (requiredRole) {
            This route requires the <strong>{{ requiredRole }}</strong> role.
          } @else {
            Choose one of the role-protected routes below.
          }
        </p>
      </header>
      <nav aria-label="Role test routes">
        @for (route of roleRoutes; track route.path) {
          <a
            [routerLink]="['/auth/role-demo', route.path]"
            routerLinkActive="active"
            [ariaCurrentWhenActive]="'page'"
          >
            {{ route.role }}
          </a>
        }
      </nav>
      <p class="note">
        Routes use the signed-in user's roles from the API. This page does not
        simulate or grant roles; remove the temporary route when the feature
        dashboards are ready.
      </p>
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; color: #17212b; }
    .demo-page { max-width: 900px; margin: 0 auto; padding: 48px 24px; }
    .eyebrow { color: #087c68; font-size: 12px; font-weight: 800; letter-spacing: .12em; }
    h1 { margin-bottom: 8px; font-size: 30px; }
    nav { display: flex; flex-wrap: wrap; gap: 10px; margin: 30px 0; }
    nav a { padding: 10px 14px; border: 1px solid #d5dfe3; border-radius: 8px; color: #34434c; text-decoration: none; }
    nav a.active { border-color: #087c68; background: #e8f5f1; color: #075e50; }
    .note { max-width: 660px; color: #65717a; line-height: 1.6; }
  `,
})
export class RoleDemoPageComponent {
  private readonly route = inject(ActivatedRoute);
  readonly requiredRole = this.route.snapshot.data['requiredRole'] as string | undefined;
  readonly roleRoutes = [
    { path: 'system-admin', role: 'SystemAdmin' },
    { path: 'central-admin', role: 'CentralAdmin' },
    { path: 'campus-admin', role: 'CampusAdmin' },
    { path: 'technician', role: 'Technician' },
    { path: 'staff', role: 'Staff' },
    { path: 'student', role: 'Student' },
  ];
}

import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  selector: 'app-auth-status',
  imports: [RouterLink],
  template: `
    <main class="status-page">
      <section>
        <h1>{{ title }}</h1>
        <p>{{ message }}</p>
        <a routerLink="/auth/login">Return to sign in</a>
      </section>
    </main>
  `,
  styles: `
    :host { display: block; min-height: 100vh; color: #17212b; }
    .status-page { min-height: 100vh; display: grid; place-items: center; padding: 24px; background: #f3f6f8; }
    section { width: min(100%, 560px); padding: 36px; border: 1px solid #e1e7eb; border-radius: 16px; background: white; }
    p { color: #65717a; line-height: 1.6; }
    a { color: #087c68; }
  `,
})
export class AuthStatusComponent {
  private readonly route = inject(ActivatedRoute);
  readonly title = this.route.snapshot.data['title'] as string;
  readonly message = this.route.snapshot.data['message'] as string;
}

import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../../core/auth/auth.service';
import { TechnicianDetails } from '../../../../core/technicians/technician.models';
import { TechnicianService } from '../../../../core/technicians/technician.service';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-technician-profile',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './technician-profile.component.html',
  styleUrl: './technician-profile.component.scss',
})
export class TechnicianProfileComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly technicianService = inject(TechnicianService);
  private readonly ticketService = inject(TicketService);
  private readonly fb = inject(FormBuilder);

  readonly user = this.auth.user;
  readonly profile = signal<TechnicianDetails | null>(null);
  readonly skillNames = signal<string[]>([]);
  readonly campusNames = signal<string[]>([]);
  readonly isLoadingProfile = signal<boolean>(true);

  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly successMessage = signal<string>('');

  readonly passwordForm = this.fb.nonNullable.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(8)]],
    confirmNewPassword: ['', Validators.required],
  });

  async ngOnInit(): Promise<void> {
    await this.loadProfile();
  }

  async loadProfile(): Promise<void> {
    this.isLoadingProfile.set(true);
    try {
      const [profileData, allSkills, allCampuses] = await Promise.all([
        this.technicianService.getMyProfile().catch(() => null),
        this.technicianService.getSkills().catch(() => []),
        this.ticketService.getCampuses().catch(() => []),
      ]);

      this.profile.set(profileData);

      if (profileData) {
        // Map skills
        const skillsMap = new Map(allSkills.map((s) => [s.id, s.name]));
        const resolvedSkills = profileData.skillIds
          .map((id) => skillsMap.get(id))
          .filter((name): name is string => !!name);
        this.skillNames.set(resolvedSkills);

        // Map authorized campuses
        const campusMap = new Map(allCampuses.map((c) => [c.id, `${c.name} (${c.code})`]));
        const resolvedCampuses = (profileData.campusAuthorizations || [])
          .filter((ca) => !ca.authorizationStatus || ca.authorizationStatus === 'Active')
          .map((ca) => campusMap.get(ca.campusId) ?? ca.campusName ?? 'Authorized Campus');
        this.campusNames.set(resolvedCampuses);
      }
    } catch {
      // Profile load fallback
    } finally {
      this.isLoadingProfile.set(false);
    }
  }

  async changePassword(): Promise<void> {
    this.errorMessage.set('');
    this.successMessage.set('');

    if (this.passwordForm.invalid || this.isSubmitting()) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    const { currentPassword, newPassword, confirmNewPassword } = this.passwordForm.getRawValue();

    if (newPassword !== confirmNewPassword) {
      this.errorMessage.set('New password and confirmation do not match.');
      return;
    }

    this.isSubmitting.set(true);
    try {
      await this.auth.changePassword({
        currentPassword,
        newPassword,
        confirmNewPassword,
      });

      this.successMessage.set('Password updated successfully.');
      this.passwordForm.reset();
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to update password.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }
}

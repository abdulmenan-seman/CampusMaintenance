import { Component, inject, OnInit, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import {
  BuildingItem,
  CampusItem,
  CategoryItem,
  CreateTicketRequest,
} from '../../../../core/tickets/ticket.models';
import { TicketService } from '../../../../core/tickets/ticket.service';

@Component({
  selector: 'app-submit-ticket',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './submit-ticket.component.html',
  styleUrl: './submit-ticket.component.scss',
})
export class SubmitTicketComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly ticketService = inject(TicketService);
  private readonly router = inject(Router);

  readonly campuses = signal<CampusItem[]>([]);
  readonly buildings = signal<BuildingItem[]>([]);
  readonly categories = signal<CategoryItem[]>([]);

  readonly isLoadingOptions = signal<boolean>(true);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string>('');
  readonly selectedFile = signal<File | null>(null);

  readonly form = this.fb.nonNullable.group({
    campusId: ['', Validators.required],
    buildingId: ['', Validators.required],
    room: [''],
    categoryId: ['', Validators.required],
    title: ['', [Validators.required, Validators.minLength(5), Validators.maxLength(100)]],
    description: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(2000)]],
    priority: ['Medium'],
  });

  async ngOnInit(): Promise<void> {
    await this.loadInitialData();

    // Re-fetch buildings when campus changes
    this.form.controls.campusId.valueChanges.subscribe(async (campusId) => {
      this.form.controls.buildingId.setValue('');
      if (campusId) {
        await this.loadBuildings(campusId);
      } else {
        this.buildings.set([]);
      }
    });
  }

  private async loadInitialData(): Promise<void> {
    this.isLoadingOptions.set(true);
    this.errorMessage.set('');
    try {
      const [campuses, categories] = await Promise.all([
        this.ticketService.getCampuses(),
        this.ticketService.getCategories(),
      ]);
      this.campuses.set(campuses);
      this.categories.set(categories);

      // Auto-select first campus if only 1 exists
      if (campuses.length === 1) {
        this.form.controls.campusId.setValue(campuses[0].id);
      }
    } catch {
      this.errorMessage.set('Could not load campus and category options. Please refresh.');
    } finally {
      this.isLoadingOptions.set(false);
    }
  }

  private async loadBuildings(campusId: string): Promise<void> {
    try {
      const buildings = await this.ticketService.getBuildings(campusId);
      this.buildings.set(buildings);
    } catch {
      this.buildings.set([]);
    }
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      const file = input.files[0];
      if (file.size > 10 * 1024 * 1024) {
        this.errorMessage.set('Attachment file must be less than 10MB.');
        return;
      }
      this.selectedFile.set(file);
    }
  }

  removeFile(): void {
    this.selectedFile.set(null);
  }

  async submit(): Promise<void> {
    this.errorMessage.set('');
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    const raw = this.form.getRawValue();

    const request: CreateTicketRequest = {
      title: raw.title,
      description: raw.description,
      campusId: raw.campusId,
      buildingId: raw.buildingId,
      room: raw.room || undefined,
      categoryId: raw.categoryId,
      priority: raw.priority as any,
    };

    try {
      const createdTicket = await this.ticketService.createTicket(request);

      // Upload attachment if selected
      const file = this.selectedFile();
      if (file) {
        try {
          await this.ticketService.uploadAttachment(createdTicket.id, file);
        } catch {
          // File upload failure shouldn't prevent navigation to the created ticket
        }
      }

      await this.router.navigate(['/reporter/tickets', createdTicket.id]);
    } catch (err: any) {
      this.errorMessage.set(
        err?.error?.detail ?? err?.error?.title ?? 'Failed to submit maintenance request. Please verify inputs.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }
}

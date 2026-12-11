import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';
import { UiNotificationService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-customer-profile',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Customer Profile</h1>
          <p class="page-subtitle">Keep your contact and property details up to date</p>
        </div>
      </div>

      <form [formGroup]="form" (ngSubmit)="save()" class="glass-card form-grid">
        <div class="form-field">
          <label>Full Name</label>
          <input class="form-control" formControlName="fullName" />
        </div>
        <div class="form-field">
          <label>Email</label>
          <input class="form-control" [value]="email()" disabled />
        </div>
        <div class="form-field">
          <label>Phone Number</label>
          <input class="form-control" formControlName="phoneNumber" />
        </div>
        <div class="form-field">
          <label>Address</label>
          <input class="form-control" formControlName="address" />
        </div>
        <div class="form-field">
          <label>City</label>
          <input class="form-control" formControlName="city" />
        </div>
        <div class="form-field">
          <label>State</label>
          <input class="form-control" formControlName="state" />
        </div>
        <div class="form-field">
          <label>Postal Code</label>
          <input class="form-control" formControlName="postalCode" />
        </div>
        <div class="form-field">
          <label>Property Type</label>
          <input class="form-control" formControlName="propertyType" />
        </div>
        <div class="form-field">
          <label>Utility Provider</label>
          <input class="form-control" formControlName="utilityProvider" />
        </div>

        <div class="submit-row">
          <button type="submit" class="btn btn-primary" [disabled]="saving() || form.invalid">
            {{ saving() ? 'Saving...' : 'Save Profile Changes' }}
          </button>
        </div>
      </form>
    </div>
  `,
  styles: [`.submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; }`]
})
export class CustomerProfileComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly email = signal('');
  readonly saving = signal(false);

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    phoneNumber: ['', [Validators.required]],
    address: [''],
    city: [''],
    state: [''],
    postalCode: [''],
    propertyType: [''],
    utilityProvider: ['']
  });

  ngOnInit(): void {
    this.auth.getProfile().subscribe(p => {
      this.email.set(p.email);
      this.form.patchValue({
        fullName: p.fullName,
        phoneNumber: p.phoneNumber,
        address: p.address ?? '',
        city: p.city ?? '',
        state: p.state ?? '',
        postalCode: p.postalCode ?? '',
        propertyType: p.propertyType ?? '',
        utilityProvider: p.utilityProvider ?? ''
      });
    });
  }

  save(): void {
    if (this.form.invalid) return;
    this.saving.set(true);
    this.auth.updateProfile(this.form.getRawValue()).subscribe({
      next: () => {
        this.saving.set(false);
        this.notify.success('Profile updated successfully.');
      },
      error: () => this.saving.set(false)
    });
  }
}

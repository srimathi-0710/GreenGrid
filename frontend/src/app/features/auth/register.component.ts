import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { UiNotificationService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="reg-wrap">
      <div class="glass-card reg-card animate-in">
        <div class="page-header">
          <div>
            <h2 class="page-title">Customer Registration</h2>
            <p class="page-subtitle">Join GreenGrid Solar to apply for rooftop subsidies &amp; track installations</p>
          </div>
          <a routerLink="/login" class="btn btn-outline btn-sm">Already registered? Sign In</a>
        </div>

        <div class="alert-banner alert-success" *ngIf="successMessage()">
          ✓ {{ successMessage() }}
        </div>

        <form [formGroup]="form" (ngSubmit)="submit()" class="form-grid">
          <div class="form-field">
            <label>Full Name</label>
            <input class="form-control" formControlName="fullName" placeholder="Jordan Blake" />
            <span class="field-error" *ngIf="form.controls.fullName.touched && form.controls.fullName.invalid">Minimum 2 characters required.</span>
          </div>

          <div class="form-field">
            <label>Email Address</label>
            <input type="email" class="form-control" formControlName="email" placeholder="jordan@example.com" />
            <span class="field-error" *ngIf="form.controls.email.touched && form.controls.email.invalid">Valid email required.</span>
          </div>

          <div class="form-field">
            <label>Phone Number</label>
            <input class="form-control" formControlName="phoneNumber" placeholder="+1-555-0199" />
            <span class="field-error" *ngIf="form.controls.phoneNumber.touched && form.controls.phoneNumber.invalid">Valid phone required (7-20 digits).</span>
          </div>

          <div class="form-field">
            <label>Password (min 8 chars)</label>
            <input type="password" class="form-control" formControlName="password" placeholder="At least 8 characters" />
            <span class="field-error" *ngIf="form.controls.password.touched && form.controls.password.invalid">Minimum 8 characters required.</span>
          </div>

          <div class="form-field">
            <label>Street Address</label>
            <input class="form-control" formControlName="address" placeholder="120 Sunbeam Ave" />
          </div>

          <div class="form-field">
            <label>City</label>
            <input class="form-control" formControlName="city" placeholder="Austin" />
          </div>

          <div class="form-field">
            <label>State / Region</label>
            <input class="form-control" formControlName="state" placeholder="TX" />
          </div>

          <div class="form-field">
            <label>Postal Code</label>
            <input class="form-control" formControlName="postalCode" placeholder="78701" />
          </div>

          <div class="form-field">
            <label>Property Type</label>
            <select class="form-control" formControlName="propertyType">
              <option value="Residential">Residential</option>
              <option value="Commercial">Commercial</option>
              <option value="Community">Community / HOA</option>
            </select>
          </div>

          <div class="form-field">
            <label>Utility Provider</label>
            <input class="form-control" formControlName="utilityProvider" placeholder="Austin Energy" />
          </div>

          <div class="submit-row">
            <button type="submit" class="btn btn-primary" [disabled]="submitting() || form.invalid">
              {{ submitting() ? 'Creating Account...' : 'Create Account' }}
            </button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .reg-wrap { max-width: 820px; margin: 2rem auto; padding: 0 1rem; }
    .reg-card { padding: 1.85rem; }
    .submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; margin-top: 0.5rem; }
  `]
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notify = inject(UiNotificationService);

  readonly submitting = signal(false);
  readonly successMessage = signal('');

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['', [Validators.required, Validators.pattern(/^\+?[0-9\-\s\(\)]{7,20}$/)]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    address: ['', [Validators.required, Validators.minLength(5)]],
    city: ['', [Validators.required, Validators.minLength(2)]],
    state: ['', [Validators.required, Validators.minLength(2)]],
    postalCode: ['', [Validators.required, Validators.pattern(/^[A-Za-z0-9\-\s]{4,12}$/)]],
    propertyType: ['Residential'],
    utilityProvider: ['GridPower']
  });

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.successMessage.set('');
    this.auth.register(this.form.getRawValue()).subscribe({
      next: res => {
        this.submitting.set(false);
        this.successMessage.set('Registration successful! Redirecting to your Solar Dashboard...');
        this.notify.success('Account created! Welcome to GreenGrid Solar.');
        setTimeout(() => {
          this.router.navigate([this.auth.getDefaultRouteForRole(res.role)]);
        }, 700);
      },
      error: () => this.submitting.set(false)
    });
  }
}

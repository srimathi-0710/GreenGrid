import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { UiNotificationService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="auth-shell">
      <div class="auth-hero glass-dark animate-in">
        <span class="hero-badge">☀ Clean Rooftop Energy</span>
        <h1>GreenGrid Solar Management</h1>
        <p>Track rooftop subsidies, schedule certified PV inspections, unlock the <strong>18% Green Rebate</strong>, and monitor live installations.</p>

        <div class="demo-box">
          <div class="demo-title">Quick Demo Role Sign-In</div>
          <div class="demo-grid">
            <button type="button" class="btn btn-sm btn-solar" (click)="fillDemo('customer@greengrid.solar', 'Customer@1234')">Customer</button>
            <button type="button" class="btn btn-sm btn-outline" (click)="fillDemo('engineer1@greengrid.solar', 'Engineer@1234')">Engineer</button>
            <button type="button" class="btn btn-sm btn-outline" (click)="fillDemo('staff@greengrid.solar', 'Staff@1234')">Office Staff</button>
            <button type="button" class="btn btn-sm btn-outline" (click)="fillDemo('admin@greengrid.solar', 'Admin@1234')">Admin</button>
          </div>
        </div>
      </div>

      <div class="auth-card glass-card animate-in">
        <h2>Sign In</h2>
        <p class="sub">Access your GreenGrid Solar portal</p>

        <form [formGroup]="form" (ngSubmit)="submit()" class="auth-form">
          <div class="form-field">
            <label for="email">Email Address</label>
            <input id="email" type="email" class="form-control" formControlName="email" placeholder="you@example.com" />
            <span class="field-error" *ngIf="form.controls.email.touched && form.controls.email.invalid">Enter a valid email address.</span>
          </div>

          <div class="form-field">
            <label for="password">Password</label>
            <input id="password" type="password" class="form-control" formControlName="password" placeholder="Enter password" />
            <span class="field-error" *ngIf="form.controls.password.touched && form.controls.password.invalid">Password is required.</span>
          </div>

          <button type="submit" class="btn btn-primary" [disabled]="submitting() || form.invalid">
            {{ submitting() ? 'Signing in...' : 'Sign In to Portal' }}
          </button>
        </form>

        <div class="auth-links">
          <a routerLink="/forgot-password">Forgot password?</a>
          <a routerLink="/register">Create Customer Account &rarr;</a>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .auth-shell {
      max-width: 980px;
      margin: 2.5rem auto;
      padding: 0 1rem;
      display: grid;
      grid-template-columns: 1.1fr 1fr;
      gap: 1.5rem;
      align-items: stretch;
    }
    .auth-hero { padding: 2.2rem; display: flex; flex-direction: column; justify-content: center; gap: 1rem; }
    .hero-badge {
      width: fit-content;
      background: rgba(250, 204, 21, 0.18);
      color: #fde047;
      padding: 0.3rem 0.75rem;
      border-radius: 999px;
      font-size: 0.78rem;
      font-weight: 700;
    }
    .auth-hero h1 { font-size: 2rem; color: #fff; }
    .auth-hero p { color: rgba(255,255,255,0.82); line-height: 1.55; margin: 0; }
    .demo-box {
      margin-top: 0.75rem;
      padding: 1rem;
      border-radius: 14px;
      background: rgba(255,255,255,0.08);
      border: 1px solid rgba(255,255,255,0.14);
    }
    .demo-title { font-size: 0.76rem; font-weight: 700; text-transform: uppercase; color: #fde047; margin-bottom: 0.6rem; }
    .demo-grid { display: flex; flex-wrap: wrap; gap: 0.5rem; }
    .demo-grid .btn-outline { color: #fff; border-color: rgba(255,255,255,0.3); background: rgba(255,255,255,0.08); }
    .auth-card { padding: 2rem; display: flex; flex-direction: column; justify-content: center; }
    .sub { color: var(--gg-text-muted); margin: 0 0 1.25rem; font-size: 0.9rem; }
    .auth-form { display: flex; flex-direction: column; gap: 1rem; }
    .auth-links {
      margin-top: 1.25rem;
      display: flex;
      justify-content: space-between;
      font-size: 0.84rem;
    }
    .auth-links a { color: var(--gg-emerald-600); font-weight: 600; text-decoration: none; }
    @media (max-width: 820px) { .auth-shell { grid-template-columns: 1fr; } }
  `]
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly notify = inject(UiNotificationService);

  readonly submitting = signal(false);

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  fillDemo(email: string, password: string): void {
    this.form.patchValue({ email, password });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    const { email, password } = this.form.getRawValue();
    this.auth.login(email, password).subscribe({
      next: res => {
        this.submitting.set(false);
        this.notify.success(`Signed in as ${res.fullName} (${res.role}).`, 'Welcome back');
        this.router.navigate([this.auth.getDefaultRouteForRole(res.role)]);
      },
      error: () => this.submitting.set(false)
    });
  }
}

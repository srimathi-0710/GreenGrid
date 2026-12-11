import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { UiNotificationService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="fp-wrap">
      <div class="glass-card fp-card animate-in">
        <h2>Reset Your Password</h2>
        <p class="sub">Request a password reset code and update your credentials.</p>

        <form [formGroup]="requestForm" (ngSubmit)="requestCode()" class="stack" *ngIf="!codeSent()">
          <div class="form-field">
            <label>Registered Email</label>
            <input type="email" class="form-control" formControlName="email" placeholder="you@example.com" />
          </div>
          <button type="submit" class="btn btn-primary" [disabled]="requestForm.invalid">Send Reset Code</button>
        </form>

        <form [formGroup]="resetForm" (ngSubmit)="resetPassword()" class="stack" *ngIf="codeSent()">
          <div class="form-field">
            <label>Email</label>
            <input type="email" class="form-control" formControlName="email" />
          </div>
          <div class="form-field">
            <label>Reset Code</label>
            <input class="form-control" formControlName="token" placeholder="Enter 12-char code" />
          </div>
          <div class="form-field">
            <label>New Password (min 8 chars)</label>
            <input type="password" class="form-control" formControlName="newPassword" />
          </div>
          <button type="submit" class="btn btn-primary" [disabled]="resetForm.invalid">Update Password</button>
        </form>

        <div class="back-link">
          <a routerLink="/login">&larr; Back to Sign In</a>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .fp-wrap { max-width: 460px; margin: 3rem auto; padding: 0 1rem; }
    .fp-card { padding: 1.85rem; }
    .sub { color: var(--gg-text-muted); margin-bottom: 1.25rem; font-size: 0.9rem; }
    .stack { display: flex; flex-direction: column; gap: 1rem; }
    .back-link { margin-top: 1.25rem; font-size: 0.85rem; }
    .back-link a { color: var(--gg-emerald-600); font-weight: 600; text-decoration: none; }
  `]
})
export class ForgotPasswordComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly notify = inject(UiNotificationService);

  readonly codeSent = signal(false);

  readonly requestForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]]
  });

  readonly resetForm = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    token: ['', [Validators.required]],
    newPassword: ['', [Validators.required, Validators.minLength(8)]]
  });

  requestCode(): void {
    const email = this.requestForm.getRawValue().email;
    this.auth.forgotPassword(email).subscribe(res => {
      this.notify.success(res.message);
      this.resetForm.patchValue({ email });
      this.codeSent.set(true);
    });
  }

  resetPassword(): void {
    const { email, token, newPassword } = this.resetForm.getRawValue();
    this.auth.resetPassword(email, token, newPassword).subscribe(() => {
      this.notify.success('Password updated! You can now sign in.');
      this.codeSent.set(false);
    });
  }
}

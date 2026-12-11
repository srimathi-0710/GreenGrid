import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { UiNotificationService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-notification',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="toast-stack" aria-live="polite">
      <div *ngFor="let t of notify.toasts()" class="toast-card" [ngClass]="'t-' + t.kind">
        <div class="toast-body">
          <strong>{{ t.title }}</strong>
          <p>{{ t.message }}</p>
        </div>
        <button class="close-btn" (click)="notify.dismiss(t.id)" aria-label="Dismiss">&times;</button>
      </div>
    </div>
  `,
  styles: [`
    .toast-stack {
      position: fixed;
      top: 76px;
      right: 20px;
      z-index: 2600;
      display: flex;
      flex-direction: column;
      gap: 0.6rem;
      max-width: 360px;
    }
    .toast-card {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 0.75rem;
      padding: 0.85rem 1rem;
      border-radius: 14px;
      backdrop-filter: blur(14px);
      box-shadow: 0 12px 30px rgba(6, 40, 28, 0.16);
      border: 1px solid rgba(255,255,255,0.45);
      animation: fadeSlideUp 0.2s ease-out;
    }
    .toast-body strong { display: block; font-size: 0.84rem; margin-bottom: 0.15rem; }
    .toast-body p { margin: 0; font-size: 0.8rem; line-height: 1.35; }
    .t-success { background: rgba(236, 253, 245, 0.95); color: #065f46; border-color: #6ee7b7; }
    .t-error { background: rgba(254, 242, 242, 0.95); color: #991b1b; border-color: #fca5a5; }
    .t-warning { background: rgba(254, 252, 232, 0.95); color: #854d0e; border-color: #fde047; }
    .t-info { background: rgba(240, 249, 255, 0.95); color: #075985; border-color: #7dd3fc; }
    .close-btn {
      background: none;
      border: none;
      font-size: 1.1rem;
      cursor: pointer;
      color: inherit;
      opacity: 0.7;
    }
  `]
})
export class NotificationComponent {
  readonly notify = inject(UiNotificationService);
}

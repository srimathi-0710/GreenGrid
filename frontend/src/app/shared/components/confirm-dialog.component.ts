import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmDialogService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="modal-backdrop" *ngIf="dialog.state() as s">
      <div class="glass-card modal-card animate-in">
        <h3>{{ s.title }}</h3>
        <p>{{ s.message }}</p>
        <div class="modal-actions">
          <button class="btn btn-outline" (click)="dialog.respond(false)">{{ s.cancelText }}</button>
          <button class="btn" [ngClass]="s.danger ? 'btn-danger' : 'btn-primary'" (click)="dialog.respond(true)">
            {{ s.confirmText }}
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .modal-backdrop {
      position: fixed;
      inset: 0;
      background: rgba(4, 29, 20, 0.45);
      backdrop-filter: blur(4px);
      display: flex;
      align-items: center;
      justify-content: center;
      z-index: 3000;
      padding: 1rem;
    }
    .modal-card { max-width: 430px; width: 100%; background: rgba(255, 255, 255, 0.96); }
    .modal-card p { color: var(--gg-text-secondary); margin: 0.5rem 0 1.25rem; font-size: 0.92rem; }
    .modal-actions { display: flex; justify-content: flex-end; gap: 0.65rem; }
  `]
})
export class ConfirmDialogComponent {
  readonly dialog = inject(ConfirmDialogService);
}

import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  imports: [CommonModule],
  template: `<span class="badge" [ngClass]="badgeClass">{{ formattedStatus }}</span>`,
  styles: [`
    .badge {
      display: inline-flex;
      align-items: center;
      padding: 0.24rem 0.65rem;
      border-radius: 999px;
      font-size: 0.74rem;
      font-weight: 700;
      letter-spacing: 0.02em;
      white-space: nowrap;
    }
    .b-success { background: #d1fae5; color: #065f46; }
    .b-warning { background: #fef3c7; color: #92400e; }
    .b-info { background: #e0f2fe; color: #075985; }
    .b-danger { background: #fee2e2; color: #991b1b; }
    .b-neutral { background: #e5e7eb; color: #374151; }
  `]
})
export class StatusBadgeComponent {
  @Input({ required: true }) status = '';

  get formattedStatus(): string {
    return this.status.replace(/([a-z])([A-Z])/g, '$1 $2');
  }

  get badgeClass(): string {
    const s = this.status.toLowerCase();
    if (['approved', 'completed', 'succeeded', 'paid', 'quotationaccepted', 'active', 'excellent'].includes(s)) {
      return 'b-success';
    }
    if (['rejected', 'failed', 'cancelled', 'expired', 'unsuitable'].includes(s)) {
      return 'b-danger';
    }
    if (['pending', 'pendingcustomerapproval', 'paymentpending', 'submitted', 'underreview', 'onhold', 'rescheduled'].includes(s)) {
      return 'b-warning';
    }
    if (['engineerallocated', 'inspectionscheduled', 'inspectioncompleted', 'quotationgenerated', 'installationscheduled', 'installationinprogress', 'scheduled', 'inprogress', 'processing'].includes(s)) {
      return 'b-info';
    }
    return 'b-neutral';
  }
}

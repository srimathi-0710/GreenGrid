import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { PaymentDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-payment-management',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Payment Monitoring</h1>
          <p class="page-subtitle">All customer solar payments, transaction references, and receipt downloads</p>
        </div>
      </div>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="payments().length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Reference</th><th>Customer</th><th>Application / Quote</th><th>Amount</th><th>Method</th><th>Receipt #</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let p of payments()">
                <td><strong>{{ p.paymentReference }}</strong><br><small>{{ p.createdAt | date:'short' }}</small></td>
                <td>{{ p.customerName }}</td>
                <td>{{ p.applicationNumber }} &bull; {{ p.quoteNumber }}</td>
                <td><strong>{{ p.currency }} {{ p.amount | number:'1.2-2' }}</strong></td>
                <td>{{ p.paymentMethod }}</td>
                <td>{{ p.receiptNumber || '—' }}</td>
                <td><app-status-badge [status]="p.status" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No payments recorded yet.</div></ng-template>
      </div>
    </div>
  `
})
export class PaymentManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly payments = signal<PaymentDto[]>([]);
  ngOnInit(): void { this.api.getPayments().subscribe(p => this.payments.set(p)); }
}

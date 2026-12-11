import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { PaymentDto, PaymentReceiptDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-payment-history',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Payment History &amp; Receipts</h1>
          <p class="page-subtitle">View payment transactions and download official GreenGrid receipts</p>
        </div>
      </div>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="payments().length; else empty">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Reference</th>
                <th>Application / Quote</th>
                <th>Amount</th>
                <th>Method</th>
                <th>Status</th>
                <th>Receipt</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let p of payments()">
                <td>
                  <strong>{{ p.paymentReference }}</strong>
                  <div class="muted">{{ p.createdAt | date:'medium' }}</div>
                </td>
                <td>{{ p.applicationNumber }} &bull; {{ p.quoteNumber }}</td>
                <td><strong>{{ p.currency }} {{ p.amount | number:'1.2-2' }}</strong></td>
                <td>{{ p.paymentMethod }}</td>
                <td><app-status-badge [status]="p.status" /></td>
                <td>
                  <div class="btn-row" *ngIf="p.status === 'Succeeded'">
                    <button class="btn btn-outline btn-sm" (click)="viewReceipt(p.id)">Preview</button>
                    <button class="btn btn-primary btn-sm" (click)="download(p)">Download</button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <ng-template #empty>
          <div class="empty-state">No payment transactions recorded yet.</div>
        </ng-template>
      </div>

      <div class="glass-card receipt-card" *ngIf="receipt() as r">
        <div class="rec-head">
          <h3>Official Receipt: {{ r.receiptNumber }}</h3>
          <button class="btn btn-outline btn-sm" (click)="receipt.set(null)">Close</button>
        </div>
        <div class="rec-grid">
          <div><span>Customer</span><strong>{{ r.customerName }} ({{ r.customerEmail }})</strong></div>
          <div><span>Site &amp; Capacity</span><strong>{{ r.location }} ({{ r.capacityKw }} kW)</strong></div>
          <div><span>Gross Total</span><strong>{{ r.currency }} {{ r.grossTotal | number:'1.2-2' }}</strong></div>
          <div><span>Green Rebate + Subsidy</span><strong>-{{ r.currency }} {{ (r.greenRebateAmount + r.governmentSubsidyAmount) | number:'1.2-2' }}</strong></div>
          <div><span>Paid Amount</span><strong>{{ r.currency }} {{ r.paidAmount | number:'1.2-2' }}</strong></div>
          <div><span>Transaction ID</span><strong>{{ r.gatewayTransactionId }}</strong></div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .muted { font-size: 0.76rem; color: var(--gg-text-muted); }
    .btn-row { display: flex; gap: 0.45rem; }
    .receipt-card { margin-top: 1.25rem; }
    .rec-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .rec-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 0.75rem; }
    .rec-grid span { display: block; font-size: 0.74rem; color: var(--gg-text-muted); }
  `]
})
export class PaymentHistoryComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly payments = signal<PaymentDto[]>([]);
  readonly receipt = signal<PaymentReceiptDto | null>(null);

  ngOnInit(): void {
    this.api.getPayments().subscribe(p => this.payments.set(p));
  }

  viewReceipt(id: number): void {
    this.api.getPaymentReceipt(id).subscribe(r => this.receipt.set(r));
  }

  download(p: PaymentDto): void {
    this.api.downloadPaymentReceipt(p.id).subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `GreenGrid-Receipt-${p.receiptNumber || p.paymentReference}.html`;
      a.click();
      URL.revokeObjectURL(url);
    });
  }
}

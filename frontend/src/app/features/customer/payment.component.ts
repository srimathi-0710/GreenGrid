import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { SolarQuoteDto } from '../../core/models/greengrid.models';

@Component({
  selector: 'app-payment',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Make Solar Payment</h1>
          <p class="page-subtitle">Pay an approved quotation securely (server-verified payable amount &amp; idempotency protection)</p>
        </div>
      </div>

      <div class="glass-card" *ngIf="approvedQuotes().length; else noPayable">
        <form [formGroup]="form" (ngSubmit)="pay()" class="form-grid">
          <div class="form-field full">
            <label>Select Approved Quotation</label>
            <select class="form-control" formControlName="solarQuoteId">
              <option *ngFor="let q of approvedQuotes()" [ngValue]="q.id">
                {{ q.quoteNumber }} ({{ q.applicationNumber }}) — Final Payable: \${{ q.finalPayableAmount | number:'1.2-2' }}
              </option>
            </select>
          </div>

          <div class="form-field">
            <label>Payment Method</label>
            <select class="form-control" formControlName="paymentMethod">
              <option value="SimulatedCard">Credit / Debit Card (Gateway)</option>
              <option value="BankTransfer">ACH / Bank Transfer</option>
              <option value="UPI">Instant UPI</option>
            </select>
          </div>

          <div class="form-field">
            <label>Idempotency Key (Duplicate Protection)</label>
            <input class="form-control" formControlName="idempotencyKey" readonly />
          </div>

          <div class="form-field full">
            <label class="checkbox-row">
              <input type="checkbox" formControlName="simulateFailure" />
              <span>Simulate gateway failure (for local testing)</span>
            </label>
          </div>

          <div class="summary-box full" *ngIf="selectedQuote() as sq">
            <div><span>Gross Quote</span><strong>\${{ sq.grossTotal | number:'1.2-2' }}</strong></div>
            <div><span>Green Rebate ({{ sq.greenRebatePercentage }}%)</span><strong>-\${{ sq.greenRebateAmount | number:'1.2-2' }}</strong></div>
            <div><span>Government Subsidy</span><strong>-\${{ sq.governmentSubsidyAmount | number:'1.2-2' }}</strong></div>
            <div><span>Server-Computed Total Due</span><strong class="due">\${{ sq.finalPayableAmount | number:'1.2-2' }}</strong></div>
          </div>

          <div class="submit-row full">
            <button type="submit" class="btn btn-primary" [disabled]="processing() || form.invalid">
              {{ processing() ? 'Processing Payment...' : 'Confirm & Pay Now' }}
            </button>
          </div>
        </form>
      </div>

      <ng-template #noPayable>
        <div class="glass-card empty-state">
          No approved quotations awaiting payment. Approve a quotation first under Solar Quotations.
        </div>
      </ng-template>
    </div>
  `,
  styles: [`
    .full { grid-column: 1 / -1; }
    .checkbox-row { display: flex; align-items: center; gap: 0.5rem; font-weight: 500; cursor: pointer; }
    .summary-box {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(160px, 1fr));
      gap: 0.85rem;
      padding: 1rem;
      border-radius: 12px;
      background: rgba(16, 185, 129, 0.08);
    }
    .summary-box span { display: block; font-size: 0.75rem; color: var(--gg-text-muted); }
    .due { font-size: 1.25rem; color: var(--gg-forest-900); }
    .submit-row { display: flex; justify-content: flex-end; }
  `]
})
export class PaymentComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);
  private readonly router = inject(Router);

  readonly approvedQuotes = signal<SolarQuoteDto[]>([]);
  readonly processing = signal(false);

  readonly form = this.fb.nonNullable.group({
    solarQuoteId: [0, [Validators.required, Validators.min(1)]],
    paymentMethod: ['SimulatedCard', [Validators.required]],
    idempotencyKey: [`IDEMP-${crypto.randomUUID().slice(0, 16)}`],
    simulateFailure: [false]
  });

  ngOnInit(): void {
    this.api.getQuotes().subscribe(quotes => {
      const approved = quotes.filter(q => q.status === 'Approved');
      this.approvedQuotes.set(approved);
      if (approved.length > 0) {
        this.form.patchValue({ solarQuoteId: approved[0].id });
      }
    });
  }

  selectedQuote(): SolarQuoteDto | undefined {
    const id = Number(this.form.controls.solarQuoteId.value);
    return this.approvedQuotes().find(q => q.id === id);
  }

  pay(): void {
    if (this.form.invalid) return;
    this.processing.set(true);
    this.api.processPayment(this.form.getRawValue()).subscribe({
      next: payment => {
        this.processing.set(false);
        if (payment.status === 'Succeeded') {
          this.notify.success(`Payment succeeded! Receipt: ${payment.receiptNumber}`);
          this.router.navigate(['/customer/payments']);
        } else {
          this.notify.error(payment.failureReason || 'Payment failed.');
          this.form.patchValue({ idempotencyKey: `IDEMP-${crypto.randomUUID().slice(0, 16)}` });
        }
      },
      error: () => this.processing.set(false)
    });
  }
}

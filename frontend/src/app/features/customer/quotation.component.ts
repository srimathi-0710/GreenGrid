import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { ConfirmDialogService, UiNotificationService } from '../../core/services/ui-state.service';
import { SolarQuoteDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-quotation',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Solar Quotations &amp; Green Rebates</h1>
          <p class="page-subtitle">Review itemized solar pricing, AI quote explanations, and approve quotes for payment</p>
        </div>
      </div>

      <div class="quotes-list" *ngIf="quotes().length; else empty">
        <div class="glass-card quote-card" *ngFor="let q of quotes()">
          <div class="q-head">
            <div>
              <h3>{{ q.quoteNumber }} &bull; {{ q.applicationNumber }}</h3>
              <span class="muted">{{ q.capacityKw }} kW ({{ q.roofDirection }} Roof) &bull; Valid until {{ q.validUntil | date:'mediumDate' }}</span>
            </div>
            <app-status-badge [status]="q.status" />
          </div>

          <div class="breakdown">
            <div><span>Base Installation</span><strong>\${{ q.baseInstallationCost | number:'1.2-2' }}</strong></div>
            <div><span>Equipment</span><strong>\${{ q.equipmentCost | number:'1.2-2' }}</strong></div>
            <div><span>Labor</span><strong>\${{ q.laborCost | number:'1.2-2' }}</strong></div>
            <div><span>Gross Total</span><strong>\${{ q.grossTotal | number:'1.2-2' }}</strong></div>
            <div><span>Gov. Subsidy</span><strong class="deduct">-\${{ q.governmentSubsidyAmount | number:'1.2-2' }}</strong></div>
            <div><span>Green Rebate ({{ q.greenRebatePercentage }}%)</span><strong class="deduct">-\${{ q.greenRebateAmount | number:'1.2-2' }}</strong></div>
          </div>

          <div class="final-bar">
            <div>
              <span>Final Payable Amount</span>
              <strong class="final-price">\${{ q.finalPayableAmount | number:'1.2-2' }}</strong>
            </div>
            <div>
              <span>Est. Annual Savings / Payback</span>
              <strong>\${{ q.estimatedAnnualSavings | number:'1.0-0' }}/yr • {{ q.paybackPeriodYears }} yrs</strong>
            </div>
          </div>

          <div class="ai-box" *ngIf="q.aiExplanation">
            <strong>☀ AI Quote Explanation:</strong>
            <p>{{ q.aiExplanation }}</p>
          </div>

          <div class="q-actions">
            <ng-container *ngIf="q.status === 'PendingCustomerApproval'">
              <button class="btn btn-primary" (click)="respond(q, true)">Approve Quotation</button>
              <button class="btn btn-danger" (click)="respond(q, false)">Decline</button>
            </ng-container>
            <a *ngIf="q.status === 'Approved'" routerLink="/customer/pay" class="btn btn-solar">Proceed to Payment &rarr;</a>
          </div>
        </div>
      </div>

      <ng-template #empty>
        <div class="glass-card empty-state">No quotations have been generated for your applications yet.</div>
      </ng-template>
    </div>
  `,
  styles: [`
    .quotes-list { display: flex; flex-direction: column; gap: 1rem; }
    .q-head { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1rem; }
    .muted { font-size: 0.8rem; color: var(--gg-text-muted); }
    .breakdown { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 0.75rem; margin-bottom: 1rem; }
    .breakdown span { display: block; font-size: 0.74rem; color: var(--gg-text-muted); }
    .deduct { color: var(--gg-emerald-600); }
    .final-bar {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 1rem;
      padding: 0.85rem 1rem;
      border-radius: 12px;
      background: rgba(6, 40, 28, 0.06);
      margin-bottom: 0.9rem;
    }
    .final-bar span { display: block; font-size: 0.74rem; color: var(--gg-text-muted); }
    .final-price { font-size: 1.4rem; color: var(--gg-forest-900); }
    .ai-box {
      padding: 0.85rem 1rem;
      border-radius: 12px;
      background: rgba(250, 204, 21, 0.14);
      border: 1px solid rgba(234, 179, 8, 0.3);
      font-size: 0.85rem;
      margin-bottom: 1rem;
    }
    .ai-box p { margin: 0.25rem 0 0; line-height: 1.45; }
    .q-actions { display: flex; gap: 0.65rem; }
  `]
})
export class QuotationComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly dialog = inject(ConfirmDialogService);
  private readonly notify = inject(UiNotificationService);

  readonly quotes = signal<SolarQuoteDto[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getQuotes().subscribe(q => this.quotes.set(q));
  }

  async respond(quote: SolarQuoteDto, accept: boolean): Promise<void> {
    const ok = await this.dialog.confirm({
      title: accept ? `Approve ${quote.quoteNumber}?` : `Decline ${quote.quoteNumber}?`,
      message: accept
        ? `Approve final payable amount of $${quote.finalPayableAmount.toFixed(2)} and unlock payment?`
        : 'Declining this quote will reject the current offer.',
      confirmText: accept ? 'Approve Quote' : 'Decline Quote',
      danger: !accept
    });

    if (!ok) return;

    this.api.respondToQuote(quote.id, accept).subscribe(() => {
      this.notify.success(accept ? 'Quotation approved! You may now proceed to payment.' : 'Quotation declined.');
      this.load();
    });
  }
}

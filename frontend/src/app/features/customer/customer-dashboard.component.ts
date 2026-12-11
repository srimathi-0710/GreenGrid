import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import {
  CustomerDashboardDto,
  RoofDirection,
  SolarSavingsPredictionResponse
} from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-customer-dashboard',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Customer Solar Dashboard</h1>
          <p class="page-subtitle">Monitor your rooftop applications, rebate savings, and solar ROI projections</p>
        </div>
        <a routerLink="/customer/apply" class="btn btn-primary">+ New Solar Application</a>
      </div>

      <div class="kpi-grid" *ngIf="dashboard() as d">
        <div class="glass-card kpi-card">
          <span class="kpi-label">Total Applications</span>
          <span class="kpi-value">{{ d.totalApplications }}</span>
          <span class="kpi-accent">{{ d.activeApplications }} active in pipeline</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Pending Quotations</span>
          <span class="kpi-value">{{ d.pendingQuotes }}</span>
          <span class="kpi-accent"><a routerLink="/customer/quotations">Review quotes &rarr;</a></span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Total Paid</span>
          <span class="kpi-value">\${{ d.totalPaidAmount | number:'1.0-0' }}</span>
          <span class="kpi-accent">Verified payments</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Rebate &amp; Subsidy Saved</span>
          <span class="kpi-value">\${{ d.totalRebateSavings | number:'1.0-0' }}</span>
          <span class="kpi-accent">18% Green Rebate program</span>
        </div>
      </div>

      <div class="dash-grid">
        <div class="glass-card">
          <div class="card-top">
            <h3>Recent Applications</h3>
            <a routerLink="/customer/applications" class="btn btn-outline btn-sm">View All</a>
          </div>
          <div class="table-wrap" *ngIf="dashboard()?.recentApplications?.length; else noApps">
            <table class="gg-table">
              <thead>
                <tr>
                  <th>Application #</th>
                  <th>Capacity</th>
                  <th>Roof</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                <tr *ngFor="let app of dashboard()!.recentApplications">
                  <td><strong>{{ app.applicationNumber }}</strong><br><small>{{ app.city }}</small></td>
                  <td>{{ app.capacityKw }} kW</td>
                  <td>{{ app.roofDirection }} <small *ngIf="app.isGreenRebateEligible" class="rebate-tag">18% Rebate</small></td>
                  <td><app-status-badge [status]="app.status" /></td>
                </tr>
              </tbody>
            </table>
          </div>
          <ng-template #noApps>
            <div class="empty-state">No solar applications yet. Submit your first rooftop request!</div>
          </ng-template>
        </div>

        <div class="glass-card">
          <h3>Solar Savings Predictor</h3>
          <p class="page-subtitle">Estimate annual generation, 18% Green Rebate, and payback period</p>

          <form [formGroup]="predictorForm" (ngSubmit)="calculateSavings()" class="pred-form">
            <div class="form-field">
              <label>System Capacity (kW)</label>
              <input type="number" step="0.5" class="form-control" formControlName="capacityKw" />
            </div>
            <div class="form-field">
              <label>Monthly Usage (kWh)</label>
              <input type="number" class="form-control" formControlName="monthlyConsumptionKwh" />
            </div>
            <div class="form-field">
              <label>Tariff (\$/kWh)</label>
              <input type="number" step="0.01" class="form-control" formControlName="tariffPerKwh" />
            </div>
            <div class="form-field">
              <label>Roof Direction</label>
              <select class="form-control" formControlName="roofDirection">
                <option value="South">South (18% Rebate Eligible)</option>
                <option value="SouthEast">SouthEast</option>
                <option value="SouthWest">SouthWest</option>
                <option value="Flat">Flat</option>
                <option value="East">East</option>
                <option value="West">West</option>
                <option value="North">North</option>
              </select>
            </div>
            <button type="submit" class="btn btn-solar pred-btn">Calculate Solar ROI</button>
          </form>

          <div class="pred-result" *ngIf="prediction() as p">
            <div><span>Est. Annual Savings</span><strong>\${{ p.estimatedAnnualSavings | number:'1.0-0' }}/yr</strong></div>
            <div><span>18% Green Rebate</span><strong>-\${{ p.estimatedGreenRebate | number:'1.0-0' }}</strong></div>
            <div><span>Est. Net Cost</span><strong>\${{ p.estimatedNetCost | number:'1.0-0' }}</strong></div>
            <div><span>Payback / CO2</span><strong>{{ p.estimatedPaybackYears }} yrs • {{ p.annualCo2OffsetKg | number:'1.0-0' }} kg</strong></div>
          </div>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .dash-grid { display: grid; grid-template-columns: 1.2fr 1fr; gap: 1.25rem; }
    .card-top { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.75rem; }
    .rebate-tag { display: inline-block; background: #fef9c3; color: #854d0e; font-weight: 700; padding: 0.08rem 0.4rem; border-radius: 6px; font-size: 0.7rem; }
    .pred-form { display: grid; grid-template-columns: 1fr 1fr; gap: 0.75rem; margin-top: 0.9rem; }
    .pred-btn { grid-column: 1 / -1; }
    .pred-result {
      margin-top: 1rem;
      padding: 0.85rem;
      border-radius: 12px;
      background: rgba(16, 185, 129, 0.09);
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0.65rem;
    }
    .pred-result span { display: block; font-size: 0.72rem; color: var(--gg-text-muted); }
    .pred-result strong { font-size: 0.95rem; color: var(--gg-forest-900); }
    @media (max-width: 920px) { .dash-grid { grid-template-columns: 1fr; } }
  `]
})
export class CustomerDashboardComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);

  readonly dashboard = signal<CustomerDashboardDto | null>(null);
  readonly prediction = signal<SolarSavingsPredictionResponse | null>(null);

  readonly predictorForm = this.fb.nonNullable.group({
    capacityKw: [6, [Validators.required, Validators.min(1), Validators.max(50)]],
    monthlyConsumptionKwh: [950, [Validators.required, Validators.min(50)]],
    tariffPerKwh: [0.16, [Validators.required, Validators.min(0.01)]],
    roofDirection: ['South' as RoofDirection]
  });

  ngOnInit(): void {
    this.api.getCustomerDashboard().subscribe(d => this.dashboard.set(d));
    this.calculateSavings();
  }

  calculateSavings(): void {
    if (this.predictorForm.invalid) return;
    this.api.predictSavings(this.predictorForm.getRawValue()).subscribe(p => this.prediction.set(p));
  }
}

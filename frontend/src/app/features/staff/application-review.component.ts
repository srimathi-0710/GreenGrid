import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { EngineerSummaryDto, PagedResult, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { SearchFilterComponent } from '../../shared/components/search-filter.component';
import { PaginationComponent } from '../../shared/components/pagination.component';

@Component({
  selector: 'app-application-review',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, StatusBadgeComponent, SearchFilterComponent, PaginationComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Application Review &amp; Quotations</h1>
          <p class="page-subtitle">Allocate engineers manually or automatically and generate GreenGrid quotations</p>
        </div>
      </div>

      <div class="glass-card">
        <app-search-filter (filterChange)="onFilter($event)" />

        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Application</th>
                <th>Customer</th>
                <th>Capacity / Roof</th>
                <th>Engineer</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let app of result()!.items">
                <td><strong>{{ app.applicationNumber }}</strong><br><small>{{ app.city }}</small></td>
                <td>{{ app.customerName }}<br><small>{{ app.customerEmail }}</small></td>
                <td>{{ app.capacityKw }} kW • {{ app.roofDirection }}</td>
                <td>{{ app.assignedEngineerName || 'Unassigned' }}</td>
                <td><app-status-badge [status]="app.status" /></td>
                <td>
                  <div class="btn-row">
                    <button class="btn btn-outline btn-sm" (click)="autoAllocate(app)">Auto-Assign</button>
                    <button class="btn btn-primary btn-sm" (click)="openQuoteModal(app)">Generate Quote</button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <ng-template #empty><div class="empty-state">No applications found.</div></ng-template>
        <app-pagination *ngIf="result() as r" [page]="r.page" [totalPages]="r.totalPages" [totalCount]="r.totalCount" (pageChange)="load($event)" />
      </div>

      <div class="glass-card quote-drawer animate-in" *ngIf="quoteTarget() as target">
        <div class="drawer-head">
          <h3>Generate Solar Quotation &bull; {{ target.applicationNumber }} ({{ target.capacityKw }} kW, {{ target.roofDirection }})</h3>
          <button class="btn btn-outline btn-sm" (click)="quoteTarget.set(null)">Close</button>
        </div>

        <form [formGroup]="quoteForm" (ngSubmit)="submitQuote()" class="form-grid mt">
          <div class="form-field">
            <label>Base Installation Cost (\$)</label>
            <input type="number" class="form-control" formControlName="baseInstallationCost" />
          </div>
          <div class="form-field">
            <label>Equipment Cost (\$)</label>
            <input type="number" class="form-control" formControlName="equipmentCost" />
          </div>
          <div class="form-field">
            <label>Labor Cost (\$)</label>
            <input type="number" class="form-control" formControlName="laborCost" />
          </div>
          <div class="form-field">
            <label>Government Subsidy (\$)</label>
            <input type="number" class="form-control" formControlName="governmentSubsidyAmount" />
          </div>
          <div class="submit-row full">
            <button type="submit" class="btn btn-solar" [disabled]="quoteForm.invalid">Generate &amp; Send Quote</button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: [`
    .btn-row { display: flex; flex-wrap: wrap; gap: 0.35rem; }
    .quote-drawer { margin-top: 1.25rem; }
    .drawer-head { display: flex; justify-content: space-between; align-items: center; }
    .mt { margin-top: 1rem; }
    .full { grid-column: 1 / -1; }
    .submit-row { display: flex; justify-content: flex-end; }
  `]
})
export class ApplicationReviewComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly result = signal<PagedResult<SolarRequestDto> | null>(null);
  readonly engineers = signal<EngineerSummaryDto[]>([]);
  readonly quoteTarget = signal<SolarRequestDto | null>(null);
  private search = '';

  readonly quoteForm = this.fb.nonNullable.group({
    baseInstallationCost: [6500, [Validators.required, Validators.min(1)]],
    equipmentCost: [4200, [Validators.min(0)]],
    laborCost: [1500, [Validators.min(0)]],
    governmentSubsidyAmount: [1000, [Validators.min(0)]],
    validDays: [30]
  });

  ngOnInit(): void {
    this.load(1);
    this.api.getEngineers().subscribe(e => this.engineers.set(e));
  }

  onFilter(f: { search: string }): void {
    this.search = f.search;
    this.load(1);
  }

  load(page: number): void {
    this.api.getApplications({ page, pageSize: 10, search: this.search }).subscribe(r => this.result.set(r));
  }

  autoAllocate(app: SolarRequestDto): void {
    this.api.allocateEngineer(app.id, null, true).subscribe(updated => {
      this.notify.success(`Allocated ${updated.assignedEngineerName} to ${app.applicationNumber}.`);
      this.load(this.result()?.page ?? 1);
    });
  }

  openQuoteModal(app: SolarRequestDto): void {
    this.quoteTarget.set(app);
    this.quoteForm.patchValue({
      baseInstallationCost: Math.round(app.capacityKw * 900),
      equipmentCost: Math.round(app.capacityKw * 550),
      laborCost: Math.round(app.capacityKw * 200),
      governmentSubsidyAmount: Math.round(app.capacityKw * 120)
    });
  }

  submitQuote(): void {
    const target = this.quoteTarget();
    if (!target || this.quoteForm.invalid) return;
    const val = this.quoteForm.getRawValue();
    this.api.generateQuote({ solarRequestId: target.id, ...val }).subscribe(q => {
      this.notify.success(`Quotation ${q.quoteNumber} generated (Payable: $${q.finalPayableAmount.toFixed(2)}).`);
      this.quoteTarget.set(null);
      this.load(this.result()?.page ?? 1);
    });
  }
}

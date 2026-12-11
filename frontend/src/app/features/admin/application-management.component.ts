import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { ConfirmDialogService, UiNotificationService } from '../../core/services/ui-state.service';
import { PagedResult, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { SearchFilterComponent } from '../../shared/components/search-filter.component';
import { PaginationComponent } from '../../shared/components/pagination.component';

@Component({
  selector: 'app-application-management',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent, SearchFilterComponent, PaginationComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Solar Application Management</h1>
          <p class="page-subtitle">Approve applications (executes post-approval multicast pipeline) or reject with audit reason</p>
        </div>
      </div>

      <div class="glass-card">
        <app-search-filter
          [statusOptions]="['Submitted', 'EngineerAllocated', 'InspectionScheduled', 'InspectionCompleted', 'Approved', 'QuotationGenerated', 'QuotationAccepted', 'Paid', 'InstallationScheduled', 'Completed', 'Rejected']"
          (filterChange)="onFilter($event)" />

        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Application</th><th>Customer</th><th>Capacity / Roof</th><th>Engineer</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let app of result()!.items">
                <td><strong>{{ app.applicationNumber }}</strong><br><small>{{ app.city }}</small></td>
                <td>{{ app.customerName }}<br><small>{{ app.customerEmail }}</small></td>
                <td>
                  <strong>{{ app.capacityKw }} kW</strong> ({{ app.roofDirection }})
                  <div class="rebate" *ngIf="app.isGreenRebateEligible">18% Rebate Eligible</div>
                </td>
                <td>{{ app.assignedEngineerName || 'Unassigned' }}</td>
                <td><app-status-badge [status]="app.status" /></td>
                <td>
                  <div class="btn-row">
                    <button *ngIf="app.status === 'InspectionCompleted'" class="btn btn-primary btn-sm" (click)="approve(app)">Approve</button>
                    <button *ngIf="app.status !== 'Completed' && app.status !== 'Rejected'" class="btn btn-danger btn-sm" (click)="openReject(app)">Reject</button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No applications found.</div></ng-template>
        <app-pagination *ngIf="result() as r" [page]="r.page" [totalPages]="r.totalPages" [totalCount]="r.totalCount" (pageChange)="load($event)" />
      </div>

      <div class="glass-card reject-box" *ngIf="rejectTarget() as target">
        <h4>Reject Application {{ target.applicationNumber }}</h4>
        <div class="reject-row">
          <input class="form-control" [(ngModel)]="rejectReason" placeholder="Enter rejection reason (min 5 chars)..." />
          <button class="btn btn-danger btn-sm" (click)="confirmReject()">Confirm Reject</button>
          <button class="btn btn-outline btn-sm" (click)="rejectTarget.set(null)">Cancel</button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .rebate { font-size: 0.72rem; color: var(--gg-emerald-600); font-weight: 700; }
    .btn-row { display: flex; gap: 0.4rem; }
    .reject-box { margin-top: 1rem; }
    .reject-row { display: flex; gap: 0.65rem; margin-top: 0.6rem; }
  `]
})
export class ApplicationManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly dialog = inject(ConfirmDialogService);
  private readonly notify = inject(UiNotificationService);

  readonly result = signal<PagedResult<SolarRequestDto> | null>(null);
  readonly rejectTarget = signal<SolarRequestDto | null>(null);
  rejectReason = '';
  private search = '';
  private status = '';

  ngOnInit(): void { this.load(1); }
  onFilter(f: { search: string; status: string }): void { this.search = f.search; this.status = f.status; this.load(1); }
  load(page: number): void { this.api.getApplications({ page, pageSize: 10, search: this.search, status: this.status }).subscribe(r => this.result.set(r)); }

  async approve(app: SolarRequestDto): Promise<void> {
    const ok = await this.dialog.confirm({
      title: `Approve ${app.applicationNumber}?`,
      message: `Approving triggers the multicast pipeline (approval log, customer email/notification, and audit event).`,
      confirmText: 'Approve Application'
    });
    if (!ok) return;
    this.api.approveApplication(app.id).subscribe(() => {
      this.notify.success(`Application ${app.applicationNumber} approved.`);
      this.load(this.result()?.page ?? 1);
    });
  }

  openReject(app: SolarRequestDto): void {
    this.rejectTarget.set(app);
    this.rejectReason = '';
  }

  confirmReject(): void {
    const target = this.rejectTarget();
    if (!target || this.rejectReason.trim().length < 5) return;
    this.api.rejectApplication(target.id, this.rejectReason.trim()).subscribe(() => {
      this.notify.success(`Application ${target.applicationNumber} rejected.`);
      this.rejectTarget.set(null);
      this.load(this.result()?.page ?? 1);
    });
  }
}

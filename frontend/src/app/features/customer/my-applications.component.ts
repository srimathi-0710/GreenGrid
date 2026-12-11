import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { PagedResult, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { SearchFilterComponent } from '../../shared/components/search-filter.component';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-my-applications',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, PaginationComponent, SearchFilterComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">My Solar Applications</h1>
          <p class="page-subtitle">Track status, assigned engineer, supporting documents, and rebate eligibility</p>
        </div>
        <a routerLink="/customer/apply" class="btn btn-primary">+ New Application</a>
      </div>

      <div class="glass-card">
        <app-search-filter
          [statusOptions]="['Submitted', 'EngineerAllocated', 'InspectionScheduled', 'InspectionCompleted', 'Approved', 'QuotationGenerated', 'QuotationAccepted', 'Paid', 'InstallationScheduled', 'Completed', 'Rejected']"
          (filterChange)="onFilter($event)" />

        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Application</th>
                <th>Site &amp; Roof</th>
                <th>Capacity</th>
                <th>Assigned Engineer</th>
                <th>Status</th>
                <th>Documents</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let app of result()!.items">
                <td>
                  <strong>{{ app.applicationNumber }}</strong>
                  <div class="muted">{{ app.submittedAt | date:'mediumDate' }}</div>
                </td>
                <td>
                  {{ app.location }}, {{ app.city }}
                  <div class="muted">{{ app.roofDirection }} • {{ app.roofAreaSqFt }} sq ft</div>
                </td>
                <td>
                  <strong>{{ app.capacityKw }} kW</strong>
                  <div class="rebate" *ngIf="app.isGreenRebateEligible">18% Green Rebate</div>
                </td>
                <td>{{ app.assignedEngineerName || 'Pending Allocation' }}</td>
                <td><app-status-badge [status]="app.status" /></td>
                <td>
                  <div class="doc-actions">
                    <label class="btn btn-outline btn-sm upload-btn">
                      Upload Doc
                      <input type="file" hidden accept=".pdf,.png,.jpg,.jpeg,.webp" (change)="uploadDoc(app.id, $event)" />
                    </label>
                    <a *ngFor="let doc of app.supportingDocuments; let idx = index"
                       [href]="apiOrigin + doc" target="_blank" class="doc-link">
                      File {{ idx + 1 }}
                    </a>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <ng-template #empty>
          <div class="empty-state">No applications matched your filter.</div>
        </ng-template>

        <app-pagination
          *ngIf="result() as r"
          [page]="r.page"
          [totalPages]="r.totalPages"
          [totalCount]="r.totalCount"
          (pageChange)="load($event)" />
      </div>
    </div>
  `,
  styles: [`
    .muted { font-size: 0.76rem; color: var(--gg-text-muted); }
    .rebate { font-size: 0.72rem; font-weight: 700; color: var(--gg-emerald-600); }
    .doc-actions { display: flex; flex-wrap: wrap; gap: 0.35rem; align-items: center; }
    .upload-btn { cursor: pointer; }
    .doc-link { font-size: 0.75rem; color: var(--gg-emerald-600); font-weight: 600; }
  `]
})
export class MyApplicationsComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly apiOrigin = environment.apiOrigin;
  readonly result = signal<PagedResult<SolarRequestDto> | null>(null);
  private search = '';
  private status = '';

  ngOnInit(): void {
    this.load(1);
  }

  onFilter(f: { search: string; status: string }): void {
    this.search = f.search;
    this.status = f.status;
    this.load(1);
  }

  load(page: number): void {
    this.api.getApplications({ page, pageSize: 10, search: this.search, status: this.status }).subscribe(res => this.result.set(res));
  }

  uploadDoc(appId: number, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.api.uploadApplicationDocument(appId, file).subscribe(() => {
      this.notify.success('Supporting document uploaded.');
      this.load(this.result()?.page ?? 1);
    });
  }
}

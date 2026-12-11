import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { InspectionDto, PagedResult } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { SearchFilterComponent } from '../../shared/components/search-filter.component';
import { PaginationComponent } from '../../shared/components/pagination.component';

@Component({
  selector: 'app-assigned-inspections',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent, SearchFilterComponent, PaginationComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Assigned Inspections</h1>
          <p class="page-subtitle">Update site inspection statuses and submit technical roof suitability reports</p>
        </div>
      </div>

      <div class="glass-card">
        <app-search-filter placeholder="Search application #, customer, city..." (filterChange)="onFilter($event)" />

        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Application</th>
                <th>Customer &amp; Site</th>
                <th>Schedule</th>
                <th>Roof Details</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let i of result()!.items">
                <td><strong>{{ i.applicationNumber }}</strong></td>
                <td>{{ i.customerName }}<br><small>{{ i.location }}, {{ i.city }}</small></td>
                <td>{{ i.scheduledDate | date:'mediumDate' }}<br><small>{{ i.scheduledTimeSlot }}</small></td>
                <td>{{ i.requestedCapacityKw }} kW • {{ i.roofAreaSqFt }} sq ft • {{ i.roofDirection }}</td>
                <td><app-status-badge [status]="i.status" /></td>
                <td>
                  <div class="btn-row">
                    <button *ngIf="i.status === 'Scheduled'" class="btn btn-solar btn-sm" (click)="startInspection(i)">Start</button>
                    <a [routerLink]="['/engineer/inspections', i.id]" class="btn btn-outline btn-sm">Details</a>
                    <a [routerLink]="['/engineer/inspections', i.id, 'report']" class="btn btn-primary btn-sm">Submit Report</a>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        <ng-template #empty>
          <div class="empty-state">No assigned inspections found.</div>
        </ng-template>

        <app-pagination *ngIf="result() as r" [page]="r.page" [totalPages]="r.totalPages" [totalCount]="r.totalCount" (pageChange)="load($event)" />
      </div>
    </div>
  `,
  styles: [`.btn-row { display: flex; flex-wrap: wrap; gap: 0.35rem; }`]
})
export class AssignedInspectionsComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly result = signal<PagedResult<InspectionDto> | null>(null);
  private search = '';

  ngOnInit(): void {
    this.load(1);
  }

  onFilter(f: { search: string }): void {
    this.search = f.search;
    this.load(1);
  }

  load(page: number): void {
    this.api.getInspections(page, 10, this.search).subscribe(r => this.result.set(r));
  }

  startInspection(i: InspectionDto): void {
    this.api.updateInspectionStatus(i.id, 'InProgress', 'Engineer arrived on site.').subscribe(() => {
      this.notify.success(`Inspection for ${i.applicationNumber} marked In Progress.`);
      this.load(this.result()?.page ?? 1);
    });
  }
}

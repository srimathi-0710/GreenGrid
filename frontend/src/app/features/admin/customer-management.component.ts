import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { CustomerSummaryDto, PagedResult } from '../../core/models/greengrid.models';
import { SearchFilterComponent } from '../../shared/components/search-filter.component';
import { PaginationComponent } from '../../shared/components/pagination.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-customer-management',
  standalone: true,
  imports: [CommonModule, SearchFilterComponent, PaginationComponent, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Customer Management</h1>
          <p class="page-subtitle">Registered homeowners and commercial solar applicants</p>
        </div>
      </div>

      <div class="glass-card">
        <app-search-filter placeholder="Search customer name, email, city..." (filterChange)="onFilter($event)" />
        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Customer</th><th>Contact</th><th>Location</th><th>Property</th><th>Apps</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let c of result()!.items">
                <td><strong>{{ c.fullName }}</strong><br><small>{{ c.email }}</small></td>
                <td>{{ c.phoneNumber }}</td>
                <td>{{ c.address }}, {{ c.city }}, {{ c.state }} {{ c.postalCode }}</td>
                <td>{{ c.propertyType }}</td>
                <td><strong>{{ c.totalApplications }}</strong></td>
                <td><app-status-badge [status]="c.isActive ? 'Active' : 'Inactive'" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No customers found.</div></ng-template>
        <app-pagination *ngIf="result() as r" [page]="r.page" [totalPages]="r.totalPages" [totalCount]="r.totalCount" (pageChange)="load($event)" />
      </div>
    </div>
  `
})
export class CustomerManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly result = signal<PagedResult<CustomerSummaryDto> | null>(null);
  private search = '';

  ngOnInit(): void { this.load(1); }
  onFilter(f: { search: string }): void { this.search = f.search; this.load(1); }
  load(page: number): void { this.api.getCustomers(page, 10, this.search).subscribe(r => this.result.set(r)); }
}

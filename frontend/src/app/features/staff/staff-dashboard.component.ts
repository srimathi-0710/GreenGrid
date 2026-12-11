import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { StaffDashboardDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-staff-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Office Staff Operations</h1>
          <p class="page-subtitle">Allocate engineers, coordinate inspections, generate quotations, and schedule installations</p>
        </div>
        <div class="actions">
          <a routerLink="/staff/review" class="btn btn-primary">Review &amp; Quote</a>
          <a routerLink="/staff/schedules" class="btn btn-outline">Manage Schedules</a>
        </div>
      </div>

      <div class="kpi-grid" *ngIf="dashboard() as d">
        <div class="glass-card kpi-card">
          <span class="kpi-label">Unassigned Requests</span>
          <span class="kpi-value">{{ d.unassignedApplicationsCount }}</span>
          <span class="kpi-accent">Need engineer allocation</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Ready for Quotation</span>
          <span class="kpi-value">{{ d.pendingQuotationsCount }}</span>
          <span class="kpi-accent">Inspected / Approved</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Scheduled Inspections</span>
          <span class="kpi-value">{{ d.scheduledInspectionsCount }}</span>
          <span class="kpi-accent">Active visits</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Paid / Ready to Install</span>
          <span class="kpi-value">{{ d.pendingInstallationsCount }}</span>
          <span class="kpi-accent">Awaiting crew schedule</span>
        </div>
      </div>

      <div class="glass-card" *ngIf="dashboard() as d">
        <h3>Unassigned Solar Applications</h3>
        <div class="table-wrap" *ngIf="d.unassignedApplications.length; else none">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Application #</th>
                <th>Customer</th>
                <th>City</th>
                <th>Capacity / Roof</th>
                <th>Status</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let a of d.unassignedApplications">
                <td><strong>{{ a.applicationNumber }}</strong></td>
                <td>{{ a.customerName }}</td>
                <td>{{ a.city }}</td>
                <td>{{ a.capacityKw }} kW ({{ a.roofDirection }})</td>
                <td><app-status-badge [status]="a.status" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #none><div class="empty-state">All submitted applications have engineers allocated.</div></ng-template>
      </div>
    </div>
  `,
  styles: [`.actions { display: flex; gap: 0.65rem; }`]
})
export class StaffDashboardComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly dashboard = signal<StaffDashboardDto | null>(null);

  ngOnInit(): void {
    this.api.getStaffDashboard().subscribe(d => this.dashboard.set(d));
  }
}

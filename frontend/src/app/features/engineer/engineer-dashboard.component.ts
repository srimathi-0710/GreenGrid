import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { EngineerDashboardDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-engineer-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Solar Engineer Portal</h1>
          <p class="page-subtitle">Manage assigned rooftop inspections, technical reports, and installation milestones</p>
        </div>
        <a routerLink="/engineer/inspections" class="btn btn-primary">View All Inspections</a>
      </div>

      <div class="kpi-grid" *ngIf="dashboard() as d">
        <div class="glass-card kpi-card">
          <span class="kpi-label">Active Inspections</span>
          <span class="kpi-value">{{ d.assignedInspectionsCount }}</span>
          <span class="kpi-accent">Assigned to you</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Completed Inspections</span>
          <span class="kpi-value">{{ d.completedInspectionsCount }}</span>
          <span class="kpi-accent">Reports submitted</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Active Installations</span>
          <span class="kpi-value">{{ d.activeInstallationsCount }}</span>
          <span class="kpi-accent"><a routerLink="/engineer/installations">Update progress &rarr;</a></span>
        </div>
      </div>

      <div class="glass-card" *ngIf="dashboard() as d">
        <h3>Upcoming Site Inspections</h3>
        <div class="table-wrap" *ngIf="d.upcomingInspections.length; else noInsp">
          <table class="gg-table">
            <thead>
              <tr>
                <th>Application</th>
                <th>Customer &amp; Site</th>
                <th>Schedule</th>
                <th>Capacity / Roof</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let i of d.upcomingInspections">
                <td><strong>{{ i.applicationNumber }}</strong></td>
                <td>{{ i.customerName }}<br><small>{{ i.location }}, {{ i.city }}</small></td>
                <td>{{ i.scheduledDate | date:'mediumDate' }}<br><small>{{ i.scheduledTimeSlot }}</small></td>
                <td>{{ i.requestedCapacityKw }} kW • {{ i.roofDirection }}</td>
                <td><app-status-badge [status]="i.status" /></td>
                <td>
                  <div class="btn-row">
                    <a [routerLink]="['/engineer/inspections', i.id]" class="btn btn-outline btn-sm">Details</a>
                    <a [routerLink]="['/engineer/inspections', i.id, 'report']" class="btn btn-primary btn-sm">Report</a>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #noInsp>
          <div class="empty-state">No upcoming inspections assigned to you.</div>
        </ng-template>
      </div>
    </div>
  `,
  styles: [`.btn-row { display: flex; gap: 0.4rem; }`]
})
export class EngineerDashboardComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly dashboard = signal<EngineerDashboardDto | null>(null);

  ngOnInit(): void {
    this.api.getEngineerDashboard().subscribe(d => this.dashboard.set(d));
  }
}

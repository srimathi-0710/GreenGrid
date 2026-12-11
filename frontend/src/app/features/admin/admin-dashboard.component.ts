import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { AdminDashboardDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Admin Command Center</h1>
          <p class="page-subtitle">Real-time solar subsidy metrics, capacity installed, and high-capacity pipeline</p>
        </div>
        <div class="actions">
          <a routerLink="/admin/applications" class="btn btn-primary">Manage Applications</a>
          <a routerLink="/admin/reports" class="btn btn-solar">ADO.NET Full Report</a>
        </div>
      </div>

      <div class="kpi-grid" *ngIf="dashboard() as d">
        <div class="glass-card kpi-card">
          <span class="kpi-label">Customers / Engineers</span>
          <span class="kpi-value">{{ d.totalCustomers }} / {{ d.totalEngineers }}</span>
          <span class="kpi-accent">Active platform accounts</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Solar Applications</span>
          <span class="kpi-value">{{ d.totalApplications }}</span>
          <span class="kpi-accent">{{ d.pendingApplications }} pending review</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Payments Collected</span>
          <span class="kpi-value">\${{ d.totalPaymentsCollected | number:'1.0-0' }}</span>
          <span class="kpi-accent">Rebates granted: \${{ d.totalGreenRebateGranted | number:'1.0-0' }}</span>
        </div>
        <div class="glass-card kpi-card">
          <span class="kpi-label">Installed Capacity</span>
          <span class="kpi-value">{{ d.totalInstalledCapacityKw }} kW</span>
          <span class="kpi-accent">{{ d.completedInstallations }} completed • {{ d.activeInstallations }} active</span>
        </div>
      </div>

      <div class="dash-grid" *ngIf="dashboard() as d">
        <div class="glass-card">
          <h3>Applications by Workflow Status</h3>
          <div class="bar-chart" *ngIf="d.applicationsByStatus.length; else noChart">
            <div class="bar-row" *ngFor="let item of d.applicationsByStatus">
              <div class="bar-label">
                <span>{{ item.status }}</span>
                <strong>{{ item.count }}</strong>
              </div>
              <div class="bar-track">
                <div class="bar-fill" [style.width.%]="barPercent(item.count, d.totalApplications)"></div>
              </div>
            </div>
          </div>
          <ng-template #noChart><div class="empty-state">No application metrics yet.</div></ng-template>
        </div>

        <div class="glass-card">
          <h3>High-Capacity Solar Requests (&ge; 5 kW)</h3>
          <div class="table-wrap" *ngIf="d.highCapacityRequests.length; else noHigh">
            <table class="gg-table">
              <thead>
                <tr><th>App #</th><th>Customer</th><th>Capacity</th><th>Roof</th><th>Status</th></tr>
              </thead>
              <tbody>
                <tr *ngFor="let r of d.highCapacityRequests">
                  <td><strong>{{ r.applicationNumber }}</strong></td>
                  <td>{{ r.customerName }}<br><small>{{ r.city }}</small></td>
                  <td><strong>{{ r.capacityKw }} kW</strong></td>
                  <td>{{ r.roofDirection }}</td>
                  <td><app-status-badge [status]="r.status" /></td>
                </tr>
              </tbody>
            </table>
          </div>
          <ng-template #noHigh><div class="empty-state">No high-capacity requests yet.</div></ng-template>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .actions { display: flex; gap: 0.6rem; }
    .dash-grid { display: grid; grid-template-columns: 1fr 1.35fr; gap: 1.25rem; }
    .bar-chart { display: flex; flex-direction: column; gap: 0.75rem; margin-top: 1rem; }
    .bar-label { display: flex; justify-content: space-between; font-size: 0.82rem; margin-bottom: 0.2rem; }
    .bar-track { height: 9px; border-radius: 999px; background: rgba(20, 83, 45, 0.1); overflow: hidden; }
    .bar-fill { height: 100%; border-radius: 999px; background: linear-gradient(90deg, #059669, #facc15); }
    @media (max-width: 920px) { .dash-grid { grid-template-columns: 1fr; } }
  `]
})
export class AdminDashboardComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly dashboard = signal<AdminDashboardDto | null>(null);

  ngOnInit(): void {
    this.api.getAdminDashboard().subscribe(d => this.dashboard.set(d));
  }

  barPercent(count: number, total: number): number {
    return total <= 0 ? 0 : Math.max(8, Math.round((count / total) * 100));
  }
}

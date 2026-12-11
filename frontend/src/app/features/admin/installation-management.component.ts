import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { InstallationDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-installation-management',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Installation Management</h1>
          <p class="page-subtitle">Track active rooftop deployments, timelines, and QR verification tokens</p>
        </div>
      </div>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="installations().length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Application</th><th>Customer &amp; Site</th><th>Engineer</th><th>Timeline</th><th>Progress</th><th>QR Token</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let i of installations()">
                <td><strong>{{ i.applicationNumber }}</strong><br><small>{{ i.capacityKw }} kW</small></td>
                <td>{{ i.customerName }}<br><small>{{ i.location }}</small></td>
                <td>{{ i.engineerName || 'Unassigned' }}</td>
                <td>{{ i.scheduledStartDate | date:'mediumDate' }} &rarr; {{ i.estimatedCompletionDate | date:'mediumDate' }}</td>
                <td><strong>{{ i.progressPercentage }}%</strong></td>
                <td><code>{{ i.qrVerificationCode }}</code></td>
                <td><app-status-badge [status]="i.status" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No installations scheduled yet.</div></ng-template>
      </div>
    </div>
  `
})
export class InstallationManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly installations = signal<InstallationDto[]>([]);
  ngOnInit(): void { this.api.getInstallations().subscribe(list => this.installations.set(list)); }
}

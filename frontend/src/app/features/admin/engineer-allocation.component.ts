import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { EngineerSummaryDto, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-engineer-allocation',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Engineer Allocation</h1>
          <p class="page-subtitle">Assign solar engineers manually or use automatic workload &amp; location matching</p>
        </div>
      </div>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="applications().length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Application</th><th>Location</th><th>Capacity</th><th>Status</th><th>Select Engineer</th><th>Action</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let app of applications()">
                <td><strong>{{ app.applicationNumber }}</strong><br><small>{{ app.customerName }}</small></td>
                <td>{{ app.city }}</td>
                <td>{{ app.capacityKw }} kW ({{ app.roofDirection }})</td>
                <td><app-status-badge [status]="app.status" /></td>
                <td>
                  <select class="form-control" [(ngModel)]="selectedEng[app.id]">
                    <option [ngValue]="undefined">Choose Engineer...</option>
                    <option *ngFor="let e of engineers()" [ngValue]="e.id">
                      {{ e.fullName }} ({{ e.serviceLocation }} • {{ e.activeInspectionsCount }}/{{ e.maxConcurrentInspections }})
                    </option>
                  </select>
                </td>
                <td>
                  <div class="btn-row">
                    <button class="btn btn-primary btn-sm" (click)="assign(app.id, false)" [disabled]="!selectedEng[app.id]">Assign</button>
                    <button class="btn btn-solar btn-sm" (click)="assign(app.id, true)">Auto-Allocate</button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No applications available for allocation.</div></ng-template>
      </div>
    </div>
  `,
  styles: [`.btn-row { display: flex; gap: 0.4rem; }`]
})
export class EngineerAllocationComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly applications = signal<SolarRequestDto[]>([]);
  readonly engineers = signal<EngineerSummaryDto[]>([]);
  selectedEng: Record<number, number | undefined> = {};

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getApplications({ page: 1, pageSize: 40 }).subscribe(res => this.applications.set(res.items));
    this.api.getEngineers().subscribe(e => this.engineers.set(e));
  }

  assign(requestId: number, auto: boolean): void {
    this.api.allocateEngineer(requestId, auto ? null : this.selectedEng[requestId], auto).subscribe(updated => {
      this.notify.success(`Assigned ${updated.assignedEngineerName} to ${updated.applicationNumber}.`);
      this.load();
    });
  }
}

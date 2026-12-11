import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { InstallationDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-installation-update',
  standalone: true,
  imports: [CommonModule, FormsModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Installation Progress Updates</h1>
          <p class="page-subtitle">Update field milestones, completion percentages, and trigger final completion notifications</p>
        </div>
      </div>

      <div class="cards" *ngIf="installations().length; else empty">
        <div class="glass-card" *ngFor="let inst of installations()">
          <div class="head">
            <div>
              <h3>{{ inst.applicationNumber }} &bull; {{ inst.customerName }}</h3>
              <span class="muted">{{ inst.location }} • {{ inst.capacityKw }} kW</span>
            </div>
            <app-status-badge [status]="inst.status" />
          </div>

          <div class="form-grid mt">
            <div class="form-field">
              <label>Milestone Status</label>
              <select class="form-control" [(ngModel)]="inst.status">
                <option value="Scheduled">Scheduled</option>
                <option value="SitePreparation">SitePreparation</option>
                <option value="MountingInProgress">MountingInProgress</option>
                <option value="WiringAndInverter">WiringAndInverter</option>
                <option value="GridInspection">GridInspection</option>
                <option value="Completed">Completed</option>
                <option value="OnHold">OnHold</option>
              </select>
            </div>

            <div class="form-field">
              <label>Progress (%)</label>
              <input type="number" min="0" max="100" class="form-control" [(ngModel)]="inst.progressPercentage" />
            </div>

            <div class="form-field full">
              <label>Milestone Notes</label>
              <input class="form-control" [(ngModel)]="inst.milestoneNotes" placeholder="Mounting rails installed, inverter commissioned..." />
            </div>
          </div>

          <div class="actions">
            <button class="btn btn-primary btn-sm" (click)="save(inst)">Save Progress</button>
          </div>
        </div>
      </div>

      <ng-template #empty>
        <div class="glass-card empty-state">No installations assigned to you yet.</div>
      </ng-template>
    </div>
  `,
  styles: [`
    .cards { display: flex; flex-direction: column; gap: 1rem; }
    .head { display: flex; justify-content: space-between; align-items: flex-start; }
    .muted { font-size: 0.8rem; color: var(--gg-text-muted); }
    .mt { margin-top: 1rem; }
    .full { grid-column: 1 / -1; }
    .actions { display: flex; justify-content: flex-end; margin-top: 0.85rem; }
  `]
})
export class InstallationUpdateComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);
  readonly installations = signal<InstallationDto[]>([]);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.api.getInstallations().subscribe(list => this.installations.set(list));
  }

  save(inst: InstallationDto): void {
    this.api.updateInstallationProgress(inst.id, {
      status: inst.status,
      progressPercentage: inst.progressPercentage,
      milestoneNotes: inst.milestoneNotes ?? undefined
    }).subscribe(() => {
      this.notify.success(`Installation for ${inst.applicationNumber} updated.`);
      this.load();
    });
  }
}

import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { InspectionDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-inspection-details',
  standalone: true,
  imports: [CommonModule, RouterModule, StatusBadgeComponent],
  template: `
    <div class="animate-in" *ngIf="inspection() as i">
      <div class="page-header">
        <div>
          <h1 class="page-title">Inspection Details &bull; {{ i.applicationNumber }}</h1>
          <p class="page-subtitle">{{ i.customerName }} — {{ i.location }}, {{ i.city }}</p>
        </div>
        <div class="actions">
          <a routerLink="/engineer/inspections" class="btn btn-outline">Back</a>
          <a [routerLink]="['/engineer/inspections', i.id, 'report']" class="btn btn-primary">Submit / Edit Report</a>
        </div>
      </div>

      <div class="glass-card detail-grid">
        <div><span>Status</span><app-status-badge [status]="i.status" /></div>
        <div><span>Scheduled</span><strong>{{ i.scheduledDate | date:'mediumDate' }} ({{ i.scheduledTimeSlot }})</strong></div>
        <div><span>Requested Capacity</span><strong>{{ i.requestedCapacityKw }} kW</strong></div>
        <div><span>Roof Area &amp; Direction</span><strong>{{ i.roofAreaSqFt }} sq ft • {{ i.roofDirection }}</strong></div>
        <div><span>Roof Suitability</span><strong>{{ i.roofSuitability }}</strong></div>
        <div><span>Shading Factor</span><strong>{{ i.shadingFactorPercent }}%</strong></div>
        <div><span>Recommended Panel</span><strong>{{ i.recommendedPanelType || 'Not yet set' }}</strong></div>
        <div><span>Recommended Capacity</span><strong>{{ i.recommendedCapacityKw ?? i.requestedCapacityKw }} kW</strong></div>
      </div>

      <div class="glass-card mt">
        <h3>Inspection Photographs</h3>
        <div class="upload-row">
          <label class="btn btn-outline btn-sm">
            + Upload Inspection Photo
            <input type="file" hidden accept=".png,.jpg,.jpeg,.webp" (change)="uploadPhoto(i.id, $event)" />
          </label>
        </div>
        <div class="photo-grid" *ngIf="i.photoUrls.length; else noPhotos">
          <a *ngFor="let url of i.photoUrls" [href]="apiOrigin + url" target="_blank" class="photo-card">
            <img [src]="apiOrigin + url" alt="Roof Inspection Photo" />
          </a>
        </div>
        <ng-template #noPhotos><p class="muted">No inspection photos uploaded yet.</p></ng-template>
      </div>
    </div>
  `,
  styles: [`
    .actions { display: flex; gap: 0.6rem; }
    .detail-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(210px, 1fr)); gap: 1rem; }
    .detail-grid span { display: block; font-size: 0.75rem; color: var(--gg-text-muted); margin-bottom: 0.25rem; }
    .mt { margin-top: 1.25rem; }
    .upload-row { margin: 0.75rem 0; }
    .photo-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 0.75rem; }
    .photo-card img { width: 100%; height: 130px; object-fit: cover; border-radius: 10px; border: 1px solid rgba(0,0,0,0.08); }
    .muted { color: var(--gg-text-muted); font-size: 0.85rem; }
  `]
})
export class InspectionDetailsComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly apiOrigin = environment.apiOrigin;
  readonly inspection = signal<InspectionDto | null>(null);

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (id) this.load(id);
  }

  load(id: number): void {
    this.api.getInspectionById(id).subscribe(res => this.inspection.set(res));
  }

  uploadPhoto(id: number, event: Event): void {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (!file) return;
    this.api.uploadInspectionPhoto(id, file).subscribe(res => {
      this.inspection.set(res);
      this.notify.success('Inspection photo uploaded.');
    });
  }
}

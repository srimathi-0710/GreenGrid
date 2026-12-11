import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { InspectionDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-inspection-tracking',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Inspection Tracking</h1>
          <p class="page-subtitle">View scheduled roof inspections, engineer notes, panel recommendations, and photos</p>
        </div>
      </div>

      <div class="cards-grid" *ngIf="inspections().length; else empty">
        <div class="glass-card glass-card-hover" *ngFor="let insp of inspections()">
          <div class="card-head">
            <div>
              <strong>{{ insp.applicationNumber }}</strong>
              <div class="muted">{{ insp.location }}, {{ insp.city }}</div>
            </div>
            <app-status-badge [status]="insp.status" />
          </div>

          <div class="meta-grid">
            <div><span>Engineer</span><strong>{{ insp.engineerName }}</strong></div>
            <div><span>Schedule</span><strong>{{ insp.scheduledDate | date:'mediumDate' }} ({{ insp.scheduledTimeSlot }})</strong></div>
            <div><span>Roof Suitability</span><strong>{{ insp.roofSuitability }}</strong></div>
            <div><span>Shading Factor</span><strong>{{ insp.shadingFactorPercent }}%</strong></div>
            <div><span>Recommended Panel</span><strong>{{ insp.recommendedPanelType || 'Pending Report' }}</strong></div>
            <div><span>Rec. Capacity</span><strong>{{ insp.recommendedCapacityKw ?? insp.requestedCapacityKw }} kW</strong></div>
          </div>

          <p class="findings" *ngIf="insp.findings"><strong>Findings:</strong> {{ insp.findings }}</p>

          <div class="photos" *ngIf="insp.photoUrls.length">
            <a *ngFor="let p of insp.photoUrls; let idx = index" [href]="apiOrigin + p" target="_blank" class="btn btn-outline btn-sm">
              Photo {{ idx + 1 }}
            </a>
          </div>
        </div>
      </div>

      <ng-template #empty>
        <div class="glass-card empty-state">No inspections have been scheduled for your applications yet.</div>
      </ng-template>
    </div>
  `,
  styles: [`
    .cards-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(330px, 1fr)); gap: 1rem; }
    .card-head { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1rem; }
    .muted { font-size: 0.78rem; color: var(--gg-text-muted); }
    .meta-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 0.65rem; font-size: 0.84rem; }
    .meta-grid span { display: block; font-size: 0.72rem; color: var(--gg-text-muted); }
    .findings { margin: 0.9rem 0 0; padding: 0.65rem; border-radius: 10px; background: rgba(16, 185, 129, 0.08); font-size: 0.84rem; }
    .photos { display: flex; flex-wrap: wrap; gap: 0.45rem; margin-top: 0.75rem; }
  `]
})
export class InspectionTrackingComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  readonly apiOrigin = environment.apiOrigin;
  readonly inspections = signal<InspectionDto[]>([]);

  ngOnInit(): void {
    this.api.getInspections(1, 30).subscribe(res => this.inspections.set(res.items));
  }
}

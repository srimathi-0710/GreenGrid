import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { InspectionDto } from '../../core/models/greengrid.models';

@Component({
  selector: 'app-inspection-report',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Submit Inspection Report</h1>
          <p class="page-subtitle" *ngIf="inspection() as i">
            Application {{ i.applicationNumber }} &bull; {{ i.location }}, {{ i.city }}
          </p>
        </div>
        <a routerLink="/engineer/inspections" class="btn btn-outline">Back to Inspections</a>
      </div>

      <form [formGroup]="form" (ngSubmit)="submit()" class="glass-card form-grid">
        <div class="form-field">
          <label>Roof Suitability</label>
          <select class="form-control" formControlName="roofSuitability">
            <option value="Excellent">Excellent</option>
            <option value="Good">Good</option>
            <option value="Moderate">Moderate</option>
            <option value="Unsuitable">Unsuitable</option>
          </select>
        </div>

        <div class="form-field">
          <label>Shading Factor (%)</label>
          <input type="number" class="form-control" formControlName="shadingFactorPercent" />
        </div>

        <div class="form-field">
          <label>Recommended Solar Panel Type</label>
          <select class="form-control" formControlName="recommendedPanelType">
            <option value="Monocrystalline PERC 550W">Monocrystalline PERC 550W</option>
            <option value="Bifacial N-Type TOPCon 580W">Bifacial N-Type TOPCon 580W</option>
            <option value="Polycrystalline 450W">Polycrystalline 450W</option>
          </select>
        </div>

        <div class="form-field">
          <label>Recommended Capacity (kW)</label>
          <input type="number" step="0.5" class="form-control" formControlName="recommendedCapacityKw" />
        </div>

        <div class="form-field full">
          <label>Structural &amp; Electrical Notes</label>
          <textarea rows="2" class="form-control" formControlName="structuralNotes" placeholder="Rafter condition, inverter mounting wall, earthing pit location..."></textarea>
        </div>

        <div class="form-field full">
          <label>Inspection Findings Summary</label>
          <textarea rows="4" class="form-control" formControlName="findings" placeholder="Detailed roof assessment and solar yield observations (min 10 chars)..."></textarea>
        </div>

        <div class="form-field full">
          <label>Attach Site Photo (Optional)</label>
          <input type="file" class="form-control" accept=".png,.jpg,.jpeg,.webp" (change)="onPhoto($event)" />
        </div>

        <div class="submit-row full">
          <button type="submit" class="btn btn-primary" [disabled]="submitting() || form.invalid">
            {{ submitting() ? 'Submitting Report...' : 'Complete Inspection & Submit Report' }}
          </button>
        </div>
      </form>
    </div>
  `,
  styles: [`
    .full { grid-column: 1 / -1; }
    .submit-row { display: flex; justify-content: flex-end; }
  `]
})
export class InspectionReportComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly inspection = signal<InspectionDto | null>(null);
  readonly submitting = signal(false);
  private inspectionId = 0;
  private selectedPhoto: File | null = null;

  readonly form = this.fb.nonNullable.group({
    roofSuitability: ['Excellent', [Validators.required]],
    shadingFactorPercent: [8, [Validators.required, Validators.min(0), Validators.max(100)]],
    recommendedPanelType: ['Monocrystalline PERC 550W', [Validators.required]],
    recommendedCapacityKw: [6, [Validators.required, Validators.min(1), Validators.max(50)]],
    structuralNotes: [''],
    findings: ['', [Validators.required, Validators.minLength(10)]]
  });

  ngOnInit(): void {
    this.inspectionId = Number(this.route.snapshot.paramMap.get('id'));
    if (this.inspectionId) {
      this.api.getInspectionById(this.inspectionId).subscribe(i => {
        this.inspection.set(i);
        this.form.patchValue({
          recommendedCapacityKw: i.recommendedCapacityKw ?? i.requestedCapacityKw
        });
      });
    }
  }

  onPhoto(event: Event): void {
    this.selectedPhoto = (event.target as HTMLInputElement).files?.[0] ?? null;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    const val = this.form.getRawValue();
    this.api.submitInspectionReport(this.inspectionId, { ...val, photoUrls: [] }).subscribe({
      next: () => {
        if (this.selectedPhoto) {
          this.api.uploadInspectionPhoto(this.inspectionId, this.selectedPhoto).subscribe({
            next: () => this.finish(),
            error: () => this.finish()
          });
        } else {
          this.finish();
        }
      },
      error: () => this.submitting.set(false)
    });
  }

  private finish(): void {
    this.submitting.set(false);
    this.notify.success('Inspection report submitted successfully!');
    this.router.navigate(['/engineer/inspections']);
  }
}

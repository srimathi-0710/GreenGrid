import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { RoofDirection } from '../../core/models/greengrid.models';

@Component({
  selector: 'app-solar-application',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Submit Rooftop Solar Application</h1>
          <p class="page-subtitle">Provide your roof specifications to apply for subsidy &amp; inspection</p>
        </div>
      </div>

      <div class="alert-banner" [ngClass]="isRebateEligible() ? 'alert-success' : 'alert-warning'">
        <strong *ngIf="isRebateEligible()">✓ Eligible for 18% GreenGrid Green Rebate!</strong>
        <strong *ngIf="!isRebateEligible()">Standard Subsidy Tier:</strong>
        <span>
          {{ isRebateEligible()
            ? ' Your configuration (>= 5 kW & South-facing roof) qualifies for the 18% Green Rebate.'
            : ' Systems >= 5 kW with a South-facing roof qualify for the 18% GreenGrid Green Rebate.' }}
        </span>
      </div>

      <form [formGroup]="form" (ngSubmit)="submit()" class="glass-card form-grid">
        <div class="form-field">
          <label>Roof Area (sq ft)</label>
          <input type="number" class="form-control" formControlName="roofAreaSqFt" />
          <span class="field-error" *ngIf="form.controls.roofAreaSqFt.touched && form.controls.roofAreaSqFt.invalid">Must be 50 - 100,000 sq ft.</span>
        </div>

        <div class="form-field">
          <label>Proposed Capacity (kW, 1–50)</label>
          <input type="number" step="0.5" class="form-control" formControlName="capacityKw" />
          <span class="field-error" *ngIf="form.controls.capacityKw.touched && form.controls.capacityKw.invalid">Capacity must be between 1 and 50 kW.</span>
        </div>

        <div class="form-field">
          <label>Roof Direction</label>
          <select class="form-control" formControlName="roofDirection">
            <option value="South">South</option>
            <option value="SouthEast">SouthEast</option>
            <option value="SouthWest">SouthWest</option>
            <option value="Flat">Flat</option>
            <option value="East">East</option>
            <option value="West">West</option>
            <option value="North">North</option>
          </select>
        </div>

        <div class="form-field">
          <label>Roof Material / Type</label>
          <select class="form-control" formControlName="roofType">
            <option value="Concrete Flat">Concrete Flat</option>
            <option value="Standing Seam Metal">Standing Seam Metal</option>
            <option value="Asphalt Shingle">Asphalt Shingle</option>
            <option value="Clay Tile">Clay Tile</option>
          </select>
        </div>

        <div class="form-field">
          <label>Installation Address / Location</label>
          <input class="form-control" formControlName="location" placeholder="742 Evergreen Solar Way" />
        </div>

        <div class="form-field">
          <label>City</label>
          <input class="form-control" formControlName="city" placeholder="Austin" />
        </div>

        <div class="form-field">
          <label>Monthly Electricity Bill (\$)</label>
          <input type="number" class="form-control" formControlName="monthlyElectricityBill" />
        </div>

        <div class="form-field">
          <label>Monthly Consumption (kWh)</label>
          <input type="number" class="form-control" formControlName="monthlyConsumptionKwh" />
        </div>

        <div class="form-field full">
          <label>Supporting Document (Optional: Utility Bill or Roof Photo PDF/PNG/JPG)</label>
          <input type="file" class="form-control" accept=".pdf,.png,.jpg,.jpeg,.webp" (change)="onFileSelected($event)" />
        </div>

        <div class="form-field full">
          <label>Notes for Inspector</label>
          <textarea rows="3" class="form-control" formControlName="notes" placeholder="Any roof access notes, shading trees, or gate codes..."></textarea>
        </div>

        <div class="submit-row">
          <button type="submit" class="btn btn-primary" [disabled]="submitting() || form.invalid">
            {{ submitting() ? 'Submitting...' : 'Submit Solar Application' }}
          </button>
        </div>
      </form>
    </div>
  `,
  styles: [`
    .full { grid-column: 1 / -1; }
    .submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; }
  `]
})
export class SolarApplicationComponent {
  private readonly fb = inject(FormBuilder);
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);
  private readonly router = inject(Router);

  readonly submitting = signal(false);
  private selectedFile: File | null = null;

  readonly form = this.fb.nonNullable.group({
    roofAreaSqFt: [1200, [Validators.required, Validators.min(50), Validators.max(100000)]],
    capacityKw: [6.5, [Validators.required, Validators.min(1), Validators.max(50)]],
    roofDirection: ['South' as RoofDirection, [Validators.required]],
    roofType: ['Concrete Flat', [Validators.required]],
    location: ['', [Validators.required, Validators.minLength(5)]],
    city: ['', [Validators.required, Validators.minLength(2)]],
    monthlyElectricityBill: [220, [Validators.min(0)]],
    monthlyConsumptionKwh: [980, [Validators.min(0)]],
    notes: [''],
    submitImmediately: [true]
  });

  isRebateEligible(): boolean {
    const { capacityKw, roofDirection } = this.form.getRawValue();
    return Number(capacityKw) >= 5 && roofDirection === 'South';
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.api.createApplication(this.form.getRawValue()).subscribe({
      next: created => {
        if (this.selectedFile) {
          this.api.uploadApplicationDocument(created.id, this.selectedFile).subscribe({
            next: () => this.finishSubmit(created.applicationNumber),
            error: () => this.finishSubmit(created.applicationNumber)
          });
        } else {
          this.finishSubmit(created.applicationNumber);
        }
      },
      error: () => this.submitting.set(false)
    });
  }

  private finishSubmit(appNumber: string): void {
    this.submitting.set(false);
    this.notify.success(`Application ${appNumber} submitted successfully!`);
    this.router.navigate(['/customer/applications']);
  }
}

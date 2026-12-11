import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { EngineerSummaryDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-engineer-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Engineer Management</h1>
          <p class="page-subtitle">Manage certified solar inspection engineers, service regions, and availability</p>
        </div>
        <button class="btn btn-primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Close Form' : '+ Add Engineer' }}</button>
      </div>

      <form *ngIf="showForm()" [formGroup]="form" (ngSubmit)="create()" class="glass-card form-grid mb">
        <div class="form-field"><label>Full Name</label><input class="form-control" formControlName="fullName" /></div>
        <div class="form-field"><label>Email</label><input type="email" class="form-control" formControlName="email" /></div>
        <div class="form-field"><label>Phone</label><input class="form-control" formControlName="phoneNumber" /></div>
        <div class="form-field"><label>Temporary Password</label><input type="password" class="form-control" formControlName="password" /></div>
        <div class="form-field"><label>Employee Code</label><input class="form-control" formControlName="employeeCode" placeholder="ENG-103" /></div>
        <div class="form-field"><label>License Number</label><input class="form-control" formControlName="licenseNumber" placeholder="NABCEP-PV-1030" /></div>
        <div class="form-field"><label>Service City / Region</label><input class="form-control" formControlName="serviceLocation" placeholder="Austin" /></div>
        <div class="form-field"><label>Max Concurrent Jobs</label><input type="number" class="form-control" formControlName="maxConcurrentInspections" /></div>
        <div class="submit-row"><button type="submit" class="btn btn-primary" [disabled]="form.invalid">Create Engineer Account</button></div>
      </form>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="engineers().length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Engineer</th><th>Code / License</th><th>Region</th><th>Workload</th><th>Status</th><th>Action</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let e of engineers()">
                <td><strong>{{ e.fullName }}</strong><br><small>{{ e.email }}</small></td>
                <td>{{ e.employeeCode }}<br><small>{{ e.licenseNumber }}</small></td>
                <td>{{ e.serviceLocation }}<br><small>{{ e.specialization }}</small></td>
                <td><strong>{{ e.activeInspectionsCount }} / {{ e.maxConcurrentInspections }}</strong></td>
                <td><app-status-badge [status]="e.isAvailable ? 'Active' : 'OnHold'" /></td>
                <td>
                  <button class="btn btn-outline btn-sm" (click)="toggle(e)">
                    {{ e.isAvailable ? 'Set Unavailable' : 'Set Available' }}
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No engineers registered yet.</div></ng-template>
      </div>
    </div>
  `,
  styles: [`.mb { margin-bottom: 1.25rem; } .submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; }`]
})
export class EngineerManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly engineers = signal<EngineerSummaryDto[]>([]);
  readonly showForm = signal(false);

  readonly form = this.fb.nonNullable.group({
    fullName: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    phoneNumber: ['', [Validators.required]],
    password: ['', [Validators.required, Validators.minLength(8)]],
    employeeCode: ['', [Validators.required]],
    licenseNumber: ['', [Validators.required]],
    specialization: ['Residential & Commercial PV'],
    serviceLocation: ['', [Validators.required]],
    maxConcurrentInspections: [5, [Validators.min(1), Validators.max(25)]],
    yearsOfExperience: [4]
  });

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getEngineers().subscribe(e => this.engineers.set(e)); }

  create(): void {
    if (this.form.invalid) return;
    this.api.createEngineer(this.form.getRawValue()).subscribe(e => {
      this.notify.success(`Engineer ${e.fullName} (${e.employeeCode}) added.`);
      this.showForm.set(false);
      this.form.reset({ specialization: 'Residential & Commercial PV', maxConcurrentInspections: 5, yearsOfExperience: 4 });
      this.load();
    });
  }

  toggle(e: EngineerSummaryDto): void {
    this.api.updateEngineerAvailability(e.id, { isAvailable: !e.isAvailable }).subscribe(() => {
      this.notify.success(`Updated availability for ${e.fullName}.`);
      this.load();
    });
  }
}

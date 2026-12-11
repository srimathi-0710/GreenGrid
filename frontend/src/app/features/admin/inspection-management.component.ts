import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { EngineerSummaryDto, InspectionDto, PagedResult, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { PaginationComponent } from '../../shared/components/pagination.component';

@Component({
  selector: 'app-inspection-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, StatusBadgeComponent, PaginationComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Inspection Management</h1>
          <p class="page-subtitle">Schedule roof inspections and review engineer findings</p>
        </div>
        <button class="btn btn-primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Close' : '+ Schedule Inspection' }}</button>
      </div>

      <form *ngIf="showForm()" [formGroup]="form" (ngSubmit)="schedule()" class="glass-card form-grid mb">
        <div class="form-field">
          <label>Application</label>
          <select class="form-control" formControlName="solarRequestId">
            <option *ngFor="let a of applications()" [ngValue]="a.id">{{ a.applicationNumber }} ({{ a.city }})</option>
          </select>
        </div>
        <div class="form-field">
          <label>Engineer</label>
          <select class="form-control" formControlName="engineerId">
            <option *ngFor="let e of engineers()" [ngValue]="e.id">{{ e.fullName }} ({{ e.serviceLocation }})</option>
          </select>
        </div>
        <div class="form-field"><label>Date</label><input type="date" class="form-control" formControlName="scheduledDate" /></div>
        <div class="form-field">
          <label>Time Slot</label>
          <select class="form-control" formControlName="scheduledTimeSlot">
            <option value="09:00-11:00">09:00-11:00</option>
            <option value="11:00-13:00">11:00-13:00</option>
            <option value="14:00-16:00">14:00-16:00</option>
          </select>
        </div>
        <div class="submit-row"><button type="submit" class="btn btn-primary" [disabled]="form.invalid">Schedule</button></div>
      </form>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="result()?.items?.length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Application</th><th>Customer</th><th>Engineer</th><th>Schedule</th><th>Suitability / Panel</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let i of result()!.items">
                <td><strong>{{ i.applicationNumber }}</strong></td>
                <td>{{ i.customerName }}<br><small>{{ i.city }}</small></td>
                <td>{{ i.engineerName }}</td>
                <td>{{ i.scheduledDate | date:'mediumDate' }}<br><small>{{ i.scheduledTimeSlot }}</small></td>
                <td>{{ i.roofSuitability }}<br><small>{{ i.recommendedPanelType || 'Pending' }}</small></td>
                <td><app-status-badge [status]="i.status" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No inspections scheduled yet.</div></ng-template>
        <app-pagination *ngIf="result() as r" [page]="r.page" [totalPages]="r.totalPages" [totalCount]="r.totalCount" (pageChange)="load($event)" />
      </div>
    </div>
  `,
  styles: [`.mb { margin-bottom: 1.25rem; } .submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; }`]
})
export class InspectionManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly result = signal<PagedResult<InspectionDto> | null>(null);
  readonly applications = signal<SolarRequestDto[]>([]);
  readonly engineers = signal<EngineerSummaryDto[]>([]);
  readonly showForm = signal(false);

  readonly form = this.fb.nonNullable.group({
    solarRequestId: [0, [Validators.required, Validators.min(1)]],
    engineerId: [0, [Validators.required, Validators.min(1)]],
    scheduledDate: [new Date().toISOString().slice(0, 10), [Validators.required]],
    scheduledTimeSlot: ['11:00-13:00', [Validators.required]]
  });

  ngOnInit(): void {
    this.load(1);
    this.api.getApplications({ page: 1, pageSize: 40 }).subscribe(r => {
      this.applications.set(r.items);
      if (r.items.length) this.form.patchValue({ solarRequestId: r.items[0].id });
    });
    this.api.getEngineers().subscribe(e => {
      this.engineers.set(e);
      if (e.length) this.form.patchValue({ engineerId: e[0].id });
    });
  }

  load(page: number): void { this.api.getInspections(page, 10).subscribe(r => this.result.set(r)); }

  schedule(): void {
    if (this.form.invalid) return;
    this.api.scheduleInspection(this.form.getRawValue()).subscribe(insp => {
      this.notify.success(`Inspection scheduled for ${insp.applicationNumber}.`);
      this.showForm.set(false);
      this.load(1);
    });
  }
}

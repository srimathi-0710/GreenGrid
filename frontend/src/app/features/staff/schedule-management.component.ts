import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { EngineerSummaryDto, InspectionDto, InstallationDto, PaymentDto, SolarRequestDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-schedule-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Inspection &amp; Installation Scheduling</h1>
          <p class="page-subtitle">Coordinate field visits without engineer time-slot conflicts and monitor customer payments</p>
        </div>
      </div>

      <div class="two-col">
        <form [formGroup]="inspForm" (ngSubmit)="scheduleInspection()" class="glass-card form-grid">
          <h3 class="full">Schedule Site Inspection</h3>
          <div class="form-field full">
            <label>Solar Application</label>
            <select class="form-control" formControlName="solarRequestId">
              <option *ngFor="let a of applications()" [ngValue]="a.id">{{ a.applicationNumber }} — {{ a.customerName }} ({{ a.city }})</option>
            </select>
          </div>
          <div class="form-field full">
            <label>Engineer</label>
            <select class="form-control" formControlName="engineerId">
              <option *ngFor="let e of engineers()" [ngValue]="e.id">{{ e.fullName }} ({{ e.employeeCode }} • {{ e.serviceLocation }})</option>
            </select>
          </div>
          <div class="form-field">
            <label>Date</label>
            <input type="date" class="form-control" formControlName="scheduledDate" />
          </div>
          <div class="form-field">
            <label>Time Slot (HH:mm-HH:mm)</label>
            <select class="form-control" formControlName="scheduledTimeSlot">
              <option value="09:00-11:00">09:00-11:00</option>
              <option value="11:00-13:00">11:00-13:00</option>
              <option value="14:00-16:00">14:00-16:00</option>
              <option value="16:00-18:00">16:00-18:00</option>
            </select>
          </div>
          <button type="submit" class="btn btn-primary full" [disabled]="inspForm.invalid">Schedule Inspection</button>
        </form>

        <form [formGroup]="instForm" (ngSubmit)="scheduleInstallation()" class="glass-card form-grid">
          <h3 class="full">Schedule Paid Installation</h3>
          <div class="form-field full">
            <label>Paid Application</label>
            <select class="form-control" formControlName="solarRequestId">
              <option *ngFor="let a of paidApplications()" [ngValue]="a.id">{{ a.applicationNumber }} — {{ a.customerName }}</option>
            </select>
          </div>
          <div class="form-field full">
            <label>Lead Engineer</label>
            <select class="form-control" formControlName="engineerId">
              <option *ngFor="let e of engineers()" [ngValue]="e.id">{{ e.fullName }} ({{ e.serviceLocation }})</option>
            </select>
          </div>
          <div class="form-field">
            <label>Start Date</label>
            <input type="date" class="form-control" formControlName="scheduledStartDate" />
          </div>
          <div class="form-field">
            <label>Est. Completion Date</label>
            <input type="date" class="form-control" formControlName="estimatedCompletionDate" />
          </div>
          <button type="submit" class="btn btn-solar full" [disabled]="instForm.invalid">Schedule Installation</button>
        </form>
      </div>

      <div class="glass-card mt">
        <h3>Recent Customer Payments</h3>
        <div class="table-wrap" *ngIf="payments().length; else noPay">
          <table class="gg-table">
            <thead>
              <tr><th>Reference</th><th>Customer</th><th>Quote</th><th>Amount</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let p of payments()">
                <td><strong>{{ p.paymentReference }}</strong></td>
                <td>{{ p.customerName }}</td>
                <td>{{ p.quoteNumber }} ({{ p.applicationNumber }})</td>
                <td><strong>{{ p.currency }} {{ p.amount | number:'1.2-2' }}</strong></td>
                <td><app-status-badge [status]="p.status" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #noPay><div class="empty-state">No payments recorded yet.</div></ng-template>
      </div>
    </div>
  `,
  styles: [`
    .two-col { display: grid; grid-template-columns: 1fr 1fr; gap: 1.25rem; }
    .full { grid-column: 1 / -1; }
    .mt { margin-top: 1.25rem; }
    @media (max-width: 900px) { .two-col { grid-template-columns: 1fr; } }
  `]
})
export class ScheduleManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly applications = signal<SolarRequestDto[]>([]);
  readonly paidApplications = signal<SolarRequestDto[]>([]);
  readonly engineers = signal<EngineerSummaryDto[]>([]);
  readonly inspections = signal<InspectionDto[]>([]);
  readonly installations = signal<InstallationDto[]>([]);
  readonly payments = signal<PaymentDto[]>([]);

  private readonly today = new Date().toISOString().slice(0, 10);
  private readonly nextWeek = new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10);

  readonly inspForm = this.fb.nonNullable.group({
    solarRequestId: [0, [Validators.required, Validators.min(1)]],
    engineerId: [0, [Validators.required, Validators.min(1)]],
    scheduledDate: [this.today, [Validators.required]],
    scheduledTimeSlot: ['11:00-13:00', [Validators.required]]
  });

  readonly instForm = this.fb.nonNullable.group({
    solarRequestId: [0, [Validators.required, Validators.min(1)]],
    engineerId: [0],
    scheduledStartDate: [this.today, [Validators.required]],
    estimatedCompletionDate: [this.nextWeek, [Validators.required]]
  });

  ngOnInit(): void {
    this.loadAll();
  }

  loadAll(): void {
    this.api.getApplications({ page: 1, pageSize: 50 }).subscribe(res => {
      this.applications.set(res.items);
      const paid = res.items.filter(a => a.status === 'Paid');
      this.paidApplications.set(paid);
      if (res.items.length > 0 && !this.inspForm.controls.solarRequestId.value) {
        this.inspForm.patchValue({ solarRequestId: res.items[0].id });
      }
      if (paid.length > 0) {
        this.instForm.patchValue({ solarRequestId: paid[0].id });
      }
    });
    this.api.getEngineers().subscribe(e => {
      this.engineers.set(e);
      if (e.length > 0 && !this.inspForm.controls.engineerId.value) {
        this.inspForm.patchValue({ engineerId: e[0].id });
        this.instForm.patchValue({ engineerId: e[0].id });
      }
    });
    this.api.getPayments().subscribe(p => this.payments.set(p));
  }

  scheduleInspection(): void {
    if (this.inspForm.invalid) return;
    this.api.scheduleInspection(this.inspForm.getRawValue()).subscribe(insp => {
      this.notify.success(`Inspection scheduled for ${insp.applicationNumber} with ${insp.engineerName}.`);
      this.loadAll();
    });
  }

  scheduleInstallation(): void {
    if (this.instForm.invalid) return;
    this.api.scheduleInstallation(this.instForm.getRawValue()).subscribe(inst => {
      this.notify.success(`Installation scheduled for ${inst.applicationNumber}. QR: ${inst.qrVerificationCode}`);
      this.loadAll();
    });
  }
}

import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { RebateRuleDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-rebate-management',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Subsidy &amp; Rebate Rules</h1>
          <p class="page-subtitle">Configure GreenGrid rebate rules evaluated dynamically via Func&lt;&gt; and custom delegates</p>
        </div>
        <button class="btn btn-primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Close' : '+ New Rebate Rule' }}</button>
      </div>

      <form *ngIf="showForm()" [formGroup]="form" (ngSubmit)="create()" class="glass-card form-grid mb">
        <div class="form-field"><label>Rule Code</label><input class="form-control" formControlName="ruleCode" placeholder="GREEN-20" /></div>
        <div class="form-field"><label>Name</label><input class="form-control" formControlName="name" /></div>
        <div class="form-field"><label>Min kW</label><input type="number" class="form-control" formControlName="minCapacityKw" /></div>
        <div class="form-field"><label>Max kW</label><input type="number" class="form-control" formControlName="maxCapacityKw" /></div>
        <div class="form-field">
          <label>Required Roof Direction</label>
          <select class="form-control" formControlName="requiredRoofDirection">
            <option [ngValue]="null">Any Direction</option>
            <option value="South">South</option>
            <option value="SouthEast">SouthEast</option>
            <option value="SouthWest">SouthWest</option>
            <option value="Flat">Flat</option>
          </select>
        </div>
        <div class="form-field"><label>Rebate (%)</label><input type="number" class="form-control" formControlName="rebatePercentage" /></div>
        <div class="form-field"><label>Fixed Bonus (\$)</label><input type="number" class="form-control" formControlName="fixedSubsidyAmount" /></div>
        <div class="form-field"><label>Description</label><input class="form-control" formControlName="description" /></div>
        <div class="submit-row"><button type="submit" class="btn btn-primary" [disabled]="form.invalid">Save Rebate Rule</button></div>
      </form>

      <div class="glass-card">
        <div class="table-wrap" *ngIf="rules().length; else empty">
          <table class="gg-table">
            <thead>
              <tr><th>Code</th><th>Rule Name</th><th>Capacity Range</th><th>Roof Requirement</th><th>Rebate</th><th>Status</th><th>Action</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let r of rules()">
                <td><strong>{{ r.ruleCode }}</strong></td>
                <td>{{ r.name }}<br><small>{{ r.description }}</small></td>
                <td>{{ r.minCapacityKw }} – {{ r.maxCapacityKw }} kW</td>
                <td>{{ r.requiredRoofDirection || 'Any' }}</td>
                <td><strong>{{ r.rebatePercentage }}%</strong> <span *ngIf="r.fixedSubsidyAmount > 0">+ \${{ r.fixedSubsidyAmount }}</span></td>
                <td><app-status-badge [status]="r.isActive ? 'Active' : 'OnHold'" /></td>
                <td>
                  <button class="btn btn-outline btn-sm" (click)="toggle(r)">{{ r.isActive ? 'Disable' : 'Enable' }}</button>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #empty><div class="empty-state">No rebate rules configured.</div></ng-template>
      </div>
    </div>
  `,
  styles: [`.mb { margin-bottom: 1.25rem; } .submit-row { grid-column: 1 / -1; display: flex; justify-content: flex-end; }`]
})
export class RebateManagementComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(UiNotificationService);

  readonly rules = signal<RebateRuleDto[]>([]);
  readonly showForm = signal(false);

  readonly form = this.fb.group({
    ruleCode: ['', [Validators.required]],
    name: ['', [Validators.required]],
    description: [''],
    minCapacityKw: [5, [Validators.required]],
    maxCapacityKw: [50, [Validators.required]],
    requiredRoofDirection: ['South' as string | null],
    rebatePercentage: [18, [Validators.required, Validators.min(0), Validators.max(100)]],
    fixedSubsidyAmount: [0],
    isActive: [true]
  });

  ngOnInit(): void { this.load(); }
  load(): void { this.api.getRebateRules().subscribe(r => this.rules.set(r)); }

  create(): void {
    if (this.form.invalid) return;
    this.api.createRebateRule(this.form.getRawValue()).subscribe(rule => {
      this.notify.success(`Rebate rule ${rule.ruleCode} created.`);
      this.showForm.set(false);
      this.load();
    });
  }

  toggle(r: RebateRuleDto): void {
    this.api.toggleRebateRule(r.id, !r.isActive).subscribe(() => {
      this.notify.success(`Rule ${r.ruleCode} ${!r.isActive ? 'enabled' : 'disabled'}.`);
      this.load();
    });
  }
}

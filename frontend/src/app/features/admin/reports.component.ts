import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SolarApiService } from '../../core/services/solar-api.service';
import { UiNotificationService } from '../../core/services/ui-state.service';
import { AuditLogDto, PagedResult, SolarApplicationFullReportDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';
import { PaginationComponent } from '../../shared/components/pagination.component';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent, PaginationComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Reports, Stored Procedure &amp; Audit Logs</h1>
          <p class="page-subtitle">Powered by SQL Server ADO.NET stored procedure &amp; fn_CalculateGreenRebate</p>
        </div>
        <button class="btn btn-solar" (click)="triggerReminders()">Run Smart Maintenance Reminders</button>
      </div>

      <div class="glass-card mb">
        <h3>ADO.NET Joined Solar Application Report (Customer + Request + Inspection + Engineer + Quote)</h3>
        <div class="table-wrap" *ngIf="reportRows().length; else noRep">
          <table class="gg-table">
            <thead>
              <tr><th>App #</th><th>Customer</th><th>Capacity / Roof</th><th>Engineer</th><th>Quote / Payable</th><th>SQL Fn Rebate</th><th>Status</th></tr>
            </thead>
            <tbody>
              <tr *ngFor="let r of reportRows()">
                <td><strong>{{ r.applicationNumber }}</strong><br><small>{{ r.city }}</small></td>
                <td>{{ r.customerName }}<br><small>{{ r.customerEmail }}</small></td>
                <td>{{ r.capacityKw }} kW • {{ r.roofDirection }}</td>
                <td>{{ r.engineerName || '—' }}<br><small>{{ r.recommendedPanelType || '' }}</small></td>
                <td>{{ r.quoteNumber || '—' }}<br><strong *ngIf="r.finalPayableAmount != null">\${{ r.finalPayableAmount | number:'1.2-2' }}</strong></td>
                <td><strong>\${{ (r.sqlComputedGreenRebate ?? 0) | number:'1.2-2' }}</strong></td>
                <td><app-status-badge [status]="r.applicationStatus" /></td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #noRep><div class="empty-state">No report records found.</div></ng-template>
      </div>

      <div class="glass-card">
        <h3>System Audit Trail</h3>
        <div class="table-wrap" *ngIf="auditLogs()?.items?.length; else noAudit">
          <table class="gg-table">
            <thead><tr><th>Timestamp</th><th>Actor</th><th>Action</th><th>Entity</th><th>Details</th></tr></thead>
            <tbody>
              <tr *ngFor="let a of auditLogs()!.items">
                <td>{{ a.timestamp | date:'short' }}</td>
                <td>{{ a.userEmail }}</td>
                <td><strong>{{ a.action }}</strong></td>
                <td>{{ a.entityName }} #{{ a.entityId }}</td>
                <td>{{ a.details }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <ng-template #noAudit><div class="empty-state">No audit logs recorded yet.</div></ng-template>
        <app-pagination *ngIf="auditLogs() as l" [page]="l.page" [totalPages]="l.totalPages" [totalCount]="l.totalCount" (pageChange)="loadAudit($event)" />
      </div>
    </div>
  `,
  styles: [`.mb { margin-bottom: 1.25rem; }`]
})
export class ReportsComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly notify = inject(UiNotificationService);

  readonly reportRows = signal<SolarApplicationFullReportDto[]>([]);
  readonly auditLogs = signal<PagedResult<AuditLogDto> | null>(null);

  ngOnInit(): void {
    this.api.getFullAdoNetReport().subscribe(rows => this.reportRows.set(rows));
    this.loadAudit(1);
  }

  loadAudit(page: number): void {
    this.api.getAuditLogs(page, 12).subscribe(l => this.auditLogs.set(l));
  }

  triggerReminders(): void {
    this.api.runMaintenanceReminders().subscribe(res => {
      this.notify.success(`Generated ${res.remindersGenerated} smart maintenance reminder notification(s).`);
    });
  }
}

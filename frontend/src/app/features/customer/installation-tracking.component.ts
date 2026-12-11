import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { SolarApiService } from '../../core/services/solar-api.service';
import { InstallationDto } from '../../core/models/greengrid.models';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
  selector: 'app-installation-tracking',
  standalone: true,
  imports: [CommonModule, StatusBadgeComponent],
  template: `
    <div class="animate-in">
      <div class="page-header">
        <div>
          <h1 class="page-title">Installation Progress &amp; QR Verification</h1>
          <p class="page-subtitle">Follow live solar installation milestones and verify completion with your unique QR code</p>
        </div>
      </div>

      <div class="inst-list" *ngIf="installations().length; else empty">
        <div class="glass-card inst-card" *ngFor="let inst of installations()">
          <div class="inst-main">
            <div class="inst-head">
              <div>
                <h3>{{ inst.applicationNumber }} &bull; {{ inst.capacityKw }} kW</h3>
                <div class="muted">{{ inst.location }} &bull; Engineer: {{ inst.engineerName || 'Assigned Crew' }}</div>
              </div>
              <app-status-badge [status]="inst.status" />
            </div>

            <div class="progress-wrap">
              <div class="progress-label">
                <span>Completion Progress</span>
                <strong>{{ inst.progressPercentage }}%</strong>
              </div>
              <div class="progress-track">
                <div class="progress-fill" [style.width.%]="inst.progressPercentage"></div>
              </div>
            </div>

            <div class="milestones">
              <div *ngFor="let step of milestoneSteps; let idx = index"
                   class="milestone"
                   [class.done]="inst.progressPercentage >= step.pct">
                <span class="dot">{{ idx + 1 }}</span>
                <span>{{ step.label }}</span>
              </div>
            </div>

            <div class="dates">
              <span>Start: <strong>{{ inst.scheduledStartDate | date:'mediumDate' }}</strong></span>
              <span>Est. End: <strong>{{ inst.estimatedCompletionDate | date:'mediumDate' }}</strong></span>
              <span *ngIf="inst.maintenanceReminderDate">Next Maintenance Check: <strong>{{ inst.maintenanceReminderDate | date:'mediumDate' }}</strong></span>
            </div>

            <p class="notes" *ngIf="inst.milestoneNotes">{{ inst.milestoneNotes }}</p>
          </div>

          <div class="qr-box">
            <div class="qr-svg" *ngIf="inst.qrCodeSvg" [innerHTML]="trustSvg(inst.qrCodeSvg)"></div>
            <span class="qr-code-text">{{ inst.qrVerificationCode }}</span>
          </div>
        </div>
      </div>

      <ng-template #empty>
        <div class="glass-card empty-state">No installations scheduled yet. Installations begin once quotation payment is confirmed.</div>
      </ng-template>
    </div>
  `,
  styles: [`
    .inst-list { display: flex; flex-direction: column; gap: 1.25rem; }
    .inst-card { display: grid; grid-template-columns: 1fr 190px; gap: 1.5rem; align-items: center; }
    .inst-head { display: flex; justify-content: space-between; align-items: flex-start; margin-bottom: 1rem; }
    .muted { font-size: 0.8rem; color: var(--gg-text-muted); }
    .progress-wrap { margin-bottom: 1rem; }
    .progress-label { display: flex; justify-content: space-between; font-size: 0.82rem; margin-bottom: 0.35rem; }
    .progress-track { height: 10px; background: rgba(20, 83, 45, 0.12); border-radius: 999px; overflow: hidden; }
    .progress-fill { height: 100%; background: linear-gradient(90deg, #059669, #facc15); transition: width 0.4s ease; }
    .milestones { display: flex; flex-wrap: wrap; gap: 0.6rem; margin-bottom: 1rem; }
    .milestone { display: flex; align-items: center; gap: 0.35rem; font-size: 0.76rem; color: var(--gg-text-muted); }
    .milestone .dot { width: 20px; height: 20px; border-radius: 50%; display: grid; place-items: center; background: #e5e7eb; font-weight: 700; font-size: 0.7rem; }
    .milestone.done { color: var(--gg-forest-800); font-weight: 700; }
    .milestone.done .dot { background: var(--gg-emerald-500); color: #fff; }
    .dates { display: flex; flex-wrap: wrap; gap: 1rem; font-size: 0.8rem; color: var(--gg-text-secondary); }
    .notes { margin: 0.75rem 0 0; font-size: 0.83rem; padding: 0.6rem; background: rgba(16,185,129,0.08); border-radius: 8px; }
    .qr-box { text-align: center; padding: 0.8rem; background: #fff; border-radius: 14px; border: 1px solid rgba(20,83,45,0.12); }
    .qr-svg { max-width: 140px; margin: 0 auto; }
    .qr-code-text { display: block; margin-top: 0.45rem; font-size: 0.65rem; word-break: break-all; color: var(--gg-text-muted); font-weight: 600; }
    @media (max-width: 760px) { .inst-card { grid-template-columns: 1fr; } }
  `]
})
export class InstallationTrackingComponent implements OnInit {
  private readonly api = inject(SolarApiService);
  private readonly sanitizer = inject(DomSanitizer);

  readonly installations = signal<InstallationDto[]>([]);

  readonly milestoneSteps = [
    { label: 'Scheduled', pct: 10 },
    { label: 'Site Prep', pct: 25 },
    { label: 'Mounting', pct: 50 },
    { label: 'Wiring & Inverter', pct: 75 },
    { label: 'Grid Inspection', pct: 90 },
    { label: 'Completed', pct: 100 }
  ];

  ngOnInit(): void {
    this.api.getInstallations().subscribe(list => this.installations.set(list));
  }

  trustSvg(svg: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(svg);
  }
}

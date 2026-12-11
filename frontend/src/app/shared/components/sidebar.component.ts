import { Component, Input, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { UserRole } from '../../core/models/greengrid.models';

interface NavLink {
  label: string;
  route: string;
  icon: string;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <aside class="sidebar glass-card" [class.open]="isOpen">
      <div class="sidebar-section">GreenGrid Workspace</div>
      <nav class="nav-list">
        <a
          *ngFor="let item of navLinks(); trackBy: trackByRoute"
          [routerLink]="item.route"
          routerLinkActive="active"
          class="nav-item">
          <span class="icon">{{ item.icon }}</span>
          <span>{{ item.label }}</span>
        </a>
      </nav>
    </aside>
  `,
  styles: [`
    .sidebar {
      width: 248px;
      flex-shrink: 0;
      padding: 1rem;
      height: fit-content;
      position: sticky;
      top: 76px;
    }
    .sidebar-section {
      font-size: 0.72rem;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      color: var(--gg-text-muted);
      margin-bottom: 0.7rem;
      padding: 0 0.5rem;
    }
    .nav-list { display: flex; flex-direction: column; gap: 0.3rem; }
    .nav-item {
      display: flex;
      align-items: center;
      gap: 0.65rem;
      padding: 0.62rem 0.78rem;
      border-radius: 10px;
      text-decoration: none;
      color: var(--gg-text-secondary);
      font-weight: 600;
      font-size: 0.87rem;
      transition: all 0.15s ease;
    }
    .nav-item:hover {
      background: rgba(16, 185, 129, 0.1);
      color: var(--gg-forest-800);
    }
    .nav-item.active {
      background: linear-gradient(135deg, var(--gg-forest-700), var(--gg-emerald-600));
      color: #ffffff;
      box-shadow: 0 4px 12px rgba(5, 150, 105, 0.22);
    }
    .icon { width: 20px; text-align: center; }
    @media (max-width: 960px) {
      .sidebar {
        display: none;
        position: fixed;
        left: 12px;
        top: 70px;
        z-index: 1400;
        background: rgba(255,255,255,0.97);
        max-height: calc(100vh - 86px);
        overflow-y: auto;
      }
      .sidebar.open { display: block; }
    }
  `]
})
export class SidebarComponent {
  @Input() isOpen = false;
  readonly auth = inject(AuthService);
  readonly navLinks = computed(() => this.linksForRole(this.auth.currentRole()));

  trackByRoute(_index: number, item: NavLink): string {
    return item.route;
  }

  linksForRole(role: UserRole | null): NavLink[] {
    switch (role) {
      case 'Admin':
        return [
          { label: 'Admin Dashboard', route: '/admin/dashboard', icon: '📊' },
          { label: 'Applications', route: '/admin/applications', icon: '📄' },
          { label: 'Allocate Engineers', route: '/admin/allocate', icon: '🧭' },
          { label: 'Customers', route: '/admin/customers', icon: '👥' },
          { label: 'Engineers', route: '/admin/engineers', icon: '🛠' },
          { label: 'Inspections', route: '/admin/inspections', icon: '🔍' },
          { label: 'Rebate Rules', route: '/admin/rebates', icon: '🌿' },
          { label: 'Payments', route: '/admin/payments', icon: '💳' },
          { label: 'Installations', route: '/admin/installations', icon: '⚡' },
          { label: 'Reports & Audit', route: '/admin/reports', icon: '📈' }
        ];
      case 'OfficeStaff':
        return [
          { label: 'Staff Dashboard', route: '/staff/dashboard', icon: '📋' },
          { label: 'Application Review', route: '/staff/review', icon: '📝' },
          { label: 'Schedule Manager', route: '/staff/schedules', icon: '📅' }
        ];
      case 'Engineer':
        return [
          { label: 'Engineer Dashboard', route: '/engineer/dashboard', icon: '⚡' },
          { label: 'Assigned Inspections', route: '/engineer/inspections', icon: '🔍' },
          { label: 'Installation Updates', route: '/engineer/installations', icon: '🔧' }
        ];
      case 'Customer':
      default:
        return [
          { label: 'Dashboard', route: '/customer/dashboard', icon: '☀' },
          { label: 'New Solar Application', route: '/customer/apply', icon: '➕' },
          { label: 'My Applications', route: '/customer/applications', icon: '📄' },
          { label: 'Inspection Tracking', route: '/customer/inspections', icon: '🔍' },
          { label: 'Solar Quotations', route: '/customer/quotations', icon: '💰' },
          { label: 'Make Payment', route: '/customer/pay', icon: '💳' },
          { label: 'Payment History', route: '/customer/payments', icon: '🧾' },
          { label: 'Installation Tracker', route: '/customer/installations', icon: '⚡' },
          { label: 'My Profile', route: '/customer/profile', icon: '👤' }
        ];
    }
  }
}

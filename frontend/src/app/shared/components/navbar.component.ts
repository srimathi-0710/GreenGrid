import { Component, EventEmitter, OnInit, Output, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { SolarApiService } from '../../core/services/solar-api.service';
import { NotificationDto } from '../../core/models/greengrid.models';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  template: `
    <header class="navbar glass-dark">
      <div class="nav-left">
        <button *ngIf="auth.isAuthenticated()" class="menu-btn" (click)="toggleSidebar.emit()" aria-label="Toggle Menu">
          ☰
        </button>
        <a [routerLink]="auth.isAuthenticated() ? auth.getDefaultRouteForRole() : '/login'" class="brand">
          <span class="sun-orb">☀</span>
          <div>
            <span class="brand-name">GreenGrid Solar</span>
            <span class="brand-tag">Rooftop Subsidy &amp; Inspection Tracker</span>
          </div>
        </a>
      </div>

      <div class="nav-right" *ngIf="auth.isAuthenticated(); else guestLinks">
        <div class="notif-wrap">
          <button class="icon-pill" (click)="toggleNotifs()" title="Notifications">
            🔔
            <span class="notif-dot" *ngIf="unreadCount() > 0">{{ unreadCount() }}</span>
          </button>

          <div class="notif-dropdown glass-card" *ngIf="showNotifs()">
            <div class="notif-header">
              <strong>Notifications</strong>
              <button class="btn btn-sm btn-outline" (click)="loadNotifications()">Refresh</button>
            </div>
            <div *ngIf="notifications().length === 0" class="notif-empty">No notifications yet.</div>
            <div *ngFor="let n of recentNotifications()" class="notif-item" [class.unread]="!n.isRead" (click)="markRead(n)">
              <strong>{{ n.title }}</strong>
              <p>{{ n.message }}</p>
            </div>
          </div>
        </div>

        <div class="user-pill">
          <span class="role-chip">{{ auth.currentRole() }}</span>
          <span class="user-name">{{ auth.currentUserName() }}</span>
        </div>

        <button class="btn btn-solar btn-sm" (click)="auth.logout()">Sign Out</button>
      </div>

      <ng-template #guestLinks>
        <div class="nav-right">
          <a routerLink="/login" class="btn btn-outline btn-sm">Sign In</a>
          <a routerLink="/register" class="btn btn-solar btn-sm">Register</a>
        </div>
      </ng-template>
    </header>
  `,
  styles: [`
    .navbar {
      position: sticky;
      top: 0;
      z-index: 1200;
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0.72rem 1.4rem;
      border-radius: 0;
      border-left: none;
      border-right: none;
      border-top: none;
    }
    .nav-left { display: flex; align-items: center; gap: 0.85rem; }
    .menu-btn {
      background: rgba(255,255,255,0.12);
      border: 1px solid rgba(255,255,255,0.2);
      color: #fff;
      border-radius: 8px;
      padding: 0.35rem 0.6rem;
      cursor: pointer;
      font-size: 1rem;
    }
    .brand { display: flex; align-items: center; gap: 0.65rem; text-decoration: none; color: #fff; }
    .sun-orb {
      width: 36px;
      height: 36px;
      border-radius: 10px;
      display: grid;
      place-items: center;
      background: linear-gradient(135deg, #facc15, #10b981);
      color: #041d14;
      font-size: 1.15rem;
      font-weight: 800;
    }
    .brand-name { display: block; font-weight: 800; font-size: 1.02rem; line-height: 1.1; }
    .brand-tag { display: block; font-size: 0.7rem; color: rgba(255,255,255,0.7); }
    .nav-right { display: flex; align-items: center; gap: 0.75rem; }
    .user-pill {
      display: flex;
      align-items: center;
      gap: 0.45rem;
      background: rgba(255,255,255,0.1);
      padding: 0.32rem 0.75rem;
      border-radius: 999px;
      font-size: 0.82rem;
    }
    .role-chip {
      background: rgba(250, 204, 21, 0.2);
      color: #fde047;
      padding: 0.14rem 0.5rem;
      border-radius: 999px;
      font-weight: 700;
      font-size: 0.72rem;
    }
    .notif-wrap { position: relative; }
    .icon-pill {
      position: relative;
      background: rgba(255,255,255,0.12);
      border: 1px solid rgba(255,255,255,0.2);
      color: #fff;
      border-radius: 10px;
      padding: 0.4rem 0.65rem;
      cursor: pointer;
    }
    .notif-dot {
      position: absolute;
      top: -6px;
      right: -6px;
      background: #facc15;
      color: #041d14;
      border-radius: 999px;
      font-size: 0.68rem;
      font-weight: 800;
      padding: 0.08rem 0.38rem;
    }
    .notif-dropdown {
      position: absolute;
      right: 0;
      top: 46px;
      width: 320px;
      color: var(--gg-text-primary);
      background: rgba(255,255,255,0.97);
      z-index: 1500;
      padding: 0.85rem;
    }
    .notif-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.6rem; }
    .notif-item {
      padding: 0.55rem;
      border-radius: 8px;
      cursor: pointer;
      border-bottom: 1px solid rgba(0,0,0,0.06);
    }
    .notif-item.unread { background: rgba(16, 185, 129, 0.09); }
    .notif-item strong { display: block; font-size: 0.8rem; }
    .notif-item p { margin: 0.15rem 0 0; font-size: 0.75rem; color: var(--gg-text-secondary); }
    .notif-empty { font-size: 0.82rem; color: var(--gg-text-muted); padding: 0.5rem 0; }
    @media (max-width: 720px) {
      .user-name, .brand-tag { display: none; }
    }
  `]
})
export class NavbarComponent implements OnInit {
  @Output() toggleSidebar = new EventEmitter<void>();
  readonly auth = inject(AuthService);
  private readonly api = inject(SolarApiService);

  readonly notifications = signal<NotificationDto[]>([]);
  readonly recentNotifications = computed(() => this.notifications().slice(0, 6));
  readonly unreadCount = computed(() => this.notifications().filter(n => !n.isRead).length);
  readonly showNotifs = signal(false);

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.loadNotifications();
    }
  }

  toggleNotifs(): void {
    const next = !this.showNotifs();
    this.showNotifs.set(next);
    if (next) this.loadNotifications();
  }

  loadNotifications(): void {
    if (!this.auth.isAuthenticated()) return;
    this.api.getNotifications().subscribe({
      next: items => this.notifications.set(items),
      error: () => {}
    });
  }

  markRead(n: NotificationDto): void {
    if (n.isRead) return;
    this.api.markNotificationRead(n.id).subscribe(() => {
      this.notifications.update(list => list.map(x => x.id === n.id ? { ...x, isRead: true } : x));
    });
  }
}

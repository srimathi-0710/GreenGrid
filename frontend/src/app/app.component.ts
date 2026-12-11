import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './core/services/auth.service';
import { NavbarComponent } from './shared/components/navbar.component';
import { SidebarComponent } from './shared/components/sidebar.component';
import { FooterComponent } from './shared/components/footer.component';
import { LoadingComponent } from './shared/components/loading.component';
import { NotificationComponent } from './shared/components/notification.component';
import { ConfirmDialogComponent } from './shared/components/confirm-dialog.component';
import { ChatAssistantComponent } from './shared/components/chat-assistant.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    RouterOutlet,
    NavbarComponent,
    SidebarComponent,
    FooterComponent,
    LoadingComponent,
    NotificationComponent,
    ConfirmDialogComponent,
    ChatAssistantComponent
  ],
  template: `
    <app-loading />
    <app-notification />
    <app-confirm-dialog />
    <app-navbar (toggleSidebar)="sidebarOpen.set(!sidebarOpen())" />

    <div class="app-layout" [class.no-sidebar]="!auth.isAuthenticated()">
      <app-sidebar *ngIf="auth.isAuthenticated()" [isOpen]="sidebarOpen()" />
      <main class="main-content">
        <router-outlet />
        <app-footer />
      </main>
    </div>

    <app-chat-assistant />
  `,
  styles: [`
    .app-layout {
      max-width: 1420px;
      margin: 0 auto;
      padding: 1.25rem;
      display: flex;
      gap: 1.35rem;
      align-items: flex-start;
      min-height: calc(100vh - 64px);
    }
    .app-layout.no-sidebar {
      display: block;
    }
    .main-content {
      flex: 1;
      min-width: 0;
    }
  `]
})
export class AppComponent {
  readonly auth = inject(AuthService);
  readonly sidebarOpen = signal(false);
}

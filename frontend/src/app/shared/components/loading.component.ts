import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LoadingService } from '../../core/services/ui-state.service';

@Component({
  selector: 'app-loading',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="top-progress" *ngIf="loading.isLoading()" aria-hidden="true">
      <div class="top-progress-bar"></div>
    </div>
  `,
  styles: [`
    .top-progress {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      height: 3px;
      z-index: 2500;
      overflow: hidden;
      pointer-events: none;
    }
    .top-progress-bar {
      width: 40%;
      height: 100%;
      background: linear-gradient(90deg, #10b981, #facc15);
      animation: slideBar 1s ease-in-out infinite;
    }
    @keyframes slideBar {
      0% { transform: translateX(-100%); }
      100% { transform: translateX(350%); }
    }
  `]
})
export class LoadingComponent {
  readonly loading = inject(LoadingService);
}

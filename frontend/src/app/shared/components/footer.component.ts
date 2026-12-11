import { Component } from '@angular/core';

@Component({
  selector: 'app-footer',
  standalone: true,
  template: `
    <footer class="gg-footer">
      <span>&copy; 2026 GreenGrid Solar Management System</span>
      <span>Clean Rooftop Energy &bull; 18% South-Roof Green Rebate Program</span>
    </footer>
  `,
  styles: [`
    .gg-footer {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 0.5rem;
      padding: 1rem 1.5rem;
      font-size: 0.78rem;
      color: var(--gg-text-muted);
      border-top: 1px solid rgba(20, 83, 45, 0.08);
      margin-top: 2rem;
    }
  `]
})
export class FooterComponent {}

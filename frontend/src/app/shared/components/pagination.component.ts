import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-pagination',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="pagination-bar" *ngIf="totalPages > 1 || totalCount > 0">
      <span class="meta">Page {{ page }} of {{ totalPages || 1 }} ({{ totalCount }} total)</span>
      <div class="actions">
        <button class="btn btn-outline btn-sm" [disabled]="page <= 1" (click)="pageChange.emit(page - 1)">Previous</button>
        <button class="btn btn-outline btn-sm" [disabled]="page >= totalPages" (click)="pageChange.emit(page + 1)">Next</button>
      </div>
    </div>
  `,
  styles: [`
    .pagination-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-top: 1rem;
      padding-top: 0.75rem;
      border-top: 1px solid rgba(20, 83, 45, 0.1);
      font-size: 0.84rem;
      color: var(--gg-text-secondary);
    }
    .actions { display: flex; gap: 0.5rem; }
  `]
})
export class PaginationComponent {
  @Input() page = 1;
  @Input() totalPages = 1;
  @Input() totalCount = 0;
  @Output() pageChange = new EventEmitter<number>();
}

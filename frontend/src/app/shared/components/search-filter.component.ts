import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-search-filter',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="filter-bar">
      <input
        type="search"
        class="form-control search-input"
        [placeholder]="placeholder"
        [(ngModel)]="searchTerm"
        (ngModelChange)="onSearchInput()" />

      <select
        *ngIf="statusOptions.length > 0"
        class="form-control status-select"
        [(ngModel)]="selectedStatus"
        (ngModelChange)="emitFilter()">
        <option value="">All Statuses</option>
        <option *ngFor="let opt of statusOptions" [value]="opt">{{ opt }}</option>
      </select>

      <button class="btn btn-outline btn-sm" *ngIf="searchTerm || selectedStatus" (click)="reset()">Clear</button>
    </div>
  `,
  styles: [`
    .filter-bar {
      display: flex;
      flex-wrap: wrap;
      gap: 0.65rem;
      align-items: center;
      margin-bottom: 1rem;
    }
    .search-input { flex: 1 1 240px; }
    .status-select { flex: 0 1 210px; }
  `]
})
export class SearchFilterComponent {
  @Input() placeholder = 'Search applications, city, customer...';
  @Input() statusOptions: string[] = [];
  @Output() filterChange = new EventEmitter<{ search: string; status: string }>();

  searchTerm = '';
  selectedStatus = '';
  private timer: ReturnType<typeof setTimeout> | null = null;

  onSearchInput(): void {
    if (this.timer) clearTimeout(this.timer);
    this.timer = setTimeout(() => this.emitFilter(), 280);
  }

  emitFilter(): void {
    this.filterChange.emit({ search: this.searchTerm.trim(), status: this.selectedStatus });
  }

  reset(): void {
    this.searchTerm = '';
    this.selectedStatus = '';
    this.emitFilter();
  }
}

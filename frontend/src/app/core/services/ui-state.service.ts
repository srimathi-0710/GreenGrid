import { Injectable, signal } from '@angular/core';

export interface ToastMessage {
  id: number;
  title: string;
  message: string;
  kind: 'success' | 'error' | 'info' | 'warning';
}

export interface ConfirmDialogOptions {
  title: string;
  message: string;
  confirmText?: string;
  cancelText?: string;
  danger?: boolean;
}

@Injectable({ providedIn: 'root' })
export class UiNotificationService {
  private nextId = 1;
  readonly toasts = signal<ToastMessage[]>([]);

  show(message: string, kind: ToastMessage['kind'] = 'info', title?: string): void {
    const id = this.nextId++;
    const resolvedTitle = title ?? (kind === 'success' ? 'Success' : kind === 'error' ? 'Error' : kind === 'warning' ? 'Notice' : 'Info');
    this.toasts.update(list => [...list, { id, title: resolvedTitle, message, kind }]);
    setTimeout(() => this.dismiss(id), 4800);
  }

  success(message: string, title = 'Success'): void {
    this.show(message, 'success', title);
  }

  error(message: string, title = 'Action Failed'): void {
    this.show(message, 'error', title);
  }

  dismiss(id: number): void {
    this.toasts.update(list => list.filter(t => t.id !== id));
  }
}

@Injectable({ providedIn: 'root' })
export class LoadingService {
  private activeRequests = 0;
  private showTimer: ReturnType<typeof setTimeout> | null = null;
  readonly isLoading = signal(false);

  begin(): void {
    this.activeRequests++;
    if (this.activeRequests === 1 && !this.showTimer) {
      this.showTimer = setTimeout(() => {
        this.showTimer = null;
        if (this.activeRequests > 0) {
          this.isLoading.set(true);
        }
      }, 250);
    }
  }

  end(): void {
    this.activeRequests = Math.max(0, this.activeRequests - 1);
    if (this.activeRequests === 0) {
      if (this.showTimer) {
        clearTimeout(this.showTimer);
        this.showTimer = null;
      }
      this.isLoading.set(false);
    }
  }
}

@Injectable({ providedIn: 'root' })
export class ConfirmDialogService {
  readonly state = signal<(ConfirmDialogOptions & { resolve: (confirmed: boolean) => void }) | null>(null);

  confirm(options: ConfirmDialogOptions): Promise<boolean> {
    return new Promise<boolean>(resolve => {
      this.state.set({
        confirmText: 'Confirm',
        cancelText: 'Cancel',
        danger: false,
        ...options,
        resolve
      });
    });
  }

  respond(confirmed: boolean): void {
    const current = this.state();
    if (current) {
      current.resolve(confirmed);
      this.state.set(null);
    }
  }
}

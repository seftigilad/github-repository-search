import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: number;
  message: string;
  kind: 'success' | 'danger' | 'info';
}

/** How long a toast stays on screen. */
const TOAST_DURATION_MS = 4000;

/**
 * Small app-wide notifications (e.g. "Bookmark added", or an error from a button click that
 * has no natural place on the page). Rendered by ToastContainerComponent.
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  private readonly items = signal<Toast[]>([]);

  readonly toasts = this.items.asReadonly();

  show(message: string, kind: Toast['kind'] = 'info'): void {
    const toast: Toast = { id: this.nextId++, message, kind };
    this.items.update((list) => [...list, toast]);
    setTimeout(() => this.dismiss(toast.id), TOAST_DURATION_MS);
  }

  success(message: string): void {
    this.show(message, 'success');
  }

  error(message: string): void {
    this.show(message, 'danger');
  }

  dismiss(id: number): void {
    this.items.update((list) => list.filter((t) => t.id !== id));
  }
}

import { Component, inject } from '@angular/core';
import { ToastService } from '../../core/services/toast.service';

/** Shows the ToastService's messages in the bottom-right corner (Bootstrap toast styling). */
@Component({
  selector: 'app-toast-container',
  template: `
    <div class="toast-container position-fixed bottom-0 end-0 p-3" aria-live="polite">
      @for (toast of toasts.toasts(); track toast.id) {
        <div class="toast show align-items-center border-0 text-bg-{{ toast.kind }}" role="status">
          <div class="d-flex">
            <div class="toast-body">{{ toast.message }}</div>
            <button
              type="button"
              class="btn-close btn-close-white me-2 m-auto"
              aria-label="Close"
              (click)="toasts.dismiss(toast.id)"
            ></button>
          </div>
        </div>
      }
    </div>
  `,
})
export class ToastContainerComponent {
  protected readonly toasts = inject(ToastService);
}

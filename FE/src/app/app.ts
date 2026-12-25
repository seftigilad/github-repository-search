import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import { NavbarComponent } from './layout/navbar/navbar.component';
import { ToastContainerComponent } from './shared/toast/toast-container.component';

/** Root component: the navbar (only when logged in), the routed page and the toasts. */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, NavbarComponent, ToastContainerComponent],
  template: `
    @if (auth.isLoggedIn()) {
      <app-navbar />
    }
    <main class="container py-4">
      <router-outlet />
    </main>
    <app-toast-container />
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
}

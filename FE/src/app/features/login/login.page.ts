import { Component, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { toUserMessage } from '../../core/errors/api-error';

/** Same limit the backend enforces. */
const MAX_USER_NAME_LENGTH = 50;

/**
 * Login screen. The demo backend has no passwords: any user name gets a JWT.
 */
@Component({
  selector: 'app-login-page',
  imports: [FormsModule],
  templateUrl: './login.page.html',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  /** Page to return to after logging in (?returnUrl=..., set by the guard or interceptor). */
  readonly returnUrl = input<string>();

  protected readonly maxLength = MAX_USER_NAME_LENGTH;
  protected readonly userName = signal('');
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);
  /** E.g. "Your session has expired", set when the user was logged out automatically. */
  protected readonly notice = this.auth.loginNotice;

  protected submit(): void {
    const name = this.userName().trim();
    if (!name || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.error.set(null);

    this.auth.login(name).subscribe({
      next: () => void this.router.navigateByUrl(this.safeReturnUrl()),
      error: (err: unknown) => {
        this.error.set(toUserMessage(err));
        this.submitting.set(false);
      },
    });
  }

  /** Only follow in-app paths, never an absolute URL from the query string. */
  private safeReturnUrl(): string {
    const url = this.returnUrl();
    return url && url.startsWith('/') && !url.startsWith('//') ? url : '/search';
  }
}

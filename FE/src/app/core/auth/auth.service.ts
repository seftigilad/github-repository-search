import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, map, Observable, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CurrentUser, LoginResponse } from '../models/api.models';

/** What is kept in localStorage between visits. */
interface StoredSession {
  token: string;
  userName: string;
  expiresAt: string;
}

const STORAGE_KEY = 'github-search.session';

/**
 * Owns the user's login state.
 *
 * The JWT and user name live in signals (so templates and guards react to them) and are
 * mirrored to localStorage so a page refresh keeps the user logged in.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly baseUrl = `${environment.apiBaseUrl}/auth`;

  private readonly session = signal<StoredSession | null>(readStoredSession());

  /** Message for the login page, e.g. after the session expired. Cleared on the next login. */
  private readonly notice = signal<string | null>(null);

  /** The JWT to send in the Authorization header, or null when logged out. */
  readonly token = computed(() => this.session()?.token ?? null);
  readonly userName = computed(() => this.session()?.userName ?? null);
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly loginNotice = this.notice.asReadonly();

  /** Logs in with a user name (the demo backend has no passwords) and stores the token. */
  login(userName: string): Observable<void> {
    return this.http.post<LoginResponse>(`${this.baseUrl}/login`, { userName }).pipe(
      tap((response) => {
        this.notice.set(null);
        this.setSession({
          token: response.token,
          userName: response.userName,
          expiresAt: response.expiresAt,
        });
      }),
      map(() => undefined),
    );
  }

  /**
   * Ends the session on the server, then locally. The local state is cleared even if the
   * server call fails (e.g. the backend was restarted), so the user is never stuck.
   */
  logout(): void {
    if (!this.isLoggedIn()) {
      return;
    }

    this.http
      .post<void>(`${this.baseUrl}/logout`, null)
      .pipe(
        catchError(() => of(undefined)),
        finalize(() => {
          this.clearSession();
          void this.router.navigate(['/login']);
        }),
      )
      .subscribe();
  }

  /**
   * Checks a token restored from localStorage against the server (GET /api/auth/me).
   * Called once at startup. A 401 is handled by the interceptor, which logs the user out.
   */
  verifyStoredSession(): Observable<void> {
    if (!this.isLoggedIn()) {
      return of(undefined);
    }

    return this.http.get<CurrentUser>(`${this.baseUrl}/me`).pipe(
      map(() => undefined),
      // Never block app startup: on any error just continue (401 already cleared the session).
      catchError(() => of(undefined)),
    );
  }

  /**
   * Forgets the token locally without calling the server. Used by the interceptor on 401.
   * @param notice Optional message to show on the login page.
   */
  clearSession(notice?: string): void {
    this.session.set(null);
    localStorage.removeItem(STORAGE_KEY);
    if (notice) {
      this.notice.set(notice);
    }
  }

  private setSession(session: StoredSession): void {
    this.session.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }
}

/** Reads the saved session, ignoring it if it is malformed or the token has expired. */
function readStoredSession(): StoredSession | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) {
      return null;
    }

    const session = JSON.parse(raw) as Partial<StoredSession>;
    const isValid =
      typeof session.token === 'string' &&
      typeof session.userName === 'string' &&
      typeof session.expiresAt === 'string' &&
      new Date(session.expiresAt).getTime() > Date.now();

    if (!isValid) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
    return session as StoredSession;
  } catch {
    // Corrupt JSON or storage not available.
    return null;
  }
}

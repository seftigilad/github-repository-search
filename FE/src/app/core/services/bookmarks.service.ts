import { HttpClient } from '@angular/common/http';
import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { finalize, map, Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { toUserMessage } from '../errors/api-error';
import { Bookmark } from '../models/api.models';
import { GitHubRepository } from '../models/github-repository.model';
import { ToastService } from './toast.service';

/**
 * The user's bookmarks, stored in their session on the server.
 *
 * Keeps a local copy in signals so both screens stay in sync: the Search screen uses
 * `isBookmarked()` to show each card's state, the Bookmarks screen renders `bookmarks()`.
 */
@Injectable({ providedIn: 'root' })
export class BookmarksService {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly url = `${environment.apiBaseUrl}/bookmarks`;

  private readonly items = signal<Bookmark[]>([]);
  /** Ids with an add/remove request in flight, so their buttons can show a spinner. */
  private readonly pending = signal<ReadonlySet<number>>(new Set());

  /** Bookmarks, newest first (the order the server returns). */
  readonly bookmarks = this.items.asReadonly();
  readonly count = computed(() => this.items().length);
  readonly loading = signal(false);
  readonly loadError = signal<string | null>(null);

  /** Fast lookup of bookmarked repository ids. */
  private readonly ids = computed(() => new Set(this.items().map((b) => b.id)));

  constructor() {
    // Load the bookmarks whenever someone logs in (or a saved login is restored),
    // and drop them on logout.
    effect(() => {
      const token = this.auth.token();
      untracked(() => {
        if (token) {
          this.load().subscribe({ error: () => {} }); // errors are kept in loadError
        } else {
          this.items.set([]);
          this.loadError.set(null);
        }
      });
    });
  }

  isBookmarked(repositoryId: number): boolean {
    return this.ids().has(repositoryId);
  }

  isPending(repositoryId: number): boolean {
    return this.pending().has(repositoryId);
  }

  /** Reloads all bookmarks from the server. */
  load(): Observable<void> {
    this.loading.set(true);
    this.loadError.set(null);

    return this.http.get<Bookmark[]>(this.url).pipe(
      tap({
        next: (bookmarks) => this.items.set(bookmarks),
        error: (error: unknown) => this.loadError.set(toUserMessage(error)),
      }),
      map(() => undefined),
      finalize(() => this.loading.set(false)),
    );
  }

  /** Bookmarks the repository if it is not bookmarked yet, otherwise removes it. */
  toggle(repository: GitHubRepository): void {
    if (this.isBookmarked(repository.id)) {
      this.remove(repository.id, repository.full_name);
    } else {
      this.add(repository);
    }
  }

  /** Sends the entire GitHub repository object, unchanged, to be stored in the session. */
  add(repository: GitHubRepository): void {
    if (this.isPending(repository.id)) {
      return;
    }

    this.setPending(repository.id, true);
    this.http
      .post<Bookmark>(this.url, repository)
      .pipe(finalize(() => this.setPending(repository.id, false)))
      .subscribe({
        next: (bookmark) => {
          // The server answers 200 if it was already bookmarked; avoid a duplicate entry.
          this.items.update((list) => [bookmark, ...list.filter((b) => b.id !== bookmark.id)]);
          this.toast.success(`Bookmarked ${repository.full_name}`);
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  remove(repositoryId: number, displayName?: string): void {
    if (this.isPending(repositoryId)) {
      return;
    }

    this.setPending(repositoryId, true);
    this.http
      .delete<void>(`${this.url}/${repositoryId}`)
      .pipe(finalize(() => this.setPending(repositoryId, false)))
      .subscribe({
        next: () => {
          this.removeLocally(repositoryId);
          this.toast.success(`Removed ${displayName ?? 'bookmark'}`);
        },
        error: (error: unknown) => {
          // 404: it is already gone on the server (e.g. removed in another tab), so the
          // goal is reached; just sync the local list.
          if ((error as { status?: number }).status === 404) {
            this.removeLocally(repositoryId);
          } else {
            this.showError(error);
          }
        },
      });
  }

  private removeLocally(repositoryId: number): void {
    this.items.update((list) => list.filter((b) => b.id !== repositoryId));
  }

  private setPending(repositoryId: number, isPending: boolean): void {
    this.pending.update((current) => {
      const next = new Set(current);
      if (isPending) {
        next.add(repositoryId);
      } else {
        next.delete(repositoryId);
      }
      return next;
    });
  }

  private showError(error: unknown): void {
    // 401 is handled globally by the interceptor (redirect to login); no extra toast.
    if ((error as { status?: number }).status !== 401) {
      this.toast.error(toUserMessage(error));
    }
  }
}

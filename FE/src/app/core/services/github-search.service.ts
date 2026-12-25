import { HttpClient, HttpParams } from '@angular/common/http';
import { effect, inject, Injectable } from '@angular/core';
import { Observable, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../auth/auth.service';
import { RepositorySearchResult } from '../models/api.models';

/** GitHub only lets you page through the first 1000 results of any search. */
export const GITHUB_MAX_RESULTS = 1000;

/**
 * Searches GitHub repositories through our backend (the backend calls GitHub, not the browser).
 */
@Injectable({ providedIn: 'root' })
export class GitHubSearchService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiBaseUrl}/repositories/search`;

  /**
   * The last result, so going to Bookmarks and back does not spend another request of
   * GitHub's small rate limit (about 10 searches a minute without a token).
   */
  private lastResult: { key: string; result: RepositorySearchResult } | null = null;

  constructor() {
    // A cached result belongs to one login: forget it when the user logs in or out.
    const auth = inject(AuthService);
    effect(() => {
      auth.token();
      this.clearCache();
    });
  }

  search(query: string, page = 1, perPage = 30): Observable<RepositorySearchResult> {
    const key = `${query}|${page}|${perPage}`;
    if (this.lastResult?.key === key) {
      return of(this.lastResult.result);
    }

    const params = new HttpParams().set('q', query).set('page', page).set('perPage', perPage);

    return this.http
      .get<RepositorySearchResult>(this.url, { params })
      .pipe(tap((result) => (this.lastResult = { key, result })));
  }

  /** Forgets the cached result (e.g. on logout). */
  clearCache(): void {
    this.lastResult = null;
  }
}

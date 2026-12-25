import { DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, map, of, startWith, switchMap } from 'rxjs';
import { toUserMessage } from '../../core/errors/api-error';
import { RepositorySearchResult } from '../../core/models/api.models';
import { BookmarksService } from '../../core/services/bookmarks.service';
import { GITHUB_MAX_RESULTS, GitHubSearchService } from '../../core/services/github-search.service';
import { RepoCardComponent } from '../../shared/repo-card/repo-card.component';

/** Page sizes offered to the user (GitHub allows up to 100). */
const PAGE_SIZES = [12, 30, 60, 100] as const;
const DEFAULT_PAGE_SIZE = 30;

/** What the page is showing. */
type SearchState =
  | { status: 'idle' }
  | { status: 'loading' }
  | { status: 'success'; result: RepositorySearchResult }
  | { status: 'error'; message: string };

/** The parameters of one search request. */
interface SearchRequest {
  q: string;
  page: number;
  perPage: number;
  /** Changes when the user searches again with the same parameters (e.g. retry after an error). */
  attempt: number;
}

/**
 * Search screen: a search box and a gallery of results with paging.
 *
 * The search keyword, page and page size live in the URL (?q=angular&page=2&perPage=30), so a
 * refresh, the back button or a shared link show the same results. The page reacts to those
 * query parameters, which the router passes in as inputs.
 */
@Component({
  selector: 'app-search-page',
  imports: [FormsModule, DecimalPipe, RepoCardComponent],
  templateUrl: './search.page.html',
})
export class SearchPage {
  private readonly router = inject(Router);
  private readonly searchService = inject(GitHubSearchService);
  protected readonly bookmarks = inject(BookmarksService);

  // Query parameters, bound by the router (withComponentInputBinding).
  readonly q = input<string>();
  readonly page = input<string>();
  readonly perPage = input<string>();

  protected readonly pageSizes = PAGE_SIZES;

  /** The text in the search box (may differ from the current search until submitted). */
  protected readonly searchText = signal('');
  /** The page size picked in the dropdown. */
  protected readonly selectedPageSize = signal<number>(DEFAULT_PAGE_SIZE);

  private readonly attempt = signal(0);

  /** The request described by the URL, or null when there is nothing to search. */
  private readonly request = computed<SearchRequest | null>(() => {
    const q = this.q()?.trim();
    if (!q) {
      return null;
    }
    return {
      q,
      page: toPositiveInt(this.page(), 1),
      perPage: toPageSize(this.perPage()),
      attempt: this.attempt(),
    };
  });

  /** Runs a search whenever the request changes; a newer search cancels an older one. */
  protected readonly state = signal<SearchState>({ status: 'idle' });

  /** Number of pages the user can reach (GitHub serves only the first 1000 results). */
  protected readonly totalPages = computed(() => {
    const state = this.state();
    if (state.status !== 'success') {
      return 0;
    }
    const { totalCount, perPage } = state.result;
    const reachable = Math.min(totalCount, GITHUB_MAX_RESULTS);
    return Math.ceil(reachable / perPage);
  });

  constructor() {
    // Keep the search box and page-size dropdown in step with the URL.
    effect(() => {
      this.searchText.set(this.q() ?? '');
      this.selectedPageSize.set(toPageSize(this.perPage()));
    });

    toObservable(this.request)
      .pipe(
        switchMap((request) => {
          if (!request) {
            return of<SearchState>({ status: 'idle' });
          }
          return this.searchService.search(request.q, request.page, request.perPage).pipe(
            map((result): SearchState => ({ status: 'success', result })),
            catchError((error: unknown) =>
              of<SearchState>({ status: 'error', message: toUserMessage(error) }),
            ),
            startWith<SearchState>({ status: 'loading' }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((state) => this.state.set(state));
  }

  /** Runs on the Search button and on Enter (both submit the form). */
  protected submit(): void {
    const q = this.searchText().trim();
    if (!q) {
      return;
    }

    const perPage = this.selectedPageSize();
    const current = this.request();
    if (current && current.q === q && current.page === 1 && current.perPage === perPage) {
      // Same URL: navigating would change nothing, so trigger the search directly.
      this.attempt.update((n) => n + 1);
      return;
    }
    this.navigate({ q, page: 1, perPage });
  }

  protected goToPage(page: number): void {
    const current = this.request();
    if (!current || page < 1 || page > this.totalPages()) {
      return;
    }
    this.navigate({ q: current.q, page, perPage: current.perPage });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  /** Changing the page size re-runs the current search from page 1. */
  protected changePageSize(perPage: number): void {
    this.selectedPageSize.set(perPage);
    const current = this.request();
    if (current) {
      this.navigate({ q: current.q, page: 1, perPage });
    }
  }

  protected retry(): void {
    this.attempt.update((n) => n + 1);
  }

  private navigate(params: { q: string; page: number; perPage: number }): void {
    void this.router.navigate([], { queryParams: params });
  }
}

/** Parses a query parameter as a whole number >= 1, or returns the fallback. */
function toPositiveInt(value: string | undefined, fallback: number): number {
  const n = Number(value);
  return Number.isInteger(n) && n >= 1 ? n : fallback;
}

/** Parses the perPage query parameter; unknown values fall back to the default. */
function toPageSize(value: string | undefined): number {
  const n = Number(value);
  return (PAGE_SIZES as readonly number[]).includes(n) ? n : DEFAULT_PAGE_SIZE;
}

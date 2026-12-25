import { GitHubRepository } from './github-repository.model';

/**
 * Models for the backend's own responses. Unlike GitHub's objects, these use camelCase.
 */

/** POST /api/auth/login request body. */
export interface LoginRequest {
  userName: string;
}

/** POST /api/auth/login response. */
export interface LoginResponse {
  token: string;
  /** ISO-8601 date-time when the token stops working. */
  expiresAt: string;
  userName: string;
}

/** GET /api/auth/me response. */
export interface CurrentUser {
  userName: string;
  bookmarkCount: number;
}

/** GET /api/repositories/search response: one page of results. */
export interface RepositorySearchResult {
  totalCount: number;
  incompleteResults: boolean;
  page: number;
  perPage: number;
  items: GitHubRepository[];
}

/** One entry of GET /api/bookmarks (also the body returned by POST /api/bookmarks). */
export interface Bookmark {
  /** The GitHub repository id; also the bookmark's key. */
  id: number;
  /** ISO-8601 date-time when the repository was bookmarked. */
  bookmarkedAt: string;
  repository: GitHubRepository;
}

/**
 * The error body the backend sends (RFC 7807 ProblemDetails).
 * Validation errors (400) also carry `errors`: field name -> messages.
 */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  errors?: Record<string, string[]>;
}

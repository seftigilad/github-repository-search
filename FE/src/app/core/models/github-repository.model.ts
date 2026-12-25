/**
 * Models for data that comes straight from GitHub.
 *
 * The backend passes GitHub's repository objects through unchanged, so these fields keep
 * GitHub's snake_case names. Only the fields the UI uses are typed; the index signature keeps
 * every other field, because a bookmark must send back the *entire* object.
 */

/** The owner (user or organization) of a repository. */
export interface GitHubOwner {
  login: string;
  avatar_url: string;
  html_url: string;
  [key: string]: unknown;
}

/** A repository as returned by https://api.github.com/search/repositories. */
export interface GitHubRepository {
  id: number;
  name: string;
  full_name: string;
  html_url: string;
  description: string | null;
  stargazers_count: number;
  forks_count: number;
  language: string | null;
  owner: GitHubOwner;
  [key: string]: unknown;
}

# GitHub Repository Search – Frontend

Angular client for the GitHub repository search app. Users log in, search GitHub
repositories, see the results as a gallery, and bookmark repositories. The search and the
bookmarks go through the [.NET backend](../BE/README.md), which keeps bookmarks in the user's
server-side session.

**Tech:** Angular 22 (standalone components, signals, new control flow, zoneless),
Bootstrap 5 and Bootstrap Icons, Vitest for unit tests.

## Requirements

- Node.js 22.22+, 24.15+ or 26+, and npm
- The backend running on http://localhost:5019 (see [BE/README.md](../BE/README.md))

## Run

```bash
cd FE
npm install
npm start
```

Open http://localhost:4200 and log in with any user name.

The dev server forwards every `/api` request to `http://localhost:5019`
([proxy.conf.json](proxy.conf.json)), so the backend must be running first.

## Other commands

| Command | What it does |
|---|---|
| `npm run build` | Production build into `dist/github-search/browser`. |
| `npm test` | Runs the unit tests (Vitest). Add `-- --watch=false` for a single run. |

## Features

- **Login**: one user name field. The JWT from `POST /api/auth/login` is kept in
  `localStorage`, so a refresh keeps you logged in. At startup the saved token is checked
  with `GET /api/auth/me`.
- **Search**: search with the button or the Enter key. Results show as cards with the
  repository name, the owner's avatar and a bookmark button that toggles. Loading, empty and
  error states, paging, and a page-size picker. The keyword and page are kept in the URL
  (`/search?q=angular&page=2&perPage=30`), so refresh and the back button work.
- **Bookmarks**: all bookmarked repositories, newest first, each with a remove button.
- **Navbar**: Search, Bookmarks (with a count badge), the user name and Logout.

### Error handling

The backend returns errors as ProblemDetails JSON; the client shows their `detail` text.

| Status | What the client does |
|---|---|
| 401 | The token expired or the session is gone (sessions live in memory, so restarting the backend logs everyone out). The client logs out and opens the login page, then returns you to where you were. |
| 429 | GitHub's rate limit (about 10 searches a minute without a GitHub token). Shows "try again in a minute". |
| 0 | The backend is not reachable. Shows a message to check that it is running. |

## How it works

```
src/app/
├── app.ts / app.config.ts / app.routes.ts   Root component, providers, lazy routes
├── core/
│   ├── auth/
│   │   ├── auth.service.ts        Token and user name in signals + localStorage; login/logout
│   │   ├── auth.interceptor.ts    Adds "Authorization: Bearer <token>"; handles 401 globally
│   │   └── auth.guards.ts         authGuard (Search, Bookmarks) and guestGuard (Login)
│   ├── services/
│   │   ├── github-search.service.ts  GET /api/repositories/search (caches the last page)
│   │   ├── bookmarks.service.ts      Bookmarks list + bookmarked-id set, add/remove/toggle
│   │   └── toast.service.ts          Small notifications
│   ├── models/                    Types for the API (camelCase) and GitHub objects (snake_case)
│   └── errors/api-error.ts        Turns an HTTP error into a message for the user
├── features/
│   ├── login/                     Login screen
│   ├── search/                    Search screen (search box, gallery, paging)
│   └── bookmarks/                 Bookmarks screen
├── layout/navbar/                 Top navigation bar
└── shared/
    ├── repo-card/                 One gallery card (name, avatar, bookmark button)
    └── toast/                     Renders the toasts
```

- **Signals for state.** `AuthService` and `BookmarksService` keep their state in signals,
  so the navbar badge, the cards' bookmark state and the Bookmarks screen stay in sync.
- **Bookmarked state on the Search screen.** `BookmarksService` loads `GET /api/bookmarks`
  whenever a user logs in and keeps a set of bookmarked repository ids. Each card checks it.
- **The whole repository is bookmarked.** GitHub's repository objects are passed through
  unchanged, so `POST /api/bookmarks` sends the entire search item, as the spec asks. The
  `GitHubRepository` type keeps GitHub's snake_case field names (`full_name`,
  `owner.avatar_url`).
- **API address.** The client calls `environment.apiBaseUrl` (`/api`). In development the
  proxy forwards it to the backend. For a deployment where the API lives on another origin,
  set an absolute URL in `src/environments/environment.ts` and add the client's origin to the
  backend's `Cors:AllowedOrigins`.

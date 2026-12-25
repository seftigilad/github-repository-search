# GitHub Repository Search – Backend

ASP.NET Core **.NET 10 Minimal API** for the GitHub repository search app.
It logs users in with **JWT**, searches GitHub **from the server side**, and keeps each user's
**bookmarks in a custom server-side session**.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

## Run

```bash
cd BE
dotnet run --project src/GitHubSearch.Api --launch-profile http
```

The API listens on **http://localhost:5019**. The Angular client is expected at
`http://localhost:4200` (allowed by CORS; change it in `Cors:AllowedOrigins`).

In Development the OpenAPI document is at http://localhost:5019/openapi/v1.json.
[`GitHubSearch.Api.http`](src/GitHubSearch.Api/GitHubSearch.Api.http) has ready-made requests
for VS Code (REST Client) or Visual Studio.

## Test

```bash
cd BE
dotnet test
```

Unit tests cover the session store; integration tests run the full HTTP pipeline
(JWT, sessions, endpoints) with a fake GitHub client, so they need no internet access.

## API

Every endpoint except login needs `Authorization: Bearer <token>`.

| Method | Route | Description |
|---|---|---|
| POST | `/api/auth/login` | Body `{ "userName": "..." }`. Returns `{ token, expiresAt, userName }`. |
| POST | `/api/auth/logout` | Ends the session (and its bookmarks). The token stops working. |
| GET | `/api/auth/me` | `{ userName, bookmarkCount }`. Use it to check a stored token. |
| GET | `/api/repositories/search?q=angular&page=1&perPage=30` | Searches GitHub. Returns `{ totalCount, incompleteResults, page, perPage, items }`. |
| GET | `/api/bookmarks` | The user's bookmarks, newest first: `[{ id, bookmarkedAt, repository }]`. |
| POST | `/api/bookmarks` | Body: an entire item from `items`. Returns 201, or 200 if already bookmarked. |
| DELETE | `/api/bookmarks/{id}` | Removes a bookmark (GitHub repository id). 204, or 404. |

`items` and `repository` are **GitHub's repository objects, unchanged**, so their fields are
snake_case: `name`, `full_name`, `html_url`, `owner.avatar_url`, etc.

Errors are [ProblemDetails](https://www.rfc-editor.org/rfc/rfc7807) JSON:

| Status | When |
|---|---|
| 400 | Invalid input (empty keyword, bad page size, body without numeric `id`). |
| 401 | Missing/invalid/expired token, or the session expired → log in again. |
| 409 | Bookmark limit (500) reached. |
| 429 | GitHub rate limit reached. |
| 502 / 504 | GitHub failed or timed out. |

## How it works

```
Angular ──JWT──► /api/auth        TokenService      (issues the JWT)
                 /api/repositories GitHubClient ───► https://api.github.com/search/repositories?q=...
                 /api/bookmarks   UserSession       (bookmarks of this user)
                         ▲
                 SessionEndpointFilter: reads "sid" from the JWT and loads the session
```

- **Login** (`Auth/`): this demo has no user database, so any user name is accepted.
  Login creates a session and returns a JWT signed with HMAC-SHA256. The token carries the user
  name (`sub`) and the **session id (`sid`)**.
- **Custom session** (`Sessions/`): `InMemorySessionStore` keeps one `UserSession` per login in a
  thread-safe dictionary. A session id is 256 random bits. Sessions expire after
  `Session:IdleTimeoutMinutes` without use (sliding), and `SessionCleanupService` removes expired
  ones in the background. `ISessionStore` is an interface, so a Redis store could replace it.
  Sessions live in memory: restarting the API logs everyone out.
- **Session filter**: endpoints that need the user call `RequireUserSession()`, which requires a
  valid JWT and runs `SessionEndpointFilter`. It returns 401 if the session no longer exists, so
  logout really revokes the token.
- **Search** (`GitHub/`): a typed `HttpClient` calls GitHub with the required `User-Agent`
  header. GitHub errors become `GitHubApiException`, which `GitHubExceptionHandler` turns into the
  status codes above.
- **Bookmarks** (`Bookmarks/`): the client posts the entire search item; the server stores it as-is
  in the session, keyed by its GitHub `id`.

## Configuration

Settings are in `src/GitHubSearch.Api/appsettings.json`.

| Key | Default | Notes |
|---|---|---|
| `Jwt:SigningKey` | dev key in `appsettings.Development.json` | **Required**, at least 32 characters. Set your own outside Development. |
| `Jwt:ExpiryMinutes` | 60 | Token lifetime. |
| `Session:IdleTimeoutMinutes` | 60 | Session lifetime without use. |
| `GitHub:Token` | empty | Optional GitHub personal access token: raises the search limit from 10 to 30 requests/minute. |
| `Cors:AllowedOrigins` | `http://localhost:4200` | Client origins allowed to call the API. |

Keep secrets out of the repository. Use user-secrets or environment variables:

```bash
dotnet user-secrets init --project src/GitHubSearch.Api
dotnet user-secrets set "GitHub:Token" "<your-token>" --project src/GitHubSearch.Api
dotnet user-secrets set "Jwt:SigningKey" "<at-least-32-characters>" --project src/GitHubSearch.Api
# or environment variables: GitHub__Token, Jwt__SigningKey
```

## Project structure

```
BE/
├── GitHubSearch.slnx
├── src/GitHubSearch.Api/
│   ├── Program.cs           Service registration and HTTP pipeline
│   ├── Auth/                JWT options, token creation, login/logout/me endpoints
│   ├── Sessions/            Custom session: UserSession, store, cleanup job, endpoint filter
│   ├── GitHub/              GitHub HttpClient, error handling, search endpoint
│   └── Bookmarks/           Bookmark endpoints
└── tests/GitHubSearch.Api.Tests/
    ├── InMemorySessionStoreTests.cs
    └── ApiTests.cs
```

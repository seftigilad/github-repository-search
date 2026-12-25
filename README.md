# GitHub Repository Search

A GitHub repository search page: log in, search GitHub repositories, and bookmark the ones
you like.

| Part | Folder | Tech |
|---|---|---|
| Backend | [BE/](BE/README.md) | .NET 10 Minimal API, JWT authentication, custom in-memory session |
| Frontend | [FE/](FE/README.md) | Angular 22 (standalone, signals), Bootstrap 5 |

The browser never calls GitHub directly. The Angular client calls the backend with a JWT, the
backend searches `https://api.github.com/search/repositories?q=...`, and bookmarks (the
entire GitHub result object) are stored in the user's server-side session.

```
Angular (4200) ──/api + JWT──► .NET API (5019) ──► api.github.com
                                   │
                                   └── custom session (bookmarks), one per login
```

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js](https://nodejs.org/) 22.22+, 24.15+ or 26+, and npm

## Run

Use two terminals.

**1. Backend** (http://localhost:5019):

```bash
cd BE
dotnet run --project src/GitHubSearch.Api --launch-profile http
```

**2. Frontend** (http://localhost:4200):

```bash
cd FE
npm install
npm start
```

Open http://localhost:4200, log in with any user name, and search.

## Use it

1. **Log in** with any user name (there are no passwords in this demo).
2. **Search**: type a keyword and press **Enter** or click **Search**.
3. **Bookmark**: click the bookmark button on a card. Click it again to remove the bookmark.
4. **Bookmarks** (navbar): see all your bookmarks and remove them.
5. **Logout** ends the session on the server; its bookmarks are discarded.

Notes:

- Sessions are kept in the backend's memory, so restarting the backend logs everyone out.
  The client then sends you back to the login page.
- Without a GitHub token, GitHub allows about 10 searches a minute. To raise the limit, set
  `GitHub:Token` as described in [BE/README.md](BE/README.md#configuration).

## Tests

```bash
cd BE && dotnet test
cd FE && npm test -- --watch=false
```

More detail: [BE/README.md](BE/README.md) and [FE/README.md](FE/README.md).
The prompts given to the AI assistant that helped build this are in [PROMPTS.md](PROMPTS.md).

using GitHubSearch.Api.Auth;
using GitHubSearch.Api.Bookmarks;
using GitHubSearch.Api.GitHub;
using GitHubSearch.Api.Sessions;

// GitHub Repository Search API.
// - Users log in and get a JWT (Auth/).
// - Each login creates a custom server-side session that holds the user's bookmarks (Sessions/).
// - Searches go from this server to the GitHub API (GitHub/).
// - Bookmarks are stored in, and read from, the session (Bookmarks/).

const string ClientCorsPolicy = "AngularClient";

var builder = WebApplication.CreateBuilder(args);

// ---------- Services ----------

builder.Services.AddSingleton(TimeProvider.System); // Injected so tests can control time.
builder.Services.AddProblemDetails();               // Errors are returned as RFC 7807 ProblemDetails.
builder.Services.AddOpenApi();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddUserSessions(builder.Configuration);
builder.Services.AddGitHubClient(builder.Configuration);

// Let the Angular dev server (a different origin) call this API.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy(ClientCorsPolicy, policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ---------- Pipeline ----------

app.UseExceptionHandler(); // Uses the registered IExceptionHandlers, then falls back to a generic 500.
app.UseStatusCodePages();  // Gives empty error responses (401, 404...) a ProblemDetails body.

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // OpenAPI document at /openapi/v1.json
}

app.UseCors(ClientCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

// ---------- Endpoints ----------

app.MapAuthEndpoints();
app.MapSearchEndpoints();
app.MapBookmarkEndpoints();

app.Run();

// Makes Program visible to WebApplicationFactory in the integration tests.
public partial class Program;

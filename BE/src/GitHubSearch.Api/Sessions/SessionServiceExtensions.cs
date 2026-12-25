namespace GitHubSearch.Api.Sessions;

public static class SessionServiceExtensions
{
    /// <summary>Registers the custom in-memory session store and its cleanup job.</summary>
    public static IServiceCollection AddUserSessions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<SessionOptions>()
            .Bind(configuration.GetSection(SessionOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Singleton: every request must see the same sessions.
        services.AddSingleton<ISessionStore, InMemorySessionStore>();
        services.AddHostedService<SessionCleanupService>();
        return services;
    }
}

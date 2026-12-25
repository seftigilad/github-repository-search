/**
 * Default (production build) settings.
 *
 * `apiBaseUrl` is where the .NET backend is reached. A relative "/api" works when the
 * client is served from the same origin as the API (or behind a reverse proxy).
 * Change it to an absolute URL, e.g. "https://my-api.example.com/api", if they are separate.
 */
export const environment = {
  production: true,
  apiBaseUrl: '/api',
};

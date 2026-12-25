/**
 * Development settings (used by `npm start` / `ng serve`).
 *
 * Requests go to "/api" on the dev server, and proxy.conf.json forwards them to the
 * backend at http://localhost:5019, so the browser never makes a cross-origin call.
 */
export const environment = {
  production: false,
  apiBaseUrl: '/api',
};

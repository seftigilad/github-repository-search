import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

/** Pages are lazy-loaded; Search and Bookmarks need a logged-in user. */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'search' },
  {
    path: 'login',
    title: 'Log in · GitHub Repository Search',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/login/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'search',
    title: 'Search · GitHub Repository Search',
    canActivate: [authGuard],
    loadComponent: () => import('./features/search/search.page').then((m) => m.SearchPage),
  },
  {
    path: 'bookmarks',
    title: 'Bookmarks · GitHub Repository Search',
    canActivate: [authGuard],
    loadComponent: () => import('./features/bookmarks/bookmarks.page').then((m) => m.BookmarksPage),
  },
  { path: '**', redirectTo: 'search' },
];

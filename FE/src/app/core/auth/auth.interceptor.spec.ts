import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => httpTesting.verify());

  function logIn(): void {
    auth.login('demo').subscribe();
    httpTesting.expectOne('/api/auth/login').flush({
      token: 'jwt-123',
      userName: 'demo',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
    });
  }

  it('adds the Bearer token to API calls', () => {
    logIn();
    http.get('/api/bookmarks').subscribe();

    const request = httpTesting.expectOne('/api/bookmarks');
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-123');
    request.flush([]);
  });

  it('does not send the token to other hosts', () => {
    logIn();
    http.get('https://example.com/data').subscribe();

    const request = httpTesting.expectOne('https://example.com/data');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });

  it('logs out and goes to the login page on 401', () => {
    logIn();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get('/api/bookmarks').subscribe({ error: () => {} });
    httpTesting
      .expectOne('/api/bookmarks')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBe(false);
    expect(localStorage.length).toBe(0);
    expect(navigate).toHaveBeenCalledWith(['/login'], expect.anything());
  });
});

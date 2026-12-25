import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { GitHubRepository } from '../models/github-repository.model';
import { BookmarksService } from './bookmarks.service';

describe('BookmarksService', () => {
  let service: BookmarksService;
  let httpTesting: HttpTestingController;

  const repo = {
    id: 42,
    name: 'angular',
    full_name: 'angular/angular',
    owner: { login: 'angular', avatar_url: 'https://avatars.example/a.png' },
    extra_field: 'kept',
  } as unknown as GitHubRepository;

  beforeEach(() => {
    localStorage.clear(); // logged out, so the service does not load on start
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(BookmarksService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTesting.verify());

  it('posts the entire repository object and marks it bookmarked', () => {
    service.toggle(repo);

    const request = httpTesting.expectOne({ method: 'POST', url: '/api/bookmarks' });
    expect(request.request.body).toEqual(repo); // unchanged, extra fields included
    expect(service.isPending(42)).toBe(true);

    request.flush({ id: 42, bookmarkedAt: new Date().toISOString(), repository: repo });

    expect(service.isBookmarked(42)).toBe(true);
    expect(service.isPending(42)).toBe(false);
    expect(service.count()).toBe(1);
  });

  it('removes a bookmarked repository on the second toggle', () => {
    service.toggle(repo);
    httpTesting
      .expectOne({ method: 'POST', url: '/api/bookmarks' })
      .flush({ id: 42, bookmarkedAt: new Date().toISOString(), repository: repo });

    service.toggle(repo);
    httpTesting.expectOne({ method: 'DELETE', url: '/api/bookmarks/42' }).flush(null, {
      status: 204,
      statusText: 'No Content',
    });

    expect(service.isBookmarked(42)).toBe(false);
    expect(service.count()).toBe(0);
  });
});

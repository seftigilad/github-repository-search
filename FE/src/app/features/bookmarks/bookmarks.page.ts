import { Component, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BookmarksService } from '../../core/services/bookmarks.service';
import { RepoCardComponent } from '../../shared/repo-card/repo-card.component';

/** Bookmarks screen: every repository the user bookmarked, newest first. */
@Component({
  selector: 'app-bookmarks-page',
  imports: [RouterLink, RepoCardComponent],
  templateUrl: './bookmarks.page.html',
})
export class BookmarksPage implements OnInit {
  protected readonly bookmarks = inject(BookmarksService);

  ngOnInit(): void {
    // Refresh from the server in case bookmarks changed in another tab.
    this.reload();
  }

  protected reload(): void {
    this.bookmarks.load().subscribe({ error: () => {} }); // the error is shown via loadError
  }
}

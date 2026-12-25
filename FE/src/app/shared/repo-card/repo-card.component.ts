import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, input, output } from '@angular/core';
import { GitHubRepository } from '../../core/models/github-repository.model';

/**
 * One gallery item: the repository name, the owner's avatar and a bookmark button.
 *
 * It only displays data and reports clicks; the parent page decides what a click does.
 */
@Component({
  selector: 'app-repo-card',
  imports: [DecimalPipe, DatePipe],
  templateUrl: './repo-card.component.html',
  styleUrl: './repo-card.component.scss',
})
export class RepoCardComponent {
  readonly repository = input.required<GitHubRepository>();
  /** Whether the repository is currently bookmarked (fills the bookmark icon). */
  readonly bookmarked = input(false);
  /** True while a bookmark request for this card is running. */
  readonly busy = input(false);
  /** When it was bookmarked; shown on the Bookmarks screen. */
  readonly bookmarkedAt = input<string | null>(null);

  /** Emitted when the bookmark button is clicked. */
  readonly bookmarkToggle = output<GitHubRepository>();
}

import { HttpErrorResponse } from '@angular/common/http';
import { toUserMessage } from './api-error';

describe('toUserMessage', () => {
  const httpError = (status: number, error: unknown = null) =>
    new HttpErrorResponse({ status, error });

  it('explains that the server cannot be reached on status 0', () => {
    expect(toUserMessage(httpError(0))).toContain('Cannot reach the server');
  });

  it('gives a friendly rate-limit message on 429', () => {
    expect(toUserMessage(httpError(429, { detail: 'raw' }))).toContain('try again in a minute');
  });

  it('prefers the ProblemDetails detail', () => {
    expect(toUserMessage(httpError(502, { title: 'Bad gateway', detail: 'GitHub failed' }))).toBe(
      'GitHub failed',
    );
  });

  it('falls back to the first validation message', () => {
    const body = { title: 'Validation failed', errors: { q: ['A search keyword is required.'] } };
    expect(toUserMessage(httpError(400, body))).toBe('A search keyword is required.');
  });

  it('handles non-HTTP errors', () => {
    expect(toUserMessage(new Error('boom'))).toContain('Something went wrong');
  });
});

import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { setupServer } from 'msw/node';
import * as axeMatchers from 'vitest-axe/matchers';
import { session } from '../auth/session';

expect.extend(axeMatchers);

/** Her test kendi handler'larını ekler; tanımsız istek testi düşürür. */
export const server = setupServer();

beforeAll(() => server.listen({ onUnhandledFrame: 'error' }));
afterEach(() => {
  cleanup();
  server.resetHandlers();
  session.set(null);
  sessionStorage.clear();
  window.history.replaceState(null, '', '/');
});
afterAll(() => server.close());

import { http, HttpResponse } from 'msw';
import { session } from '../auth/session';
import { server } from '../test/setup';
import { apiGet, SessionExpiredError } from './client';

describe('client', () => {
  it("401'de bir kez yeniler", async () => {
    const seen: (string | null)[] = [];
    let refreshes = 0;
    server.use(
      http.get('/api/scorecard', ({ request }) => {
        const auth = request.headers.get('Authorization');
        seen.push(auth);
        return auth === 'Bearer yeni'
          ? HttpResponse.json({ ok: true })
          : new HttpResponse(null, { status: 401 });
      }),
      http.post('/api/auth/refresh', ({ request }) => {
        refreshes++;
        expect(request.headers.get('X-Requested-With')).toBe('karne-web');
        return HttpResponse.json({ accessToken: 'yeni', expiresAt: '2026-12-20T10:15:00Z' });
      }),
    );
    session.set('eski');

    await expect(apiGet('/api/scorecard')).resolves.toEqual({ ok: true });
    expect(seen).toEqual(['Bearer eski', 'Bearer yeni']);
    expect(refreshes).toBe(1);
    expect(session.token).toBe('yeni');
  });

  it('yenileme reddedilirse oturum biter', async () => {
    let refreshes = 0;
    server.use(
      http.get('/api/scorecard', () => new HttpResponse(null, { status: 401 })),
      http.post('/api/auth/refresh', () => {
        refreshes++;
        return HttpResponse.json({ title: 'Oturumunuzun süresi doldu.' }, { status: 401 });
      }),
    );
    session.set('eski');

    await expect(apiGet('/api/scorecard')).rejects.toBeInstanceOf(SessionExpiredError);
    expect(refreshes).toBe(1);
    expect(session.token).toBeNull();
  });

  it('eşzamanlı 401lerde tek yenileme isteği', async () => {
    let refreshes = 0;
    server.use(
      http.get('/api/*', ({ request }) =>
        request.headers.get('Authorization') === 'Bearer yeni'
          ? HttpResponse.json({})
          : new HttpResponse(null, { status: 401 }),
      ),
      http.post('/api/auth/refresh', () => {
        refreshes++;
        return HttpResponse.json({ accessToken: 'yeni', expiresAt: '2026-12-20T10:15:00Z' });
      }),
    );
    session.set('eski');

    await Promise.all([apiGet('/api/me'), apiGet('/api/scorecard')]);
    expect(refreshes).toBe(1);
  });
});

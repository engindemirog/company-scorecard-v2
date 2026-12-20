import { http, HttpResponse } from 'msw';
import { session } from '../auth/session';
import { server } from '../test/setup';
import { ApiError, apiGet, refreshSession, SessionExpiredError } from './client';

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

  it('ağ hatasında istek kimliği destek kodu olur', async () => {
    let sentId: string | null = null;
    server.use(
      http.get('/api/scorecard', ({ request }) => {
        sentId = request.headers.get('X-Request-Id');
        return HttpResponse.error();
      }),
    );
    session.set('tok');

    const error = await apiGet('/api/scorecard').catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect(sentId).toMatch(/^[0-9a-f-]{36}$/);
    expect((error as ApiError).supportCode).toBe(sentId);
  });

  it('JSON olmayan 502de de destek kodu vardır', async () => {
    server.use(
      http.get('/api/scorecard', () => new HttpResponse('<html>Bad Gateway</html>', { status: 502 })),
    );
    session.set('tok');

    const error = (await apiGet('/api/scorecard').catch((e: unknown) => e)) as ApiError;

    expect(error.status).toBe(502);
    expect(error.supportCode).toMatch(/^[0-9a-f-]{36}$/);
  });

  it('yenileme sekmeler arası kilitle sıralanır', async () => {
    const request = vi.fn((_name: string, cb: () => Promise<boolean>) => cb());
    vi.stubGlobal('navigator', { ...navigator, locks: { request } });
    server.use(
      http.post('/api/auth/refresh', () =>
        HttpResponse.json({ accessToken: 'yeni', expiresAt: '2026-12-20T10:15:00Z' }),
      ),
    );
    try {
      await expect(refreshSession()).resolves.toBe(true);
      expect(request).toHaveBeenCalledWith('karne-refresh', expect.any(Function));
    } finally {
      vi.unstubAllGlobals();
    }
  });
});

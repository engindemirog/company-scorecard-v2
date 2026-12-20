import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { App } from './App';
import { session } from './auth/session';
import { server } from './test/setup';
import { apiOk, renderAt } from './test/render';

describe('App', () => {
  it('oturumsuz → /giris, sonra geri döner', async () => {
    server.use(
      ...apiOk,
      http.post('/api/auth/refresh', () =>
        HttpResponse.json({ title: 'Oturumunuzun süresi doldu.' }, { status: 401 }),
      ),
      http.post('/api/auth/login', () =>
        HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' }),
      ),
    );
    renderAt('/', <App />);

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/giris'));
    await userEvent.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await userEvent.type(screen.getByLabelText('Parola'), 'Parola-123');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));

    expect(await screen.findByText('Q4 hedefi → gerçekleşen')).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/');
  });

  it('sayfa yenilemesinde çerezle sessizce devam eder', async () => {
    server.use(
      ...apiOk,
      http.post('/api/auth/refresh', () =>
        HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' }),
      ),
    );
    renderAt('/', <App />);

    expect(await screen.findByText('Q4 hedefi → gerçekleşen')).toBeInTheDocument();
    expect(session.token).toBe('tok');
  });

  it('oturum süresi dolarsa girişe bildirimle döner', async () => {
    server.use(
      http.get('/api/*', () => new HttpResponse(null, { status: 401 })),
      http.post('/api/auth/refresh', () =>
        HttpResponse.json({ title: 'Oturumunuzun süresi doldu.' }, { status: 401 }),
      ),
    );
    session.set('suresi-dolmus');
    renderAt('/', <App />);

    expect(await screen.findByText('Oturumunuzun süresi doldu.')).toBeInTheDocument();
    expect(screen.getByTestId('location')).toHaveTextContent('/giris');
  });

  it('bu sekmede çıkış yapıldıysa sayfa yenilemesinde sessiz yenileme denenmez', async () => {
    let refreshes = 0;
    server.use(
      ...apiOk,
      http.post('/api/auth/refresh', () => {
        refreshes++;
        return HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' });
      }),
    );
    session.endByLogout();
    renderAt('/', <App />);

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/giris'));
    expect(refreshes).toBe(0);
  });
});

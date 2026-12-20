import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { session } from '../auth/session';
import { server } from '../test/setup';
import { me, renderAt } from '../test/render';
import { Route, Routes } from 'react-router';
import { LoginPage } from '../pages/LoginPage';
import { AppShell } from './AppShell';

describe('AppShell', () => {
  it('dar ekranda menü düğmesi', async () => {
    server.use(http.get('/api/me', () => HttpResponse.json(me)));
    session.set('tok');
    renderAt('/', <AppShell title="Karne">içerik</AppShell>);

    const toggle = screen.getByRole('button', { name: 'Menüyü aç' });
    expect(toggle).toHaveAttribute('aria-controls', 'main-nav');
    expect(toggle).toHaveAttribute('aria-expanded', 'false');
    await userEvent.click(toggle);
    expect(screen.getByRole('button', { name: 'Menüyü kapat' })).toHaveAttribute('aria-expanded', 'true');
    expect(screen.getByRole('navigation', { name: 'Ana menü' })).toHaveClass('nav--open');
  });

  it('çıkış yap oturumu kapatır ve girişe döner', async () => {
    let loggedOut = false;
    server.use(
      http.get('/api/me', () => HttpResponse.json(me)),
      http.post('/api/auth/logout', ({ request }) => {
        loggedOut = request.headers.get('X-Requested-With') === 'karne-web';
        return new HttpResponse(null, { status: 204 });
      }),
    );
    session.set('tok');
    renderAt('/', <AppShell title="Karne">içerik</AppShell>);

    await userEvent.click(screen.getByRole('button', { name: 'Çıkış yap' }));

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/giris'));
    expect(loggedOut).toBe(true);
    expect(session.token).toBeNull();
  });

  it('çıkış sunucuya ulaşmazsa yine girişe döner ve uyarır', async () => {
    server.use(
      http.get('/api/me', () => HttpResponse.json(me)),
      http.post('/api/auth/logout', () => HttpResponse.error()),
    );
    session.set('tok');
    renderAt(
      '/',
      <Routes>
        <Route path="/" element={<AppShell title="Karne">içerik</AppShell>} />
        <Route path="/giris" element={<LoginPage />} />
      </Routes>,
    );

    await userEvent.click(screen.getByRole('button', { name: 'Çıkış yap' }));

    expect(await screen.findByText('Çıkış sunucuya iletilemedi.')).toBeInTheDocument();
    expect(session.token).toBeNull();
    expect(session.loggedOut).toBe(true);
  });
});

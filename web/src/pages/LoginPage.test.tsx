import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { Route, Routes } from 'react-router';
import { session } from '../auth/session';
import { server } from '../test/setup';
import { renderAt } from '../test/render';
import { LoginPage } from './LoginPage';

function renderLogin(state?: unknown) {
  return renderAt(
    '/giris',
    <Routes>
      <Route path="/giris" element={<LoginPage />} />
      <Route path="*" element={<div>karne</div>} />
    </Routes>,
    state,
  );
}

describe('LoginPage', () => {
  it('başarılı girişte karneye gider', async () => {
    let body: unknown;
    server.use(
      http.post('/api/auth/login', async ({ request }) => {
        body = await request.json();
        return HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' });
      }),
    );
    renderLogin();

    await userEvent.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await userEvent.type(screen.getByLabelText('Parola'), 'Parola-123');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/'));
    expect(screen.getByTestId('location')).not.toHaveTextContent('/giris');
    expect(session.token).toBe('tok');
    expect(body).toEqual({ email: 'selim@boreas.com.tr', password: 'Parola-123' });
  });

  it('girişten sonra kaldığı sayfaya döner', async () => {
    server.use(
      http.post('/api/auth/login', () =>
        HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' }),
      ),
    );
    renderLogin({ from: '/baska', expired: true });

    await userEvent.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await userEvent.type(screen.getByLabelText('Parola'), 'Parola-123');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));

    await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/baska'));
  });

  it('genel hata, e-posta korunur', async () => {
    server.use(
      http.post('/api/auth/login', () =>
        HttpResponse.json(
          { title: 'E-posta veya parola hatalı.', status: 401, code: 'auth.invalid_credentials' },
          { status: 401 },
        ),
      ),
    );
    renderLogin();

    await userEvent.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await userEvent.type(screen.getByLabelText('Parola'), 'yanlis');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('E-posta veya parola hatalı.');
    expect(screen.getByLabelText('E-posta')).toHaveValue('selim@boreas.com.tr');
    expect(screen.getByRole('button', { name: 'Giriş yap' })).toBeEnabled();
  });

  it('boş/geçersiz alanlar gönderilmez, hata duyurulur', async () => {
    let calls = 0;
    server.use(
      http.post('/api/auth/login', () => {
        calls++;
        return HttpResponse.json({});
      }),
    );
    renderLogin();

    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));
    expect(screen.getByText('E-posta adresinizi girin.')).toBeInTheDocument();
    expect(screen.getByText('Parolanızı girin.')).toBeInTheDocument();
    expect(screen.getByLabelText('E-posta')).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText('E-posta')).toHaveAccessibleDescription('E-posta adresinizi girin.');

    await userEvent.type(screen.getByLabelText('E-posta'), 'gecersiz');
    await userEvent.type(screen.getByLabelText('Parola'), 'x');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));
    expect(screen.getByText('Geçerli bir e-posta adresi girin.')).toBeInTheDocument();
    expect(calls).toBe(0);
  });

  it('gönderim sürerken düğme kilitlenir, ikinci istek gitmez', async () => {
    let calls = 0;
    let release!: () => void;
    server.use(
      http.post('/api/auth/login', async () => {
        calls++;
        await new Promise<void>((r) => (release = r));
        return HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' });
      }),
    );
    renderLogin();

    await userEvent.type(screen.getByLabelText('E-posta'), 'selim@boreas.com.tr');
    await userEvent.type(screen.getByLabelText('Parola'), 'Parola-123');
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }));

    const busy = await screen.findByRole('button', { name: 'Giriş yapılıyor…' });
    expect(busy).toBeDisabled();
    await userEvent.click(busy);
    await waitFor(() => expect(calls).toBe(1));
    release();
    await waitFor(() => expect(screen.getByText('karne')).toBeInTheDocument());
    expect(calls).toBe(1);
  });

  it('oturum süresi dolunca bilgi gösterir', () => {
    renderLogin({ from: '/', expired: true });

    expect(screen.getByRole('status')).toHaveTextContent('Oturumunuzun süresi doldu.');
  });

  it('yalnız klavyeyle giriş', async () => {
    server.use(
      http.post('/api/auth/login', () =>
        HttpResponse.json({ accessToken: 'tok', expiresAt: '2026-12-20T10:15:00Z' }),
      ),
    );
    renderLogin();

    await userEvent.tab();
    expect(screen.getByLabelText('E-posta')).toHaveFocus();
    await userEvent.keyboard('selim@boreas.com.tr');
    await userEvent.tab();
    expect(screen.getByLabelText('Parola')).toHaveFocus();
    await userEvent.keyboard('Parola-123{Enter}');

    await waitFor(() => expect(screen.getByText('karne')).toBeInTheDocument());
  });
});

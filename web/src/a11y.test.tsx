import { screen } from '@testing-library/react';
import { axe } from 'vitest-axe';
import { session } from './auth/session';
import { AppShell } from './layout/AppShell';
import { LoginPage } from './pages/LoginPage';
import { ScorecardPage } from './pages/ScorecardPage';
import { server } from './test/setup';
import { apiOk, renderAt } from './test/render';

// jsdom renk hesaplamaz: kontrast VERIFY ekran görüntüleriyle doğrulanır (plan 0001, AC-12).
const options = { rules: { 'color-contrast': { enabled: false } } };

describe('a11y', () => {
  it('giriş ekranında axe ihlali yok', async () => {
    const { container } = renderAt('/giris', <LoginPage />, { expired: true });

    expect(await axe(container, options)).toHaveNoViolations();
  });

  it('karne ekranında axe ihlali yok', async () => {
    server.use(...apiOk);
    session.set('tok');
    const { container } = renderAt(
      '/',
      <AppShell title="Karne">
        <ScorecardPage />
      </AppShell>,
    );
    await screen.findByText('Q4 hedefi → gerçekleşen');

    expect(await axe(container, options)).toHaveNoViolations();
  });
});

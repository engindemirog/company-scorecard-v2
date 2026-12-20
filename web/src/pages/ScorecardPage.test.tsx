import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { session } from '../auth/session';
import { AppShell } from '../layout/AppShell';
import { server } from '../test/setup';
import { apiOk, emptyScorecard, me, renderRoute } from '../test/render';
import { ScorecardPage } from './ScorecardPage';

function renderScorecard() {
  session.set('tok');
  return renderRoute(
    '/',
    <AppShell title="Karne">
      <ScorecardPage />
    </AppShell>,
  );
}

describe('ScorecardPage', () => {
  it('boş durum: 4 kart —, Henüz veri yok, 5 menü Yakında', async () => {
    server.use(...apiOk);
    renderScorecard();

    expect(await screen.findByText('Q4 hedefi → gerçekleşen')).toBeInTheDocument();
    expect(screen.getByText('Boreas Mühendislik A.Ş. · Tüm tutarlar KDV hariç')).toBeInTheDocument();
    for (const label of ['Açık teklif hattı', 'Bu ay gelir − gider', 'Geciken tahsilat']) {
      const card = screen.getByRole('heading', { name: label }).closest('section') as HTMLElement;
      expect(within(card).getByText('—')).toBeInTheDocument();
      expect(within(card).getByText('Henüz veri yok')).toBeInTheDocument();
    }
    expect(screen.getByRole('heading', { name: 'Henüz veri yok' })).toBeInTheDocument();
    expect(screen.getByText('İlk teklifinizi ekleyerek başlayın.', { exact: false })).toBeInTheDocument();
    expect(screen.queryByText(/₺/)).not.toBeInTheDocument();
    expect(screen.queryByText(/\b0\b/)).not.toBeInTheDocument();

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    expect(within(nav).getByRole('link', { name: 'Karne' })).toHaveAttribute('aria-current', 'page');
    expect(within(nav).getAllByText('Yakında')).toHaveLength(5);
    expect(await screen.findByText(me.name)).toBeInTheDocument();
    expect(screen.getByText('· Sahip')).toBeInTheDocument();
  });

  it('yükleniyor / hata + Yeniden dene + destek kodu', async () => {
    let fail = true;
    server.use(
      http.get('/api/me', () => HttpResponse.json(me)),
      http.get('/api/scorecard', () =>
        fail
          ? HttpResponse.json(
              {
                title: 'Beklenmeyen bir hata oluştu.',
                status: 500,
                code: 'unexpected',
                traceId: '00-4f2a9c1e',
              },
              { status: 500 },
            )
          : HttpResponse.json(emptyScorecard),
      ),
    );
    renderScorecard();

    expect(screen.getByRole('status')).toHaveTextContent('Karne yükleniyor');
    expect(screen.getByTestId('skeleton')).toBeInTheDocument();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Karne yüklenemedi');
    expect(alert).toHaveTextContent('Destek için kod: 00-4f2a9c1e');
    expect(alert).not.toHaveTextContent('Exception');

    fail = false;
    await userEvent.click(within(alert).getByRole('button', { name: 'Yeniden dene' }));
    expect(await screen.findByText('Q4 hedefi → gerçekleşen')).toBeInTheDocument();
  });

  it('sunucuya ulaşılamazsa da destek kodu gösterilir', async () => {
    server.use(
      http.get('/api/me', () => HttpResponse.json(me)),
      http.get('/api/scorecard', () => HttpResponse.error()),
    );
    renderScorecard();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Karne yüklenemedi');
    expect(alert).toHaveTextContent(/Destek için kod: [0-9a-f-]{36}/);
    expect(within(alert).getByRole('button', { name: 'Yeniden dene' })).toBeInTheDocument();
  });
});

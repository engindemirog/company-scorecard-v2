import { useQuery } from '@tanstack/react-query';
import { ApiError, apiGet, type Scorecard } from '../api/client';

const heroLabels: Record<string, string> = {
  open_pipeline: 'Açık teklif hattı',
  month_net: 'Bu ay gelir − gider',
  overdue_collections: 'Geciken tahsilat',
};

export function ScorecardPage() {
  const q = useQuery({
    queryKey: ['scorecard'],
    queryFn: () => apiGet<Scorecard>('/api/scorecard'),
    retry: false,
  });

  const header = (orgName?: string) => (
    <div>
      <h1 className="title">Çeyreğin durumu</h1>
      <p className="meta">{orgName ? `${orgName} · ` : ''}Tüm tutarlar KDV hariç</p>
    </div>
  );

  if (q.isPending) {
    return (
      <>
        {header()}
        <div role="status" className="visually-hidden">
          Karne yükleniyor
        </div>
        <div className="heroes" aria-hidden="true" data-testid="skeleton">
          {[0, 1, 2, 3].map((i) => (
            <div key={i} className="card hero">
              <div className="skeleton" style={{ width: '60%', height: 12 }} />
              <div className="skeleton" style={{ width: '45%', height: 28 }} />
              <div className="skeleton" style={{ width: '35%', height: 12 }} />
            </div>
          ))}
        </div>
      </>
    );
  }

  if (q.isError) {
    const supportCode = q.error instanceof ApiError ? q.error.supportCode : undefined;
    return (
      <>
        {header()}
        <section role="alert" className="card state">
          <h2 className="heading">Karne yüklenemedi</h2>
          <p className="meta">
            Bir sorun oluştu ve verileriniz şu an gösterilemiyor. Biraz sonra yeniden deneyin.
          </p>
          <button type="button" className="btn btn--primary" onClick={() => void q.refetch()}>
            Yeniden dene
          </button>
          {supportCode && <p className="caption">Destek için kod: {supportCode}</p>}
        </section>
      </>
    );
  }

  const data = q.data;
  return (
    <>
      {header(data.organizationName)}
      <div className="heroes">
        <section className="card hero hero--dark">
          <h2 className="label">{data.quarterLabel} hedefi → gerçekleşen</h2>
          <div className="hero__number">
            — <span className="hero__arrow">→</span> —
          </div>
          <div className="caption">Henüz hedef yok</div>
          <div className="progress" aria-hidden="true" />
        </section>
        {data.heroes
          .filter((h) => h.key !== 'target_vs_actual')
          .map((h) => (
            <section key={h.key} className="card hero">
              <h2 className="label">{heroLabels[h.key]}</h2>
              <div className="hero__number">—</div>
              <div className="caption">Henüz veri yok</div>
            </section>
          ))}
      </div>
      <section className="card state">
        <h2 className="heading">Henüz veri yok</h2>
        <p className="meta">
          İlk teklifinizi ekleyerek başlayın. Teklifler kazanılıp tahsil edildikçe hedef ve gerçekleşme burada
          kendiliğinden oluşur.
        </p>
        <button type="button" className="btn btn--secondary" disabled>
          Yeni teklif · Yakında
        </button>
      </section>
    </>
  );
}

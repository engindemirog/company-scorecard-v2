import { useQuery } from '@tanstack/react-query';
import { useState, type ReactNode } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiGet, logout, type Me, type Role } from '../api/client';

const roleLabel: Record<Role, string> = {
  Owner: 'Sahip',
  Sales: 'Satış',
  Finance: 'Finans',
  Viewer: 'Görüntüleyici',
};
const soon = ['Teklif Hattı', 'İşler ve Gelir', 'Giderler', 'Hedefler', 'Ayarlar'];

function initials(name: string): string {
  return name
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((p) => p[0]?.toLocaleUpperCase('tr-TR'))
    .join('');
}

export function AppShell({ title, children }: { title: string; children: ReactNode }) {
  const navigate = useNavigate();
  const [menuOpen, setMenuOpen] = useState(false);
  const me = useQuery({ queryKey: ['me'], queryFn: () => apiGet<Me>('/api/me') });

  async function onLogout() {
    const reached = await logout();
    navigate('/giris', { replace: true, state: { logoutFailed: !reached } });
  }

  return (
    <div className="shell">
      <div className="mobilebar">
        <button
          type="button"
          className="iconbtn"
          aria-label={menuOpen ? 'Menüyü kapat' : 'Menüyü aç'}
          aria-expanded={menuOpen}
          aria-controls="main-nav"
          onClick={() => setMenuOpen((o) => !o)}
        >
          <svg
            width="20"
            height="20"
            viewBox="0 0 16 16"
            fill="none"
            stroke="currentColor"
            strokeWidth="1.75"
            strokeLinecap="round"
            aria-hidden="true"
          >
            <path d="M2 4h12M2 8h12M2 12h12" />
          </svg>
        </button>
        <div className="wordmark">
          <span>ŞİRKET </span>
          <span className="wordmark__accent">KARNESİ</span>
        </div>
      </div>
      <nav id="main-nav" aria-label="Ana menü" className={menuOpen ? 'nav nav--open' : 'nav'}>
        <div className="wordmark nav__wordmark">
          <span>ŞİRKET </span>
          <span className="wordmark__accent">KARNESİ</span>
        </div>
        <ul className="nav__list">
          <li>
            <Link to="/" aria-current="page" className="nav__item nav__item--active">
              Karne
            </Link>
          </li>
          {soon.map((label) => (
            <li key={label}>
              <span className="nav__item nav__item--disabled" aria-disabled="true">
                {label} <span className="pill">Yakında</span>
              </span>
            </li>
          ))}
        </ul>
        <div className="nav__footer">
          {me.data?.organizationName}
          <br />
          Şirket Karnesi v0.1
        </div>
      </nav>
      <div className="shell__main">
        <header className="topbar">
          <div className="heading">{title}</div>
          <div className="topbar__user">
            {me.data && (
              <div className="userchip">
                <span className="avatar" aria-hidden="true">
                  {initials(me.data.name)}
                </span>
                <span>
                  {me.data.name} <span className="muted">· {roleLabel[me.data.role]}</span>
                </span>
              </div>
            )}
            <button type="button" className="btn btn--quiet" onClick={() => void onLogout()}>
              Çıkış yap
            </button>
          </div>
        </header>
        <main className="content">{children}</main>
      </div>
    </div>
  );
}

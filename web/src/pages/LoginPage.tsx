import { useState, type FormEvent } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { ApiError, login } from '../api/client';

const emailPattern = /^[^\s@]+@[^\s@]+$/;

interface LocationState {
  from?: string;
  expired?: boolean;
  logoutFailed?: boolean;
}

export function LoginPage() {
  const navigate = useNavigate();
  const state = (useLocation().state ?? {}) as LocationState;
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState<{ email?: string; password?: string }>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    if (submitting) return;
    const errors: typeof fieldErrors = {};
    if (!email.trim()) errors.email = 'E-posta adresinizi girin.';
    else if (!emailPattern.test(email.trim())) errors.email = 'Geçerli bir e-posta adresi girin.';
    if (!password) errors.password = 'Parolanızı girin.';
    setFieldErrors(errors);
    setServerError(null);
    if (errors.email || errors.password) return;

    setSubmitting(true);
    try {
      await login(email, password);
      navigate(state.from ?? '/', { replace: true });
    } catch (err) {
      setServerError(
        err instanceof ApiError && err.status === 401
          ? err.message
          : 'Giriş şu an yapılamıyor. Biraz sonra yeniden deneyin.',
      );
      setSubmitting(false);
    }
  }

  return (
    <div className="login">
      <div className="wordmark wordmark--boxed">
        <span>ŞİRKET </span>
        <span className="wordmark__accent">KARNESİ</span>
      </div>
      <main className="card login__card">
        <div>
          <h1 className="title">Giriş yap</h1>
          <p className="meta">Kurumunuzun karnesine erişmek için hesabınızla giriş yapın.</p>
        </div>
        {state.expired && (
          <div role="status" className="notice notice--info">
            <strong>Oturumunuzun süresi doldu.</strong>
            <span>Güvenliğiniz için yeniden giriş yapın; kaldığınız sayfaya döneceksiniz.</span>
          </div>
        )}
        {state.logoutFailed && (
          <div role="alert" className="notice notice--error">
            <strong>Çıkış sunucuya iletilemedi.</strong>
            <span>Bu sekmede oturumunuz kapatıldı. Ortak bir bilgisayardaysanız tarayıcıyı kapatın.</span>
          </div>
        )}
        {serverError && (
          <div role="alert" className="notice notice--error">
            <strong>{serverError}</strong>
            <span>Bilgilerinizi kontrol edip yeniden deneyin.</span>
          </div>
        )}
        <form className="form" noValidate onSubmit={(e) => void onSubmit(e)}>
          <div className="field">
            <label htmlFor="email">E-posta</label>
            <input
              id="email"
              type="email"
              autoComplete="username"
              placeholder="ad@sirketiniz.com"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              aria-invalid={fieldErrors.email ? true : undefined}
              aria-describedby={fieldErrors.email ? 'email-error' : undefined}
            />
            {fieldErrors.email && (
              <span id="email-error" role="alert" className="field__error">
                {fieldErrors.email}
              </span>
            )}
          </div>
          <div className="field">
            <label htmlFor="password">Parola</label>
            <input
              id="password"
              type="password"
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              aria-invalid={fieldErrors.password ? true : undefined}
              aria-describedby={fieldErrors.password ? 'password-error' : undefined}
            />
            {fieldErrors.password && (
              <span id="password-error" role="alert" className="field__error">
                {fieldErrors.password}
              </span>
            )}
          </div>
          <button type="submit" className="btn btn--primary" disabled={submitting}>
            {submitting ? 'Giriş yapılıyor…' : 'Giriş yap'}
          </button>
        </form>
        <p className="caption">Hesabınız yoksa kurum yöneticinizden davet isteyin.</p>
      </main>
    </div>
  );
}

import { useEffect, useState, useSyncExternalStore, type ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { refreshSession } from '../api/client';
import { session } from './session';

/** Oturumsuz kullanıcı girişe yönlendirilir; sayfa yenilemesinde önce çerezle sessiz yenileme denenir. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const token = useSyncExternalStore(session.subscribe, () => session.token);
  const location = useLocation();
  // Bu sekmede çıkış yapıldıysa çerezle sessiz yenileme denenmez (review 1, L-1).
  const [tried, setTried] = useState(() => session.loggedOut);

  useEffect(() => {
    if (!token && !tried) {
      // Ağ hatasında da girişe düşülür; giriş ekranı kendi hatasını gösterir.
      refreshSession()
        .catch(() => false)
        .finally(() => setTried(true));
    }
  }, [token, tried]);

  if (token) {
    return children;
  }
  if (!tried) {
    return null;
  }
  return <Navigate to="/giris" replace state={{ from: location.pathname, expired: session.expired }} />;
}

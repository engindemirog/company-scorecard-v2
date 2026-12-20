import { useEffect, useState, useSyncExternalStore, type ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { refreshSession } from '../api/client';
import { session } from './session';

/** Oturumsuz kullanıcı girişe yönlendirilir; sayfa yenilemesinde önce çerezle sessiz yenileme denenir. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const token = useSyncExternalStore(session.subscribe, () => session.token);
  const location = useLocation();
  const [tried, setTried] = useState(false);

  useEffect(() => {
    if (!token && !tried) {
      void refreshSession().finally(() => setTried(true));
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

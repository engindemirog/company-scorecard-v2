import { useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { session } from './session';

/**
 * Oturum açıldığında ya da kapandığında (çıkış, süre dolması) sorgu önbelleği silinir: aynı sekmede giriş yapan
 * başka kullanıcı — başka kiracı — öncekinin verisini bir an bile görmez (review 2, M-1). Token yenilemesi silmez.
 */
export function SessionCacheReset() {
  const queryClient = useQueryClient();
  useEffect(() => {
    let signedIn = session.token !== null;
    return session.subscribe(() => {
      const now = session.token !== null;
      if (now !== signedIn) {
        queryClient.clear();
      }
      signedIn = now;
    });
  }, [queryClient]);
  return null;
}

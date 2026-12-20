import { useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { session } from './session';

/**
 * Token'ın kime ait olduğu: `sub` (kullanıcı) + `tid` (kiracı). İmza doğrulanmaz — yalnız önbellek ayrımı için
 * okunur; yetki kararı sunucudadır. Çözülemeyen token sabit bir değere düşer.
 */
export function identityOf(token: string | null): string | null {
  if (token === null) return null;
  try {
    const part = token.split('.')[1] ?? '';
    const json = atob(
      part
        .replace(/-/g, '+')
        .replace(/_/g, '/')
        .padEnd(Math.ceil(part.length / 4) * 4, '='),
    );
    const claims = JSON.parse(json) as { sub?: string; tid?: string };
    return `${claims.sub ?? ''}:${claims.tid ?? ''}`;
  } catch {
    return 'opaque';
  }
}

/**
 * Oturumun sahibi değiştiğinde sorgu önbelleği silinir: giriş, çıkış, süre dolması (review 2, M-1) ve yenilemenin
 * başka kullanıcının token'ını getirmesi — paylaşılan çerezi başka sekmedeki giriş değiştirmiş olabilir (review 3,
 * L-1). Aynı kullanıcının token yenilemesi silmez.
 */
export function SessionCacheReset() {
  const queryClient = useQueryClient();
  useEffect(() => {
    let owner = identityOf(session.token);
    return session.subscribe(() => {
      const now = identityOf(session.token);
      if (now !== owner) {
        queryClient.clear();
      }
      owner = now;
    });
  }, [queryClient]);
  return null;
}

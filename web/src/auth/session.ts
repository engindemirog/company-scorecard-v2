// Erişim token'ı yalnız bellekte tutulur (plan 0001, Risk 3); yenileme hakkı httpOnly çerezdedir.
let accessToken: string | null = null;
let expired = false;
const listeners = new Set<() => void>();
// Bu sekmede çıkış yapıldı: sayfa yenilense bile çerezle sessiz yenileme denenmez (review 1, L-1). Sır değil.
const loggedOutKey = 'karne:logged-out';

function emit() {
  listeners.forEach((l) => l());
}

export const session = {
  get token(): string | null {
    return accessToken;
  },
  /** Açık bir oturum yenilenemeden kaybedildi mi (çıkış değil). */
  get expired(): boolean {
    return expired;
  },
  get loggedOut(): boolean {
    return sessionStorage.getItem(loggedOutKey) === '1';
  },
  set(token: string | null): void {
    accessToken = token;
    expired = false;
    if (token) sessionStorage.removeItem(loggedOutKey);
    emit();
  },
  /** Oturum vardı, yenilenemedi: kullanıcı girişte "süresi doldu" görür (spec 0001, R-4). */
  expire(): void {
    expired = accessToken !== null || expired;
    accessToken = null;
    emit();
  },
  /** Kullanıcı çıktı: token silinir, bu sekmede otomatik yenileme kapanır. */
  endByLogout(): void {
    sessionStorage.setItem(loggedOutKey, '1');
    accessToken = null;
    expired = false;
    emit();
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
};

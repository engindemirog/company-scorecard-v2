// Erişim token'ı yalnız bellekte tutulur (plan 0001, Risk 3); yenileme hakkı httpOnly çerezdedir.
let accessToken: string | null = null;
let expired = false;
const listeners = new Set<() => void>();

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
  set(token: string | null): void {
    accessToken = token;
    expired = false;
    emit();
  },
  /** Oturum vardı, yenilenemedi: kullanıcı girişte "süresi doldu" görür (spec 0001, R-4). */
  expire(): void {
    expired = accessToken !== null || expired;
    accessToken = null;
    emit();
  },
  subscribe(listener: () => void): () => void {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
};

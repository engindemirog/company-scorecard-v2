import { session } from '../auth/session';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code?: string,
    readonly traceId?: string,
    /** İstemcinin ürettiği istek kimliği: sunucu kodu yoksa destek kodu budur (review 1, M-3). */
    readonly requestId?: string,
  ) {
    super(message);
  }

  /** Kullanıcıya gösterilecek destek kodu. */
  get supportCode(): string | undefined {
    return this.traceId ?? this.requestId;
  }
}

/** Oturum yenilenemedi: kullanıcı "Oturumunuzun süresi doldu" ile girişe döner. */
export class SessionExpiredError extends Error {}

const csrfHeader = { 'X-Requested-With': 'karne-web' };
const unexpected = 'Beklenmeyen bir hata oluştu.';

/**
 * İstek kimliği. `crypto.randomUUID` yalnız güvenli bağlamda (HTTPS/localhost) var; LAN üzerinden düz HTTP ile
 * açılan geliştirme sayfasında `getRandomValues` yedeği kullanılır (review 2, L-1).
 */
export function newRequestId(): string {
  if (typeof crypto.randomUUID === 'function') return crypto.randomUUID();
  return Array.from(crypto.getRandomValues(new Uint8Array(16)), (b) => b.toString(16).padStart(2, '0')).join(
    '',
  );
}

async function toError(res: Response, requestId: string): Promise<ApiError> {
  let body: { title?: string; code?: string; traceId?: string } = {};
  try {
    body = (await res.json()) as typeof body;
  } catch {
    // gövde yok ya da JSON değil (ör. vekil 502)
  }
  return new ApiError(res.status, body.title ?? unexpected, body.code, body.traceId, requestId);
}

/** Ağ hatası da ApiError olur: ekranda destek kodu her zaman vardır. */
async function send(path: string, init: RequestInit): Promise<{ res: Response; requestId: string }> {
  const requestId = newRequestId();
  const headers = new Headers(init.headers);
  headers.set('X-Request-Id', requestId);
  let res: Response;
  try {
    res = await fetch(path, { ...init, headers });
  } catch {
    res = Response.error();
  }
  // Ağ hatası: fetch reddi ya da "error" tipli yanıt (status 0).
  if (res.type === 'error' || res.status === 0) {
    throw new ApiError(0, 'Sunucuya ulaşılamadı.', 'network', undefined, requestId);
  }
  return { res, requestId };
}

let refreshing: Promise<boolean> | null = null;

/** Ağ hatası (ApiError, code network) yukarı iletilir: ekranda destek kodu kalır (review 2, L-3). */
async function doRefresh(): Promise<boolean> {
  const { res } = await send('/api/auth/refresh', {
    method: 'POST',
    credentials: 'include',
    headers: csrfHeader,
  });
  if (!res.ok) {
    session.expire();
    return false;
  }
  session.set(((await res.json()) as { accessToken: string }).accessToken);
  return true;
}

/**
 * Yenileme hakkıyla yeni erişim token'ı alır. Sekme içinde tek istek; sekmeler arasında Web Locks ile sıralı —
 * hak tek kullanımlık olduğundan eşzamanlı iki sekme oturumu "yeniden kullanım" sayıp kapatırdı (review 1, M-1).
 */
export function refreshSession(): Promise<boolean> {
  refreshing ??= (async () => {
    try {
      const locks = typeof navigator !== 'undefined' ? navigator.locks : undefined;
      return locks ? await locks.request('karne-refresh', doRefresh) : await doRefresh();
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

/** Kimlikli GET; 401'de bir kez yeniler, yine olmazsa SessionExpiredError. */
export async function apiGet<T>(path: string): Promise<T> {
  const get = () =>
    send(path, { headers: session.token ? { Authorization: `Bearer ${session.token}` } : {} });

  let { res, requestId } = await get();
  if (res.status === 401) {
    if (!(await refreshSession())) {
      throw new SessionExpiredError();
    }
    ({ res, requestId } = await get());
    if (res.status === 401) {
      session.expire();
      throw new SessionExpiredError();
    }
  }
  if (!res.ok) {
    throw await toError(res, requestId);
  }
  return (await res.json()) as T;
}

export async function login(email: string, password: string): Promise<void> {
  const { res, requestId } = await send('/api/auth/login', {
    method: 'POST',
    credentials: 'include',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!res.ok) {
    throw await toError(res, requestId);
  }
  session.set(((await res.json()) as { accessToken: string }).accessToken);
}

/** Çıkış: oturum her durumda bu sekmede kapanır; sunucuya iletilemediyse false döner (review 1, L-1). */
export async function logout(): Promise<boolean> {
  try {
    const { res } = await send('/api/auth/logout', {
      method: 'POST',
      credentials: 'include',
      headers: csrfHeader,
    });
    return res.ok;
  } catch {
    return false;
  } finally {
    session.endByLogout();
  }
}

export type Role = 'Owner' | 'Sales' | 'Finance' | 'Viewer';

export interface Me {
  name: string;
  email: string;
  role: Role;
  organizationName: string;
}

export interface Scorecard {
  organizationName: string;
  quarterLabel: string;
  heroes: { key: string; valueKurus: number | null }[];
}

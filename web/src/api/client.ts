import { session } from '../auth/session';

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly code?: string,
    readonly traceId?: string,
  ) {
    super(message);
  }
}

/** Oturum yenilenemedi: kullanıcı "Oturumunuzun süresi doldu" ile girişe döner. */
export class SessionExpiredError extends Error {}

const csrfHeader = { 'X-Requested-With': 'karne-web' };

async function toError(res: Response): Promise<ApiError> {
  let body: { title?: string; code?: string; traceId?: string } = {};
  try {
    body = (await res.json()) as typeof body;
  } catch {
    // gövde yok
  }
  return new ApiError(res.status, body.title ?? 'Beklenmeyen bir hata oluştu.', body.code, body.traceId);
}

let refreshing: Promise<boolean> | null = null;

/** Yenileme hakkıyla yeni erişim token'ı alır; aynı anda tek istek. */
export function refreshSession(): Promise<boolean> {
  refreshing ??= (async () => {
    try {
      const res = await fetch('/api/auth/refresh', {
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
    } finally {
      refreshing = null;
    }
  })();
  return refreshing;
}

/** Kimlikli GET; 401'de bir kez yeniler, yine olmazsa SessionExpiredError. */
export async function apiGet<T>(path: string): Promise<T> {
  const send = () =>
    fetch(path, { headers: session.token ? { Authorization: `Bearer ${session.token}` } : {} });

  let res = await send();
  if (res.status === 401) {
    if (!(await refreshSession())) {
      throw new SessionExpiredError();
    }
    res = await send();
    if (res.status === 401) {
      session.expire();
      throw new SessionExpiredError();
    }
  }
  if (!res.ok) {
    throw await toError(res);
  }
  return (await res.json()) as T;
}

export async function login(email: string, password: string): Promise<void> {
  const res = await fetch('/api/auth/login', {
    method: 'POST',
    credentials: 'include',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email, password }),
  });
  if (!res.ok) {
    throw await toError(res);
  }
  session.set(((await res.json()) as { accessToken: string }).accessToken);
}

export async function logout(): Promise<void> {
  try {
    await fetch('/api/auth/logout', { method: 'POST', credentials: 'include', headers: csrfHeader });
  } finally {
    session.set(null);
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

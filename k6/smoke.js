// Duman testi (spec 0001, plan Risk 6): giriş + karne, 2 VU, 30 sn. Hız sınırı senaryosu kimlik sertleştirme spec'inde.
import http from 'k6/http';
import { check, sleep } from 'k6';

const base = __ENV.BASE_URL;
const credentials = JSON.stringify({ email: __ENV.SMOKE_EMAIL, password: __ENV.SMOKE_PASSWORD });
const json = { headers: { 'Content-Type': 'application/json' } };

export const options = {
  vus: 2,
  duration: '30s',
  thresholds: {
    http_req_failed: ['rate<0.01'],
    'http_req_duration{name:scorecard}': ['p(95)<500'],
    checks: ['rate==1'],
  },
};

// API ayağa kalkana kadar bekle (en çok 60 sn); ölçüme girmez.
export function setup() {
  for (let i = 0; i < 60; i++) {
    const res = http.post(`${base}/api/auth/login`, credentials, { ...json, tags: { name: 'warmup' } });
    if (res.status === 200) return;
    sleep(1);
  }
  throw new Error('API hazır değil');
}

export default function () {
  const login = http.post(`${base}/api/auth/login`, credentials, { ...json, tags: { name: 'login' } });
  check(login, { 'giriş 200': (r) => r.status === 200 });
  const token = login.json('accessToken');

  const card = http.get(`${base}/api/scorecard`, { headers: { Authorization: `Bearer ${token}` }, tags: { name: 'scorecard' } });
  check(card, {
    'karne 200': (r) => r.status === 200,
    'kurum adı doğru': (r) => r.json('organizationName') === 'Boreas Mühendislik A.Ş.',
  });
  sleep(1);
}

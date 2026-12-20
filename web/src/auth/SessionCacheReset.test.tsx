import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, render } from '@testing-library/react';
import { SessionCacheReset } from './SessionCacheReset';
import { session } from './session';

function jwt(claims: Record<string, string>): string {
  const b64 = (o: object) =>
    btoa(JSON.stringify(o)).replace(/=+$/, '').replace(/\+/g, '-').replace(/\//g, '_');
  return `${b64({ alg: 'HS256' })}.${b64(claims)}.imza`;
}

const a1 = jwt({ sub: 'user-a', tid: 'tenant-a', sid: 's1' });
const a2 = jwt({ sub: 'user-a', tid: 'tenant-a', sid: 's1', exp: '2' });
const b = jwt({ sub: 'user-b', tid: 'tenant-b', sid: 's2' });

function setup() {
  const client = new QueryClient();
  session.set(a1);
  client.setQueryData(['me'], { name: 'Selim Boreas' });
  render(
    <QueryClientProvider client={client}>
      <SessionCacheReset />
    </QueryClientProvider>,
  );
  return client;
}

describe('SessionCacheReset', () => {
  it('aynı kullanıcının token yenilemesi önbelleği korur', () => {
    const client = setup();

    act(() => session.set(a2));

    expect(client.getQueryData(['me'])).toEqual({ name: 'Selim Boreas' });
  });

  it('yenileme başka kullanıcının token’ını getirirse önbellek silinir', () => {
    const client = setup();

    act(() => session.set(b));

    expect(client.getQueryData(['me'])).toBeUndefined();
  });

  it('çıkışta önbellek silinir', () => {
    const client = setup();

    act(() => session.endByLogout());

    expect(client.getQueryData(['me'])).toBeUndefined();
  });
});

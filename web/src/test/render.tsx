import { QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import type { ReactNode } from 'react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router';
import { http, HttpResponse } from 'msw';
import { createQueryClient } from '../queryClient';

export function LocationProbe() {
  const location = useLocation();
  return <div data-testid="location">{location.pathname}</div>;
}

export function renderAt(path: string, ui: ReactNode, state?: unknown) {
  return render(
    <QueryClientProvider client={createQueryClient()}>
      <MemoryRouter initialEntries={[{ pathname: path, state }]}>
        {ui}
        <LocationProbe />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

export function renderRoute(path: string, element: ReactNode) {
  return renderAt(
    path,
    <Routes>
      <Route path={path} element={element} />
      <Route path="*" element={null} />
    </Routes>,
  );
}

export const me = {
  name: 'Selim Boreas',
  email: 'selim@boreas.com.tr',
  role: 'Owner',
  organizationName: 'Boreas Mühendislik A.Ş.',
};

export const emptyScorecard = {
  organizationName: 'Boreas Mühendislik A.Ş.',
  quarterLabel: 'Q4',
  heroes: [
    { key: 'target_vs_actual', valueKurus: null },
    { key: 'open_pipeline', valueKurus: null },
    { key: 'month_net', valueKurus: null },
    { key: 'overdue_collections', valueKurus: null },
  ],
};

export const apiOk = [
  http.get('/api/me', () => HttpResponse.json(me)),
  http.get('/api/scorecard', () => HttpResponse.json(emptyScorecard)),
];

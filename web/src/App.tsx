import { Navigate, Route, Routes } from 'react-router';
import { RequireAuth } from './auth/RequireAuth';
import { SessionCacheReset } from './auth/SessionCacheReset';
import { AppShell } from './layout/AppShell';
import { LoginPage } from './pages/LoginPage';
import { ScorecardPage } from './pages/ScorecardPage';

export function App() {
  return (
    <>
      <SessionCacheReset />
      <Routes>
        <Route path="/giris" element={<LoginPage />} />
        <Route
          path="/"
          element={
            <RequireAuth>
              <AppShell title="Karne">
                <ScorecardPage />
              </AppShell>
            </RequireAuth>
          }
        />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </>
  );
}

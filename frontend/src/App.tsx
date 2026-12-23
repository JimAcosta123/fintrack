import { lazy, Suspense } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { Layout } from './components/Layout';
import { PrivateRoute } from './components/PrivateRoute';
import { Login } from './pages/Login';
import { Register } from './pages/Register';

// Las paginas privadas se cargan bajo demanda: Recharts (pesado) no se descarga en el login
const Dashboard = lazy(() => import('./pages/Dashboard').then((m) => ({ default: m.Dashboard })));
const Transactions = lazy(() => import('./pages/Transactions').then((m) => ({ default: m.Transactions })));
const Categories = lazy(() => import('./pages/Categories').then((m) => ({ default: m.Categories })));
const Budgets = lazy(() => import('./pages/Budgets').then((m) => ({ default: m.Budgets })));

export default function App() {
  return (
    <Suspense fallback={<p className="muted empty">Cargando...</p>}>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route element={<PrivateRoute />}>
          <Route element={<Layout />}>
            <Route path="/" element={<Dashboard />} />
            <Route path="/movimientos" element={<Transactions />} />
            <Route path="/presupuestos" element={<Budgets />} />
            <Route path="/categorias" element={<Categories />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}

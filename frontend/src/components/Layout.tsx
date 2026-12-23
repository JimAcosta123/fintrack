import { Suspense } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router';
import { useAuth } from '../context/AuthContext';

export function Layout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  return (
    <div className="app">
      <header className="topbar">
        <div className="brand">
          <span className="brand-logo" aria-hidden="true">$</span> FinTrack
        </div>
        <nav className="nav">
          <NavLink to="/" end>Resumen</NavLink>
          <NavLink to="/movimientos">Movimientos</NavLink>
          <NavLink to="/presupuestos">Presupuestos</NavLink>
          <NavLink to="/categorias">Categorias</NavLink>
        </nav>
        <div className="user">
          <span className="user-name">{user?.name}</span>
          <button className="btn btn-ghost" onClick={() => { logout(); navigate('/login'); }}>
            Salir
          </button>
        </div>
      </header>
      <main className="content">
        {/* Suspense aqui: mientras carga una pagina diferida, la barra superior sigue visible */}
        <Suspense fallback={<p className="muted empty">Cargando...</p>}>
          <Outlet />
        </Suspense>
      </main>
    </div>
  );
}

import { NavLink, Outlet, useNavigate } from 'react-router-dom';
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
        </nav>
        <div className="user">
          <span className="user-name">{user?.name}</span>
          <button className="btn btn-ghost" onClick={() => { logout(); navigate('/login'); }}>
            Salir
          </button>
        </div>
      </header>
      <main className="content">
        <Outlet />
      </main>
    </div>
  );
}

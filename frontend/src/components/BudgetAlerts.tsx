import { Link } from 'react-router';
import type { BudgetOverview } from '../types';
import { BudgetBar } from './BudgetBar';

/** Tarjeta del Dashboard: muestra solo los presupuestos que necesitan atencion. */
export function BudgetAlerts({ overview }: { overview: BudgetOverview }) {
  const alerts = overview.items.filter((b) => b.status !== 'Ok');

  return (
    <section className="card budget-alerts">
      <div className="section-header">
        <h2>Presupuestos</h2>
        <Link to="/presupuestos" className="btn btn-ghost">Gestionar</Link>
      </div>
      {overview.items.length === 0 ? (
        <p className="muted empty">
          Define un limite mensual por categoria y te avisaremos al acercarte. <Link to="/presupuestos">Crear presupuesto</Link>.
        </p>
      ) : alerts.length === 0 ? (
        <p className="income">Todo en orden: ningun presupuesto llega al 80% este mes.</p>
      ) : (
        <ul className="budget-list" aria-label="Presupuestos con alerta">
          {alerts.map((b) => (
            <li key={b.categoryId}>
              <BudgetBar budget={b} />
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}

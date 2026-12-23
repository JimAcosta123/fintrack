import { useState } from 'react';
import { Link } from 'react-router';
import { budgetsApi, summaryApi, transactionsApi } from '../api/client';
import { BudgetAlerts } from '../components/BudgetAlerts';
import { ExpensesByCategoryChart, MonthlyTrendChart } from '../components/Charts';
import { MonthPicker } from '../components/MonthPicker';
import { SummaryCards } from '../components/SummaryCards';
import { useFetch } from '../hooks/useFetch';
import { currentMonth, formatCurrency, formatDate } from '../utils/format';

export function Dashboard() {
  const [month, setMonth] = useState(currentMonth);

  // Si el usuario cambia de mes rapido, useFetch cancela las peticiones anteriores
  const { data, error, loading } = useFetch(`dashboard|${month}`, (signal) =>
    Promise.all([
      summaryApi.get(month, signal),
      transactionsApi.list({ month, pageSize: 5 }, signal),
      budgetsApi.overview(month, signal),
    ]),
  );
  const summary = data?.[0] ?? null;
  const recent = data?.[1].items ?? [];
  const budgets = data?.[2] ?? null;

  return (
    <>
      <div className="page-header">
        <h1>Resumen</h1>
        <MonthPicker value={month} onChange={setMonth} />
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      {!summary && loading && <p className="muted empty">Cargando resumen...</p>}

      {summary && (
        <div className={loading ? 'is-loading' : undefined} aria-busy={loading}>
          <SummaryCards totalIncome={summary.totalIncome} totalExpense={summary.totalExpense} balance={summary.balance} />

          {budgets && <BudgetAlerts overview={budgets} />}

          <div className="charts-grid">
            <section className="card">
              <h2>Gastos por categoria</h2>
              <ExpensesByCategoryChart data={summary.byCategory} />
            </section>
            <section className="card">
              <h2>Ultimos 6 meses</h2>
              <MonthlyTrendChart data={summary.lastMonths} />
            </section>
          </div>

          <section className="card">
            <div className="section-header">
              <h2>Movimientos recientes</h2>
              <Link to="/movimientos" className="btn btn-ghost">Ver todos</Link>
            </div>
            {recent.length === 0 ? (
              <p className="muted empty">Aun no hay movimientos este mes. <Link to="/movimientos">Registra el primero</Link>.</p>
            ) : (
              <ul className="recent-list">
                {recent.map((t) => (
                  <li key={t.id}>
                    <span className="muted">{formatDate(t.date)}</span>
                    <span>{t.description || t.categoryName}</span>
                    <span className={`amount ${t.type === 'Income' ? 'income' : 'expense'}`}>
                      {t.type === 'Income' ? '+' : '-'}{formatCurrency(t.amount)}
                    </span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}
    </>
  );
}

import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { errorMessage, summaryApi, transactionsApi } from '../api/client';
import { ExpensesByCategoryChart, MonthlyTrendChart } from '../components/Charts';
import { MonthPicker } from '../components/MonthPicker';
import { SummaryCards } from '../components/SummaryCards';
import type { Summary, Transaction } from '../types';
import { currentMonth, formatCurrency, formatDate } from '../utils/format';

export function Dashboard() {
  const [month, setMonth] = useState(currentMonth());
  const [summary, setSummary] = useState<Summary | null>(null);
  const [recent, setRecent] = useState<Transaction[]>([]);
  const [error, setError] = useState('');

  useEffect(() => {
    let cancelled = false;
    setError('');
    Promise.all([summaryApi.get(month), transactionsApi.list({ month, pageSize: 5 })])
      .then(([s, t]) => {
        if (cancelled) return;
        setSummary(s);
        setRecent(t.items);
      })
      .catch((err) => !cancelled && setError(errorMessage(err)));
    return () => {
      cancelled = true;
    };
  }, [month]);

  return (
    <>
      <div className="page-header">
        <h1>Resumen</h1>
        <MonthPicker value={month} onChange={setMonth} />
      </div>

      {error && <p className="error" role="alert">{error}</p>}

      {summary && (
        <>
          <SummaryCards totalIncome={summary.totalIncome} totalExpense={summary.totalExpense} balance={summary.balance} />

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
        </>
      )}
    </>
  );
}

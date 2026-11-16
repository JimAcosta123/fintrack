import { formatCurrency } from '../utils/format';

interface Props {
  totalIncome: number;
  totalExpense: number;
  balance: number;
}

export function SummaryCards({ totalIncome, totalExpense, balance }: Props) {
  return (
    <div className="cards-grid">
      <div className="card stat">
        <span className="stat-label">Ingresos</span>
        <span className="stat-value income">{formatCurrency(totalIncome)}</span>
      </div>
      <div className="card stat">
        <span className="stat-label">Gastos</span>
        <span className="stat-value expense">{formatCurrency(totalExpense)}</span>
      </div>
      <div className="card stat">
        <span className="stat-label">Balance</span>
        <span className={`stat-value ${balance >= 0 ? 'income' : 'expense'}`}>{formatCurrency(balance)}</span>
      </div>
    </div>
  );
}

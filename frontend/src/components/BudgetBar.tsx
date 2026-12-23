import type { Budget, BudgetStatus } from '../types';
import { formatCurrency } from '../utils/format';

const STATUS_LABEL: Record<BudgetStatus, string> = {
  Ok: 'En orden',
  Warning: 'Cerca del limite',
  Exceeded: 'Limite superado',
};

/** Barra de progreso de un presupuesto: gastado vs. limite, con color segun el estado. */
export function BudgetBar({ budget, compact = false }: { budget: Budget; compact?: boolean }) {
  const { categoryName, amount, spent, remaining, percentUsed, status } = budget;
  const width = Math.min(percentUsed, 100);

  return (
    <div className={`budget budget-${status.toLowerCase()}`}>
      <div className="budget-head">
        <span className="budget-name">{categoryName}</span>
        <span className="budget-figures">
          <strong>{formatCurrency(spent)}</strong> <span className="muted">de {formatCurrency(amount)}</span>
        </span>
      </div>
      <div
        className="budget-track"
        role="progressbar"
        aria-label={`${categoryName}: ${percentUsed}% del presupuesto`}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={Math.round(width)}
        aria-valuetext={`${percentUsed}% usado, ${STATUS_LABEL[status].toLowerCase()}`}
      >
        <div className="budget-fill" style={{ width: `${width}%` }} />
      </div>
      {!compact && (
        <div className="budget-foot">
          <span className={`budget-status status-${status.toLowerCase()}`}>{STATUS_LABEL[status]} · {percentUsed}%</span>
          <span className="muted">
            {remaining >= 0 ? `Quedan ${formatCurrency(remaining)}` : `Excedido en ${formatCurrency(-remaining)}`}
          </span>
        </div>
      )}
    </div>
  );
}
